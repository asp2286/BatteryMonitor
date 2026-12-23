namespace BatteryMonitor.Core;

public readonly record struct BatteryReading(int Percent, bool IsCharging);

/// <summary>
/// Battery levels decoded from the "proximity pairing" message that AirPods broadcast over Bluetooth LE.
/// A part is null when the packet does not report it.
/// </summary>
/// <remarks>
/// Apple does not document the format. Offsets, after the 2-byte company ID:
/// 0 type (07), 1 length (19), 2 mode (01 = paired), 3-4 model ID (little-endian), 5 status,
/// 6 earbud levels (one per nibble), 7 charging flags (high nibble) and case level (low nibble).
/// The remaining bytes are not used. Levels are rounded down to 10% (8 was seen at 89%); 15 means "not available".
/// </remarks>
public sealed record AirPodsPacket(ushort ModelId, BatteryReading? Left, BatteryReading? Right, BatteryReading? Case)
{
    private const int PacketLength = 27;

    public static AirPodsPacket? TryParse(ReadOnlySpan<byte> data)
    {
        if (data.Length != PacketLength || data[0] != 0x07 || data[1] != 0x19 || data[2] != 0x01)
            return null;

        var modelId = (ushort)(data[3] | data[4] << 8);
        if (!AirPodsModels.IsSupported(modelId))
            return null;

        int flags = data[7] >> 4;
        var high = ToReading(data[6] >> 4, (flags & 0b0010) != 0);
        var low = ToReading(data[6] & 0x0F, (flags & 0b0001) != 0);
        var caseReading = ToReading(data[7] & 0x0F, (flags & 0b0100) != 0);

        // The broadcasting earbud decides the nibble order; this bit tells which one it is.
        bool leftIsLow = (data[5] & 0x20) != 0;
        return leftIsLow
            ? new AirPodsPacket(modelId, low, high, caseReading)
            : new AirPodsPacket(modelId, high, low, caseReading);
    }

    private static BatteryReading? ToReading(int level, bool isCharging) =>
        level <= 10 ? new BatteryReading(level * 10, isCharging) : null;
}
