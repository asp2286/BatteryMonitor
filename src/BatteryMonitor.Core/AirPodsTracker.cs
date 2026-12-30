namespace BatteryMonitor.Core;

public sealed record PairedAirPods(string Name, ushort ModelId, bool IsConnected = false, Guid? ContainerId = null);

public sealed record AirPodsAdvertisement(ulong Address, int Rssi, DateTimeOffset Timestamp, AirPodsPacket Packet);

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

    public IEnumerable<BatteryDevice> Devices => _entries.Values.Select(e => e.Device).OrderBy(s => s.Name, StringComparer.CurrentCulture);

    /// <summary>Replaces the list of paired AirPods, keeping the levels of those that are still paired.</summary>
    public void SetPaired(IEnumerable<PairedAirPods> paired)
    {
        var groups = paired
            .GroupBy(d => d.ModelId)
            .ToDictionary(g => g.Key, g => new
            {
                Name = string.Join(" / ", g.Select(d => d.Name).Order(StringComparer.Ordinal)),
                Connected = g.Any(d => d.IsConnected),
                Container = g.Count() == 1 ? g.First().ContainerId : null
            });

        foreach (var gone in _entries.Keys.Where(id => !groups.ContainsKey(id)).ToList())
            _entries.Remove(gone);

        foreach (var (modelId, group) in groups)
        {
            if (!_entries.TryGetValue(modelId, out var entry))
            {
                entry = new Entry(modelId);
                _entries.Add(modelId, entry);
            }
            entry.Name = group.Name;
            entry.IsConnected = group.Connected;
            entry.ContainerId = group.Container;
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
        // A missing part keeps its own last reading and timestamp.
        entry.Left = Merge(entry.Left, packet.Left);
        entry.Right = Merge(entry.Right, packet.Right);
        entry.Case = Merge(entry.Case, packet.Case);
        return true;

        BatteryLevel? Merge(BatteryLevel? last, BatteryReading? reading) => reading is { } r
            ? new BatteryLevel(r.Percent, r.IsCharging, timestamp, RoundedToTens: true)
            : last;
    }

    private sealed class Entry(ushort modelId)
    {
        public string Name { get; set; } = "";
        public bool IsConnected { get; set; }
        public Guid? ContainerId { get; set; }
        public BatteryLevel? Left { get; set; }
        public BatteryLevel? Right { get; set; }
        public BatteryLevel? Case { get; set; }
        public BatteryDevice Device => new($"airpods:{modelId:X4}", Name, "Bluetooth", IsConnected,
            [new("Left", Left), new("Right", Right), new("Case", Case)],
            "Open the case near this PC to update battery levels.", DeviceKind.Headphones, ContainerId)
        {
            Diagnostics = new(DeviceTransport.BleAdvertisement,
                [new(BatterySource.AirPods, Left is null && Right is null && Case is null
                    ? CheckResult.NoReading : CheckResult.Observed)])
        };

        public ulong Address { get; set; }
        public int Rssi { get; set; }
        public DateTimeOffset LastSeen { get; set; } = DateTimeOffset.MinValue;
    }
}
