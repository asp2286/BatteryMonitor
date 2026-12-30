namespace BatteryMonitor.Core;

public sealed record BatteryLevel(int Percent, bool IsCharging, DateTimeOffset SeenAt, bool RoundedToTens = false,
    bool LastKnownOnly = false)
{
    public bool IsFresh(DateTimeOffset now) => !LastKnownOnly && SeenAt <= now && now - SeenAt < TimeSpan.FromMinutes(5);

    public string DisplayText => (RoundedToTens, Percent) switch
    {
        (true, 0) => "<10%",
        (true, < 100) => $"{Percent}%+",
        _ => $"{Percent}%"
    };
}

public readonly record struct DevicePart(string Label, BatteryLevel? Level);

/// <summary>A device can have one battery or several independently updated parts.</summary>
public sealed record BatteryDevice(
    string Id, string Name, string Connection, bool IsConnected, IReadOnlyList<DevicePart> Parts,
    string? WaitingHint = null, DeviceKind Kind = DeviceKind.Unknown, Guid? ContainerId = null)
{
    public DeviceDiagnostics? Diagnostics { get; init; }

    public bool IsVisible(DeviceFilter filter, DateTimeOffset now) =>
        filter == DeviceFilter.All || IsConnected ||
        (filter == DeviceFilter.Active && Parts.Any(p => p.Level?.IsFresh(now) == true));

    public BatteryDevice FreshOnly(DateTimeOffset now) => this with
    {
        Parts = [.. Parts.Select(p => p.Level?.IsFresh(now) == true ? p : new DevicePart(p.Label, null))]
    };

    public static int? LowestPercent(IEnumerable<BatteryDevice> devices, DateTimeOffset now) =>
        devices.SelectMany(d => d.Parts)
            .Where(p => p.Level?.IsFresh(now) == true)
            .Min(p => p.Level?.Percent);
}
