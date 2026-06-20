using System;
using UAVTelemetry.Domain;

namespace UAVTelemetry.Crsf;

public static class TelemetryDecoder
{
    public static TelemetrySnapshot Apply(TelemetrySnapshot current, CrsfFrame frame)
    {
        if (frame.Payload == null || frame.Payload.Length == 0)
            return current;

        var result = frame.Type switch
        {
            CrsfFrameType.Gps => DecodeGps(current, frame.Payload),
            CrsfFrameType.BatterySensor => DecodeBattery(current, frame.Payload),
            CrsfFrameType.Attitude => DecodeAttitude(current, frame.Payload),
            CrsfFrameType.LinkStatistics => DecodeLink(current, frame.Payload),
            CrsfFrameType.FlightMode => DecodeFlightMode(current, frame.Payload),
            _ => current
        };

        return result with { Timestamp = DateTime.UtcNow };
    }

    private static TelemetrySnapshot DecodeGps(TelemetrySnapshot current, byte[] payload)
    {
        if (payload.Length < 15) return current;

        int rawLat = (payload[0] << 24) | (payload[1] << 16) | (payload[2] << 8) | payload[3];
        int rawLon = (payload[4] << 24) | (payload[5] << 16) | (payload[6] << 8) | payload[7];
        ushort rawSpeed = (ushort)((payload[8] << 8) | payload[9]);
        ushort rawAltitude = (ushort)((payload[12] << 8) | payload[13]);
        byte satellites = payload[14];

        return current with
        {
            Latitude = rawLat / 10_000_000.0,
            Longitude = rawLon / 10_000_000.0,
            GroundSpeedKmh = rawSpeed / 10.0,
            AltitudeMeters = rawAltitude - 1000.0,
            Satellites = satellites
        };
    }

    private static TelemetrySnapshot DecodeBattery(TelemetrySnapshot current, byte[] payload)
    {
        if (payload.Length < 8) return current;

        ushort rawVoltage = (ushort)((payload[0] << 8) | payload[1]);
        byte remaining = payload.Length > 7 ? payload[7] : (byte)0;

        return current with
        {
            VoltageVolts = rawVoltage / 10.0,
            RemainingPercent = remaining
        };
    }

    private static TelemetrySnapshot DecodeAttitude(TelemetrySnapshot current, byte[] payload)
    {
        if (payload.Length < 6) return current;

        short rawPitch = (short)((payload[0] << 8) | payload[1]);
        short rawRoll = (short)((payload[2] << 8) | payload[3]);

        return current with
        {
            PitchDegrees = rawPitch / 100.0,
            RollDegrees = rawRoll / 100.0
        };
    }

    private static TelemetrySnapshot DecodeLink(TelemetrySnapshot current, byte[] payload)
    {
        if (payload.Length < 4) return current;

        byte uplinkRssi = payload[0];
        byte uplinkLq = payload[2];

        return current with
        {
            UplinkRssiDbm = -uplinkRssi,
            LinkQualityPercent = uplinkLq
        };
    }

    private static TelemetrySnapshot DecodeFlightMode(TelemetrySnapshot current, byte[] payload)
    {
        if (payload.Length == 0) return current;

        int len = Array.IndexOf(payload, (byte)0);
        if (len < 0) len = payload.Length;

        string mode = System.Text.Encoding.ASCII.GetString(payload, 0, len);

        return current with
        {
            FlightMode = mode.TrimEnd('*'),
            IsArmed = mode.Contains("*")
        };
    }
}