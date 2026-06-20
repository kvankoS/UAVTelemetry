using Microsoft.AspNetCore.SignalR.Client;
using System.Text.Json;

namespace UAVTelemetry.Client.Services;

public interface ITelemetryWebSocketService
{
    event Action<TelemetryUpdate>? OnTelemetryUpdate;
    event Action<bool>? OnConnectionStateChanged;
    Task ConnectAsync(string token);
    Task DisconnectAsync();
    bool IsConnected { get; }
}

public class TelemetryUpdate
{
    public string? Type { get; set; }
    public DateTime Timestamp { get; set; }
    public double? Altitude { get; set; }
    public double? Speed { get; set; }
    public double? Voltage { get; set; }
    public int? SignalQuality { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? Pitch { get; set; }
    public double? Roll { get; set; }
    public double? Yaw { get; set; }
    public string? FlightMode { get; set; }
    public bool IsArmed { get; set; }
}

public class TelemetryWebSocketService : ITelemetryWebSocketService, IAsyncDisposable
{
    private HubConnection? _hubConnection;
    private readonly ILogger<TelemetryWebSocketService> _logger;
    private bool _isConnecting = false;
    private string? _lastToken;
    private Timer? _reconnectTimer;

    public event Action<TelemetryUpdate>? OnTelemetryUpdate;
    public event Action<bool>? OnConnectionStateChanged;

    public bool IsConnected => _hubConnection?.State == HubConnectionState.Connected;

    public TelemetryWebSocketService(ILogger<TelemetryWebSocketService> logger)
    {
        _logger = logger;
    }

    public async Task ConnectAsync(string token)
    {
        if (_isConnecting) return;

        _lastToken = token;

        if (_hubConnection != null)
        {
            await DisconnectAsync();
        }

        _isConnecting = true;

        try
        {
            _hubConnection = new HubConnectionBuilder()
                .WithUrl($"https://localhost:5001/ws/telemetry?access_token={token}")
                .WithAutomaticReconnect(new RetryPolicy())
                .Build();

            _hubConnection.On<string>("ReceiveTelemetry", (data) =>
            {
                try
                {
                    var update = JsonSerializer.Deserialize<TelemetryUpdate>(data, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
                    if (update != null)
                    {
                        OnTelemetryUpdate?.Invoke(update);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка десериализации");
                }
            });

            _hubConnection.Closed += async (error) =>
            {
                _logger.LogWarning($"WebSocket закрыт: {error?.Message}");
                OnConnectionStateChanged?.Invoke(false);
                await Task.CompletedTask;
            };

            _hubConnection.Reconnected += async (connectionId) =>
            {
                _logger.LogInformation($"WebSocket переподключен: {connectionId}");
                OnConnectionStateChanged?.Invoke(true);
                await Task.CompletedTask;
            };

            _hubConnection.Reconnecting += async (error) =>
            {
                _logger.LogWarning($"WebSocket переподключается: {error?.Message}");
                OnConnectionStateChanged?.Invoke(false);
                await Task.CompletedTask;
            };

            await _hubConnection.StartAsync();
            _logger.LogInformation("WebSocket подключен");
            OnConnectionStateChanged?.Invoke(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка подключения WebSocket");
            ScheduleReconnect();
        }
        finally
        {
            _isConnecting = false;
        }
    }

    private void ScheduleReconnect()
    {
        _reconnectTimer?.Dispose();
        _reconnectTimer = new Timer(async _ =>
        {
            if (!string.IsNullOrEmpty(_lastToken) && !IsConnected && !_isConnecting)
            {
                await ConnectAsync(_lastToken);
            }
        }, null, 5000, 5000);
    }

    public async Task DisconnectAsync()
    {
        _reconnectTimer?.Dispose();
        if (_hubConnection != null)
        {
            await _hubConnection.DisposeAsync();
            _hubConnection = null;
        }
        OnConnectionStateChanged?.Invoke(false);
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync();
    }

    private class RetryPolicy : IRetryPolicy
    {
        public TimeSpan? NextRetryDelay(RetryContext retryContext)
        {
            var delays = new[] { TimeSpan.Zero, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10) };
            return retryContext.PreviousRetryCount < delays.Length
                ? delays[retryContext.PreviousRetryCount]
                : null;
        }
    }
}