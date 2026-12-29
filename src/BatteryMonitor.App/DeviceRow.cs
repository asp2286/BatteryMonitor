using Avalonia.Media;
using BatteryMonitor.Core;

namespace BatteryMonitor.App;

/// <summary>Display values of one device. Rebuilt on every refresh.</summary>
public sealed class DeviceRow
{
    public DeviceRow(BatteryDevice status, DateTimeOffset now, int threshold, bool isListening = true)
    {
        Name = status.Name;
        Kind = status.Kind;
        Connection = status.Connection;
        if (status.Parts.All(p => p.Level is null))
            Hint = !isListening && Connection == "Bluetooth"
                ? "Turn on Bluetooth to receive battery readings."
                : status.WaitingHint ?? "Waiting for a battery reading.";
        Parts = [.. status.Parts.Select(p => new BatteryPart(p.Label, p.Level, now, threshold))];
    }

    public string Name { get; }
    public DeviceKind Kind { get; }
    public string TypeName => Kind == DeviceKind.Unknown ? "Device" : Kind.ToString();
    public Geometry Icon => Icons.GetValueOrDefault(Kind, Icons[DeviceKind.Unknown]);
    public int Columns => Math.Clamp(Parts.Count, 1, 3);
    private static readonly Dictionary<DeviceKind, Geometry> Icons = new()
    {
        [DeviceKind.Unknown] = Geometry.Parse("M4,5 H17 V17 H4 Q2,17 2,15 V7 Q2,5 4,5 M19,9 V13 M6,9 V13 M10,9 V13"),
        [DeviceKind.Keyboard] = Geometry.Parse("M3,4 H19 Q21,4 21,6 V16 Q21,18 19,18 H3 Q1,18 1,16 V6 Q1,4 3,4 Z M5,8 h0.5 M9,8 h0.5 M13,8 h0.5 M17,8 h0.5 M5,11 h0.5 M9,11 h0.5 M13,11 h0.5 M17,11 h0.5 M7,14 H15"),
        [DeviceKind.Mouse] = Geometry.Parse("M4,9 A7,7 0 0 1 18,9 V13 A7,7 0 0 1 4,13 Z M11,6 V9"),
        [DeviceKind.Headphones] = Geometry.Parse("M2,14 V11 A9,9 0 0 1 20,11 V14 M2,12 H6 V19 H5 Q2,19 2,16 Z M20,12 H16 V19 H17 Q20,19 20,16 Z"),
        [DeviceKind.Controller] = Geometry.Parse("M7,6 H15 Q19,6 20,13 L21,17 Q20,21 16,17 L14,15 H8 L6,17 Q2,21 1,17 L2,13 Q3,6 7,6 Z M5,11 H9 M7,9 V13 M14,12 h0.3 M17,10 h0.3"),
        [DeviceKind.Pen] = Geometry.Parse("M3,15 L15,3 Q16,2 17,3 L19,5 Q20,6 19,7 L7,19 L2,20 Z M13,5 L17,9"),
        [DeviceKind.Trackpad] = Geometry.Parse("M4,3 H18 Q20,3 20,5 V17 Q20,19 18,19 H4 Q2,19 2,17 V5 Q2,3 4,3 Z M2,14 H20 M11,14 V19"),
        [DeviceKind.Speaker] = Geometry.Parse("M4,2 H18 V20 H4 Z M10,6 H12 M7,13 A4,4 0 1 1 15,13 A4,4 0 1 1 7,13")
    };
    public string Connection { get; }
    public string? Hint { get; }
    public bool HasReading => Hint is null;

    public IReadOnlyList<BatteryPart> Parts { get; }

    public string Summary => $"{Name}: {(HasReading ? Describe(Parts) : "Waiting for data")}";

    public static string Describe(IEnumerable<BatteryPart> parts) => string.Join(", ", parts.Select(p => $"{p.Label} {p.Text}"));
}

public sealed class BatteryPart(string label, BatteryLevel? level, DateTimeOffset now, int threshold)
{
    private readonly bool _isFresh = level?.IsFresh(now) ?? false;

    public string Label => level is not null && !_isFresh
        ? label == "Battery" ? "Last known" : $"{label} (last known)"
        : label;

    public string Text => level?.DisplayText ?? "–";

    public double Percent => level?.Percent ?? 0;

    public bool IsCharging => _isFresh && level!.IsCharging;

    public IBrush Brush => BatteryColors.For(_isFresh ? level!.Percent : null, threshold);

    public double Opacity => _isFresh ? 1 : 0.65;

    public string? LastSeen => level is null ? null : level.LastKnownOnly ? "Last known value · measurement time unknown"
        : $"Last seen {level.SeenAt.LocalDateTime:g}";
}
