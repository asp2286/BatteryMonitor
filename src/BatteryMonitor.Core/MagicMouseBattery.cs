namespace BatteryMonitor.Core;

public static class MagicMouseBattery
{
    public const byte ReportId = 0x90;

    // HID-Relay passes through the Magic Mouse 2 / USB-C input report unchanged.
    public static BatteryLevel? ParseSnapshot(ReadOnlySpan<byte> report, DateTimeOffset now)
    {
        if (report.Length < 3 || report[0] != ReportId || report[2] > 100)
            return null;

        // GET_REPORT can pad an empty relay cache with zeros. Never alert on that reply.
        if (report[1] == 0 && report[2] == 0)
            return null;

        return new BatteryLevel(report[2], (report[1] & 0x03) == 0x03, now);
    }
}
