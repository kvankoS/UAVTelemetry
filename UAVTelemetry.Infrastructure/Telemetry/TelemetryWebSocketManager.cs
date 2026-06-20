using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace UAVTelemetry.Infrastructure.Telemetry;

public class TelemetryWebSocketManager : ITelemetryWebSocketManager
{
    private static readonly ConcurrentDictionary<string, WebSocket> _sockets = new();
    private readonly ILogger<TelemetryWebSocketManager> _logger;

    public TelemetryWebSocketManager(ILogger<TelemetryWebSocketManager> logger)
    {
        _logger = logger;
    }

    public async Task HandleWebSocketAsync(HttpContext context, Func<Task<string>> getAuthUser)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = 400;
            return;
        }

        var username = await getAuthUser();
        if (string.IsNullOrEmpty(username))
        {
            context.Response.StatusCode = 401;
            return;
        }

        using var webSocket = await context.WebSockets.AcceptWebSocketAsync();
        var socketId = Guid.NewGuid().ToString();
        _sockets.TryAdd(socketId, webSocket);

        _logger.LogInformation($"WebSocket подключен: {username}");

        try
        {
            var buffer = new byte[4096];
            while (webSocket.State == WebSocketState.Open)
            {
                await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"WebSocket ошибка");
        }
        finally
        {
            _sockets.TryRemove(socketId, out _);
        }
    }

    public async Task BroadcastTelemetryAsync(object data)
    {
        if (_sockets.IsEmpty) return;

        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
        var bytes = Encoding.UTF8.GetBytes(json);

        foreach (var socket in _sockets.Values)
        {
            try
            {
                if (socket.State == WebSocketState.Open)
                {
                    await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка отправки");
            }
        }
    }
}