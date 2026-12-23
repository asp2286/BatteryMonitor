namespace BatteryMonitor.Core;

/// <summary>Decides when to warn about a low battery: once per discharge for each part of a device.</summary>
/// <remarks>Not thread-safe.</remarks>
public sealed class LowBatteryAlerts
{
    /// <summary>A battery is low below this level.</summary>
    public const int LowBelow = 20;

    // Higher than LowBelow, so a level that flickers around the limit does not warn again.
    private const int ResetFrom = 30;

    private readonly HashSet<(string Device, string Part)> _warned = [];

    /// <summary>Returns the low parts to warn about, or an empty list when nothing new became low.</summary>
    public IReadOnlyList<DevicePart> Update(AirPodsStatus status)
    {
        bool hasNew = false;
        foreach (var (label, level) in status.Parts)
        {
            if (level is null)
                continue;

            if (level.IsCharging || level.Percent >= ResetFrom)
                _warned.Remove((status.Name, label));
            else if (level.Percent < LowBelow)
                hasNew |= _warned.Add((status.Name, label));
        }

        return hasNew ? [.. status.Parts.Where(p => _warned.Contains((status.Name, p.Label)))] : [];
    }
}
