namespace BatteryMonitor.Core;

/// <summary>Each reader replaces its own snapshot. Merge before filtering or generating alerts.</summary>
public sealed class BatteryCatalog
{
    private readonly Dictionary<string, IReadOnlyList<BatteryDevice>> _sources = [];

    public void Replace(string source, IReadOnlyList<BatteryDevice> devices) => _sources[source] = devices;

    public IReadOnlyList<BatteryDevice> Snapshot(DateTimeOffset now)
    {
        // Receiver slots retain their own IDs. Only direct devices share a physical container.
        return _sources.Values.SelectMany(devices => devices)
            .GroupBy(d => d.ContainerId is Guid id && id != Guid.Empty ? $"bt:{id:N}" : d.Id)
            .Select(group =>
            {
                // Keep a detailed live report ahead of an aggregate from Windows.
                var best = group.OrderByDescending(d => d.Parts.Any(p => p.Level?.IsFresh(now) == true))
                    .ThenByDescending(d => d.Parts.Count(p => p.Level is not null))
                    .ThenByDescending(d => d.Parts.Max(p => p.Level?.SeenAt))
                    .ThenBy(d => d.Id, StringComparer.Ordinal).First();
                return best with { Id = group.Key, IsConnected = group.Any(d => d.IsConnected) };
            }).ToArray();
    }
}
