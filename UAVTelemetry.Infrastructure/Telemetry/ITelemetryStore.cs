using UAVTelemetry.Domain;
using UAVTelemetry.Crsf;

namespace UAVTelemetry.Infrastructure.Telemetry;

public interface ITelemetryStore
{
    TelemetrySnapshot Current { get; }
    void ApplyFrame(CrsfFrame frame);
    IReadOnlyList<TelemetrySnapshot> GetRecentHistory(int seconds);
    event Action<TelemetrySnapshot>? OnUpdate;
}