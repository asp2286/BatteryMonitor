namespace BatteryMonitor.Core;

public sealed record PairedAirPods(string Name, ushort ModelId);

public sealed record AirPodsAdvertisement(ulong Address, int Rssi, DateTimeOffset Timestamp, AirPodsPacket Packet);

public sealed record BatteryLevel(int Percent, bool IsCharging, DateTimeOffset SeenAt)
{
    private static readonly TimeSpan FreshFor = TimeSpan.FromMinutes(5);

    public bool IsFresh(DateTimeOffset now) => now - SeenAt < FreshFor;
}

public readonly record struct DevicePart(string Label, BatteryLevel? Level);

public sealed record AirPodsStatus(string Name, BatteryLevel? Left, BatteryLevel? Right, BatteryLevel? Case)
{
    public IReadOnlyList<DevicePart> Parts => [new("Left", Left), new("Right", Right), new("Case", Case)];
}

/// <summary>Keeps the last known battery levels of the AirPods paired with this computer.</summary>
/// <remarks>
/// Packets carry a random address and no owner, so they are matched to paired AirPods by model ID.
/// If someone nearby has the same model, the stronger signal wins. Two paired AirPods of one model
/// cannot be told apart and share an entry. Not thread-safe.
/// </remarks>
public sealed class AirPodsTracker
{
    private const int StrongerByDb = 10;
    private static readonly TimeSpan SourceTimeout = TimeSpan.FromSeconds(10);

    private readonly Dictionary<ushort, Entry> _entries = [];

    public IEnumerable<AirPodsStatus> Devices => _entries.Values.Select(e => e.Status).OrderBy(s => s.Name, StringComparer.CurrentCulture);

    /// <summary>Replaces the list of paired AirPods, keeping the levels of those that are still paired.</summary>
    public void SetPaired(IEnumerable<PairedAirPods> paired)
    {
        var names = paired
            .GroupBy(d => d.ModelId)
            .ToDictionary(g => g.Key, g => string.Join(" / ", g.Select(d => d.Name).Order(StringComparer.Ordinal)));

        foreach (var gone in _entries.Keys.Where(id => !names.ContainsKey(id)).ToList())
            _entries.Remove(gone);

        foreach (var (modelId, name) in names)
        {
            if (_entries.TryGetValue(modelId, out var entry))
                entry.Status = entry.Status with { Name = name };
            else
                _entries.Add(modelId, new Entry(new AirPodsStatus(name, null, null, null)));
        }
    }

    /// <summary>Returns false when the packet was ignored as coming from someone else's AirPods.</summary>
    public bool Process(AirPodsAdvertisement advertisement)
    {
        var (address, rssi, timestamp, packet) = advertisement;
        if (!_entries.TryGetValue(packet.ModelId, out var entry))
            return false;

        bool accept = address == entry.Address
            || timestamp - entry.LastSeen > SourceTimeout
            || rssi >= entry.Rssi + StrongerByDb;
        if (!accept)
            return false;

        entry.Address = address;
        entry.Rssi = rssi;
        entry.LastSeen = timestamp;
        entry.Status = entry.Status with
        {
            // A part missing from this packet keeps its last known level and goes stale by itself.
            Left = Merge(entry.Status.Left, packet.Left, timestamp),
            Right = Merge(entry.Status.Right, packet.Right, timestamp),
            Case = Merge(entry.Status.Case, packet.Case, timestamp),
        };
        return true;
    }

    /// <summary>The lowest level that is still fresh, or null when there is none.</summary>
    public int? GetLowestPercent(DateTimeOffset now) =>
        _entries.Values
            .SelectMany(e => e.Status.Parts)
            .Where(part => part.Level?.IsFresh(now) == true)
            .Min(part => part.Level?.Percent);

    private static BatteryLevel? Merge(BatteryLevel? last, BatteryReading? reading, DateTimeOffset timestamp) =>
        reading is { } r ? new BatteryLevel(r.Percent, r.IsCharging, timestamp) : last;

    private sealed class Entry(AirPodsStatus status)
    {
        public AirPodsStatus Status { get; set; } = status;
        public ulong Address { get; set; }
        public int Rssi { get; set; }
        public DateTimeOffset LastSeen { get; set; } = DateTimeOffset.MinValue;
    }
}
