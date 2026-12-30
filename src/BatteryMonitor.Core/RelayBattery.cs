using System.Buffers.Binary;

namespace BatteryMonitor.Core;

/// <summary>HID-Relay HRB v1. Each GET_REPORT is a complete snapshot, even after a counter wrap.</summary>
public static class RelayBattery
{
    public const byte ReportId = 0x01;
    private const int SlotSize = 16;
    private const int ServiceFound = 3;
    private const int Pending = 1, Valid = 2, Stale = 3, Unavailable = 4;

    public static bool IsSession(string id) => id.StartsWith("relay-ble:", StringComparison.Ordinal);

    private static bool HasHeader(ReadOnlySpan<byte> report) =>
        report.Length == 40 && report[0] == ReportId && report[1..4].SequenceEqual("HRB"u8)
        && report[4] == 1 && report[5] == 0;

    internal static uint Token(ReadOnlySpan<byte> report, int slot) => HasHeader(report)
        ? BinaryPrimitives.ReadUInt32LittleEndian(report[(8 + slot * SlotSize)..]) : 0;

    public static IReadOnlyList<BatteryDevice> ParseSnapshot(
        ReadOnlySpan<byte> report, string receiver, DateTimeOffset now) =>
        ParseSession(report, receiver, now, null);

    internal static IReadOnlyList<BatteryDevice> ParseSession(
        ReadOnlySpan<byte> report, string receiver, DateTimeOffset now, RelayIdentity[]? slots)
    {
        if (!HasHeader(report))
            return [];

        // The counter at 6..7 tracks changes, not age. USB polling can skip updates.
        var devices = new List<BatteryDevice>(2);
        uint previousToken = 0;
        for (int offset = 8; offset < report.Length; offset += SlotSize)
        {
            var slot = report.Slice(offset, SlotSize);
            uint token = BinaryPrimitives.ReadUInt32LittleEndian(slot);
            if (token == 0)
            {
                if (slot.ContainsAnyExcept((byte)0))
                    return [];
                continue;
            }

            int role = slot[4], service = slot[5], count = slot[6], flags = slot[7];
            if (token == previousToken || role > 3 || service is < 1 or > 4 ||
                (service == ServiceFound ? count is < 1 or > 3 : count != 0) ||
                flags > 1 || (flags == 1 && count != 3) ||
                slot[(8 + count * 2)..].ContainsAnyExcept((byte)0))
                return [];
            previousToken = token;

            var parts = new DevicePart[count];
            bool waiting = false;
            for (int i = 0; i < count; i++)
            {
                int state = slot[8 + 2 * i], percent = slot[9 + 2 * i];
                if (state is < Pending or > Unavailable ||
                    (state is Valid or Stale ? percent > 100 : percent != 0))
                    return [];

                waiting |= state == Pending;
                BatteryLevel? level = state is Valid or Stale
                    ? new BatteryLevel(percent, false, now, LastKnownOnly: state == Stale) : null;
                parts[i] = new DevicePart(count == 1 ? "Battery" : $"Battery {i + 1}", level);
            }

            bool hidden = !waiting && parts.All(p => p.Level is null);
            if (hidden && slots == null)
                continue;

            var (kind, name) = role switch
            {
                1 => (DeviceKind.Keyboard, "BLE keyboard"),
                2 => (DeviceKind.Mouse, "BLE mouse"),
                _ => (DeviceKind.Unknown, "BLE device")
            };
            var identity = slots?[(offset - 8) / SlotSize] ?? default;
            var status = service switch
            {
                1 => CheckResult.Pending,
                2 => CheckResult.NoService,
                4 => CheckResult.Failed,
                _ when waiting && parts.All(p => p.Level == null) => CheckResult.Pending,
                _ => DeviceDiagnostics.ResultOf(parts, now)
            };
            var checks = new List<SourceCheck> { new(BatterySource.RelayBattery, status) };
            if (slots != null)
                checks.Add(new(BatterySource.RelayIdentity, identity.Token == token ? identity.Status : CheckResult.Pending));
            name = identity.Name ?? name;
            // A token belongs to this connection only. The USB container is shared with the mouse.
            devices.Add(new BatteryDevice($"relay-ble:{receiver}:{token:x8}", name, "HID-Relay", true, parts,
                waiting ? "Waiting for a battery reading." : "No current battery reading.", kind)
            {
                Diagnostics = new(DeviceTransport.BleRelay, checks.ToArray(), identity.Product, hidden)
            });
        }

        if (devices.Count == 2 && devices[0].Name == devices[1].Name)
            for (int i = 0; i < devices.Count; i++)
                devices[i] = devices[i] with { Name = $"{devices[i].Name} {i + 1}" };
        return devices;
    }
}
