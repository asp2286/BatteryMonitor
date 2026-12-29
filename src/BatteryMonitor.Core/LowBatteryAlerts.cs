namespace BatteryMonitor.Core;

/// <summary>Decides when to warn about a low battery: once per discharge for each part of a device.</summary>
/// <remarks>Not thread-safe.</remarks>
public sealed class LowBatteryAlerts(int lowBelow = 20)
{
    // One step above the threshold, so a level that flickers around the limit does not warn again.
    private readonly int _resetFrom = lowBelow + 10;

    private readonly HashSet<(string Device, string Part)> _warned = [];

    /// <summary>Returns the low parts to warn about, or an empty list when nothing new became low.</summary>
    public IReadOnlyList<DevicePart> Update(BatteryDevice status)
    {
        bool hasNew = false;
        foreach (var (label, level) in status.Parts)
        {
            if (level is null || level.LastKnownOnly)
                continue;

            if (level.IsCharging || level.Percent >= _resetFrom)
                _warned.Remove((status.Id, label));
            else if (level.Percent < lowBelow)
                hasNew |= _warned.Add((status.Id, label));
        }

        return hasNew ? [.. status.Parts.Where(p => p.Level is { LastKnownOnly: false } reading
            && reading.Percent < lowBelow && _warned.Contains((status.Id, p.Label)))] : [];
    }
}
