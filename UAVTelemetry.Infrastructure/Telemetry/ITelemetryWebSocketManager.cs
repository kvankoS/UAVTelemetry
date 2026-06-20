using Microsoft.AspNetCore.Http;

namespace UAVTelemetry.Infrastructure.Telemetry;

public interface ITelemetryWebSocketManager
{
    Task HandleWebSocketAsync(HttpContext context, Func<Task<string>> getAuthUser);
    Task BroadcastTelemetryAsync(object data);
}