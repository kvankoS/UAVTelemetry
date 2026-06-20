using System;

namespace UAVTelemetry.Domain
{
    public record TelemetrySnapshot
    {
        public DateTime Timestamp { get; init; }

        // GPS
        public double? Latitude { get; init; }
        public double? Longitude { get; init; }
        public double? AltitudeMeters { get; init; }
        public double? GroundSpeedKmh { get; init; }
        public double? HeadingDegrees { get; init; }
        public int? Satellites { get; init; }

        // Battery
        public double? VoltageVolts { get; init; }
        public double? CurrentAmps { get; init; }
        public int? CapacityUsedMah { get; init; }
        public int? RemainingPercent { get; init; }

        // Attitude
        public double? PitchDegrees { get; init; }
        public double? RollDegrees { get; init; }
        public double? YawDegrees { get; init; }
        public double? VerticalSpeedMps { get; init; }

        // Link
        public int? UplinkRssiDbm { get; init; }
        public int? LinkQualityPercent { get; init; }
        public int? SignalToNoiseRatio { get; init; }

        // Flight mode
        public string? FlightMode { get; init; }
        public bool IsArmed { get; init; }

        public static TelemetrySnapshot Empty => new TelemetrySnapshot { Timestamp = DateTime.UtcNow };
    }
}