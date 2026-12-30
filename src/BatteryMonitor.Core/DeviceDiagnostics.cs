using System.Globalization;
using System.Text;

namespace BatteryMonitor.Core;

public enum DeviceTransport { Unknown, Bluetooth, BluetoothLe, BleAdvertisement, HidRelay, BleRelay }
public enum BatterySource { BleBatteryService, WindowsProperties, AirPods, MouseHid, RelayBattery, RelayIdentity }
public enum CheckResult { Observed, LastKnown, NoReading, Pending, NoService, Failed, Denied, TimedOut }

public readonly record struct SourceCheck(BatterySource Source, CheckResult Result);

public sealed record DeviceDiagnostics(
    DeviceTransport Transport, SourceCheck[] Checks, ProductId? Product = null, bool DiagnosticsOnly = false)
{
    public static CheckResult ResultOf(IEnumerable<DevicePart> parts, DateTimeOffset now) =>
        parts.Any(p => p.Level?.IsFresh(now) == true) ? CheckResult.Observed :
        parts.Any(p => p.Level != null) ? CheckResult.LastKnown : CheckResult.NoReading;
}

/// <summary>Build from typed fields only. Never serialize the device, display text or exceptions.</summary>
public static class DiagnosticReport
{
    public static string Create(BatteryDevice device, ReleaseVersion? app, Version windows,
        DateTimeOffset now, bool includeProduct = false)
    {
        var info = device.Diagnostics;
        var text = new StringBuilder();
        text.AppendLine($"BatteryMonitor {app?.ToString() ?? "development"}");
        text.AppendLine($"Windows build: {windows}");
        text.AppendLine($"Type: {(Enum.IsDefined(device.Kind) ? device.Kind : DeviceKind.Unknown)}");
        string transport = info?.Transport switch
        {
            DeviceTransport.Bluetooth => "Bluetooth",
            DeviceTransport.BluetoothLe => "Bluetooth LE",
            DeviceTransport.BleAdvertisement => "BLE advertisements",
            DeviceTransport.HidRelay => "HID-Relay",
            DeviceTransport.BleRelay => "BLE via HID-Relay",
            _ => "Unknown"
        };
        text.AppendLine($"Connection: {transport}");
        if (includeProduct && info?.Product?.Key is { } key)
            text.AppendLine($"Product (source:VID:PID): {key}");

        text.AppendLine();
        text.AppendLine("Source checks");
        if (info is null || info.Checks.Length == 0)
            text.AppendLine("- No source information");
        else
            foreach (var check in info.Checks.Distinct())
                text.AppendLine($"- {Source(check.Source)}: {Result(check.Result)}");

        text.AppendLine();
        text.AppendLine("Battery readings");
        if (device.Parts.Count == 0)
            text.AppendLine("- No reading available");
        for (int i = 0; i < device.Parts.Count; i++)
        {
            // Even the original part labels can come from a device.
            text.Append(CultureInfo.InvariantCulture, $"- Part {i + 1}: ");
            var level = device.Parts[i].Level;
            if (level is not { Percent: >= 0 and <= 100 })
            {
                text.AppendLine("unknown");
                continue;
            }
            bool fresh = level.IsFresh(now);
            string age = level.LastKnownOnly || level.SeenAt > now ? "unknown"
                : FormattableString.Invariant($"{(long)(now - level.SeenAt).TotalSeconds}s");
            string precision = level.RoundedToTens ? "10% bands" : "1% steps";
            text.Append(CultureInfo.InvariantCulture, $"{level.DisplayText}, {precision}, ");
            text.AppendLine($"{(fresh ? "current" : "last known")}, observation age {age}");
        }
        return text.ToString().TrimEnd();
    }

    private static string Source(BatterySource source) => source switch
    {
        BatterySource.BleBatteryService => "BLE Battery Service",
        BatterySource.WindowsProperties => "Windows battery properties",
        BatterySource.AirPods => "AirPods advertisements",
        BatterySource.MouseHid => "Magic Mouse HID",
        BatterySource.RelayBattery => "HID-Relay battery (HRB)",
        BatterySource.RelayIdentity => "HID-Relay identity (HRI)",
        _ => "Unknown"
    };

    private static string Result(CheckResult status) => status switch
    {
        CheckResult.Observed => "data received",
        CheckResult.LastKnown => "last known only",
        CheckResult.NoReading => "no data",
        CheckResult.Pending => "waiting",
        CheckResult.NoService => "service absent",
        CheckResult.Failed => "read failed",
        CheckResult.Denied => "access denied",
        CheckResult.TimedOut => "timed out",
        _ => "unknown"
    };
}
