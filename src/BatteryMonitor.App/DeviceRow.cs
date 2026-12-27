using Avalonia.Media;
using BatteryMonitor.Core;

namespace BatteryMonitor.App;

/// <summary>Display values of one device. Rebuilt on every refresh.</summary>
public sealed class DeviceRow
{
    public DeviceRow(BatteryDevice status, DateTimeOffset now, int threshold, bool isListening = true)
    {
        Name = status.Name;
        Connection = status.Connection;
        if (status.Parts.All(p => p.Level is null))
            Hint = !isListening && Connection == "Bluetooth"
                ? "Turn on Bluetooth to receive battery readings."
                : status.WaitingHint ?? "Waiting for a battery reading.";
        Parts = [.. status.Parts.Select(p => new BatteryPart(p.Label, p.Level, now, threshold))];
    }

    public string Name { get; }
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

    public string Label => label;

    public string Text => level?.DisplayText ?? "–";

    public double Percent => level?.Percent ?? 0;

    public bool IsCharging => _isFresh && level!.IsCharging;

    public IBrush Brush => BatteryColors.For(_isFresh ? level!.Percent : null, threshold);

    public double Opacity => _isFresh ? 1 : 0.65;

    public string? LastSeen => level is null ? null : $"Last seen {level.SeenAt.LocalDateTime:g}";
}
