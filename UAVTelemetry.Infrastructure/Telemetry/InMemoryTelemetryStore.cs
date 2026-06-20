using System.Collections.Concurrent;
using UAVTelemetry.Domain;
using UAVTelemetry.Crsf;

namespace UAVTelemetry.Infrastructure.Telemetry;

public class InMemoryTelemetryStore : ITelemetryStore
{
    private TelemetrySnapshot _current = TelemetrySnapshot.Empty;
    private readonly ConcurrentQueue<TelemetrySnapshot> _history = new();
    private readonly ITelemetryWebSocketManager? _webSocketManager;

    public TelemetrySnapshot Current => _current;
    public event Action<TelemetrySnapshot>? OnUpdate;

    public InMemoryTelemetryStore(ITelemetryWebSocketManager? webSocketManager = null)
    {
        _webSocketManager = webSocketManager;
    }

    public void ApplyFrame(CrsfFrame frame)
    {
        var updated = TelemetryDecoder.Apply(_current, frame);
        updated = updated with { Timestamp = DateTime.UtcNow };
        _current = updated;

        _history.Enqueue(updated);
        while (_history.Count > 600) _history.TryDequeue(out _);

        if (_webSocketManager != null)
        {
            _ = _webSocketManager.BroadcastTelemetryAsync(new
            {
                altitude = updated.AltitudeMeters,
                speed = updated.GroundSpeedKmh,
                voltage = updated.VoltageVolts,
                signalQuality = updated.LinkQualityPercent
            });
        }

        OnUpdate?.Invoke(updated);
    }

    public IReadOnlyList<TelemetrySnapshot> GetRecentHistory(int seconds)
    {
        var cutoff = DateTime.UtcNow.AddSeconds(-seconds);
        return _history.Where(x => x.Timestamp >= cutoff).ToList();
    }
}