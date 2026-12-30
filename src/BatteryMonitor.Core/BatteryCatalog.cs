namespace BatteryMonitor.Core;

/// <summary>Each reader replaces its own snapshot. Merge before filtering or generating alerts.</summary>
public sealed class BatteryCatalog
{
    private readonly Dictionary<string, IReadOnlyList<BatteryDevice>> _sources = [];

    public void Replace(string source, IReadOnlyList<BatteryDevice> devices) => _sources[source] = devices;

    public IReadOnlyList<BatteryDevice> Snapshot(DateTimeOffset now, bool forDiagnostics = false)
    {
        // Receiver slots retain their own IDs. Only direct devices share a physical container.
        return _sources.Values.SelectMany(devices => devices)
            .Where(d => forDiagnostics || d.Diagnostics?.DiagnosticsOnly != true)
            .GroupBy(d => d.ContainerId is Guid id && id != Guid.Empty ? $"bt:{id:N}" : d.Id)
            .Select(group =>
            {
                // Keep a detailed live report ahead of an aggregate from Windows.
                var best = group.OrderByDescending(d => d.Diagnostics?.DiagnosticsOnly != true)
                    .ThenByDescending(d => d.Parts.Any(p => p.Level?.IsFresh(now) == true))
                    .ThenByDescending(d => d.Parts.Count(p => p.Level is not null))
                    .ThenByDescending(d => d.Parts.Max(p => p.Level?.SeenAt))
                    .ThenBy(d => d.Id, StringComparer.Ordinal).First();
                if (forDiagnostics && best.Diagnostics is { } info)
                {
                    var checks = group.SelectMany(d => d.Diagnostics?.Checks ?? []).Distinct().ToArray();
                    var product = info.Product ?? group.Select(d => d.Diagnostics?.Product).FirstOrDefault(p => p != null);
                    best = best with { Diagnostics = info with { Checks = checks, Product = product } };
                }
                return best with { Id = group.Key, IsConnected = group.Any(d => d.IsConnected) };
            }).ToArray();
    }
}
