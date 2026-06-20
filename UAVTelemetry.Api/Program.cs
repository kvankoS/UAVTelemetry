using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebSockets;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Net.WebSockets;
using System.Text;
using UAVTelemetry.Application.Abstractions;
using UAVTelemetry.Crsf;
using UAVTelemetry.Domain;
using UAVTelemetry.Infrastructure.Data;
using UAVTelemetry.Infrastructure.Services;
using UAVTelemetry.Infrastructure.Telemetry;

var builder = WebApplication.CreateBuilder(args);

// ============================================================
// 1. База данных (SQLite)
// ============================================================
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=upet_telemetry.db"));

// ============================================================
// 2. Identity (аутентификация пользователей)
// ============================================================
builder.Services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
{
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// ============================================================
// 3. JWT аутентификация
// ============================================================
var jwtKey = builder.Configuration["Jwt:Key"] ?? "your-super-secret-key-min-32-chars-long-and-strong!!";
var key = Encoding.UTF8.GetBytes(jwtKey);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "UAVTelemetry",
        ValidAudience = builder.Configuration["Jwt:Audience"] ?? "UAVTelemetryClient",
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ClockSkew = TimeSpan.Zero
    };

    // Для WebSocket - токен из query-параметра
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            if (context.HttpContext.Request.Path.StartsWithSegments("/ws"))
            {
                context.Token = context.Request.Query["access_token"];
            }
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

// ============================================================
// 4. Контроллеры и Swagger
// ============================================================
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Введите токен: Bearer {ваш_токен}"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// ============================================================
// 5. Регистрация сервисов DI
// ============================================================
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<ITelemetryStore, InMemoryTelemetryStore>();
builder.Services.AddSingleton<ICrsfFrameParser, CrsfFrameParser>();

// ============================================================
// 6. CORS для Blazor клиента
// ============================================================
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// ============================================================
// 7. WebSocket поддержка
// ============================================================
builder.Services.AddWebSockets(options =>
{
    options.KeepAliveInterval = TimeSpan.FromSeconds(30);
});

var app = builder.Build();

// ============================================================
// 8. Middleware pipeline
// ============================================================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");
app.UseHttpsRedirection();
app.UseWebSockets();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// ============================================================
// 9. WebSocket эндпоинт
// ============================================================
app.Map("/ws/telemetry", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }

    var token = context.Request.Query["access_token"].ToString();
    if (string.IsNullOrEmpty(token))
    {
        context.Response.StatusCode = 401;
        return;
    }

    try
    {
        using var webSocket = await context.WebSockets.AcceptWebSocketAsync();
        var buffer = new byte[4096];
        var random = new Random();

        Console.WriteLine($"WebSocket подключен");

        while (webSocket.State == WebSocketState.Open)
        {
            var telemetry = new
            {
                Type = "telemetry",
                Timestamp = DateTime.UtcNow,
                Altitude = random.Next(0, 120),
                Speed = random.Next(0, 80),
                Voltage = Math.Round(10 + random.NextDouble() * 2.6, 1),
                SignalQuality = random.Next(50, 100),
                Latitude = 56.8389 + (random.NextDouble() - 0.5) * 0.01,
                Longitude = 60.6057 + (random.NextDouble() - 0.5) * 0.01
            };

            var json = System.Text.Json.JsonSerializer.Serialize(telemetry);
            var bytes = Encoding.UTF8.GetBytes(json);

            await webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);

            await Task.Delay(1000);
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"WebSocket ошибка: {ex.Message}");
    }
});

// ============================================================
// 10. Инициализация базы данных: роли + пользователи (Seed)
// ============================================================
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    db.Database.EnsureCreated();

    // Создаём роли
    foreach (var roleName in new[] { "Administrator", "Technician", "Pilot" })
    {
        if (!await roleManager.RoleExistsAsync(roleName))
            await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
    }

    // Создаём администратора
    var adminUser = await userManager.FindByNameAsync("admin");
    if (adminUser == null)
    {
        adminUser = new ApplicationUser
        {
            UserName = "admin",
            Email = "admin@uavtelemetry.com",
            FullName = "Администратор системы",
            Role = UserRole.Administrator,
            IsActive = true
        };
        await userManager.CreateAsync(adminUser, "admin123");
        await userManager.AddToRoleAsync(adminUser, "Administrator");
    }

    // Создаём техника
    var techUser = await userManager.FindByNameAsync("technician");
    if (techUser == null)
    {
        techUser = new ApplicationUser
        {
            UserName = "technician",
            Email = "tech@uavtelemetry.com",
            FullName = "Техник системы",
            Role = UserRole.Technician,
            IsActive = true
        };
        await userManager.CreateAsync(techUser, "tech123");
        await userManager.AddToRoleAsync(techUser, "Technician");
    }

    // Создаём пилота
    var pilotUser = await userManager.FindByNameAsync("pilot");
    if (pilotUser == null)
    {
        pilotUser = new ApplicationUser
        {
            UserName = "pilot",
            Email = "pilot@uavtelemetry.com",
            FullName = "Пилот БПЛА",
            Role = UserRole.Pilot,
            IsActive = true
        };
        await userManager.CreateAsync(pilotUser, "pilot123");
        await userManager.AddToRoleAsync(pilotUser, "Pilot");
    }
}

app.Run();