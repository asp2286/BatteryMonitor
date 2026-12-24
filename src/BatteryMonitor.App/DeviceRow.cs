using Avalonia.Media;
using BatteryMonitor.Core;

namespace BatteryMonitor.App;

/// <summary>Display values of one device. Rebuilt on every refresh.</summary>
public sealed class DeviceRow
{
    public DeviceRow(AirPodsStatus status, DateTimeOffset now, int threshold)
    {
        Name = status.Name;
        Parts = [.. status.Parts.Select(p => new BatteryPart(p.Label, p.Level, now, threshold))];
    }

    public string Name { get; }

    public IReadOnlyList<BatteryPart> Parts { get; }

    public string Summary => $"{Name}: {Describe(Parts)}";

    public static string Describe(IEnumerable<BatteryPart> parts) => string.Join(", ", parts.Select(p => $"{p.Label} {p.Text}"));
}

public sealed class BatteryPart(string label, BatteryLevel? level, DateTimeOffset now, int threshold)
{
    private readonly bool _isFresh = level?.IsFresh(now) ?? false;

    public string Label => label;

    // AirPods round down to 10%, so 80 means 80 to 89.
    public string Text => level?.Percent switch
    {
        null => "–",
        0 => "<10%",
        100 => "100%",
        { } percent => $"{percent}%+",
    };

    public double Percent => level?.Percent ?? 0;

    public bool IsCharging => _isFresh && level!.IsCharging;

    public IBrush Brush => BatteryColors.For(_isFresh ? level!.Percent : null, threshold);

    public double Opacity => _isFresh ? 1 : 0.65;

    public string? LastSeen => level is null ? null : $"Last seen {level.SeenAt.LocalDateTime:g}";
}
