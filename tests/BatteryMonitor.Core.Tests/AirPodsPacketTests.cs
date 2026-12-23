using BatteryMonitor.Core;

namespace BatteryMonitor.Core.Tests;

public class AirPodsPacketTests
{
    // Readable part of a packet captured from real AirPods Pro. The rest of the packet is not used.
    private const string Captured = "0719010E2075AAB9310004";

    internal static byte[] Packet(string head)
    {
        var data = new byte[27];
        Convert.FromHexString(head).CopyTo(data, 0);
        return data;
    }

    [Fact]
    public void Decodes_captured_packet()
    {
        var packet = AirPodsPacket.TryParse(Packet(Captured));

        Assert.Equal(new AirPodsPacket(0x200E, new(100, true), new(100, true), new(90, false)), packet);
    }

    [Theory]
    [InlineData("0719010E20755A1F", 100, true, 50, false)]  // status bit 0x20 set: left is the low nibble
    [InlineData("0719010E20555A1F", 50, false, 100, true)]  // bit clear: left is the high nibble
    [InlineData("0719010E20755A2F", 100, false, 50, true)]
    [InlineData("0719010E20555A2F", 50, true, 100, false)]
    public void Status_bit_selects_earbud_order(string head, int left, bool leftCharging, int right, bool rightCharging)
    {
        var packet = AirPodsPacket.TryParse(Packet(head))!;

        Assert.Equal(new BatteryReading(left, leftCharging), packet.Left);
        Assert.Equal(new BatteryReading(right, rightCharging), packet.Right);
    }

    [Fact]
    public void Decodes_charging_case() =>
        Assert.Equal(new BatteryReading(30, true), AirPodsPacket.TryParse(Packet("0719010E2075AA43"))!.Case);

    [Fact]
    public void Unavailable_parts_are_null()
    {
        var packet = AirPodsPacket.TryParse(Packet("0719010E2075F00F"))!;

        Assert.Equal(new BatteryReading(0, false), packet.Left);
        Assert.Null(packet.Right);
        Assert.Null(packet.Case);
    }

    [Theory]
    [InlineData("1019010E2075AAB9")]  // another Apple message type
    [InlineData("0719000E2075AAB9")]  // pairing mode, different layout
    [InlineData("0719010A2075AAB9")]  // AirPods Max, not supported
    public void Rejects_other_packets(string head) => Assert.Null(AirPodsPacket.TryParse(Packet(head)));

    [Fact]
    public void Rejects_wrong_length()
    {
        Assert.Null(AirPodsPacket.TryParse([]));
        Assert.Null(AirPodsPacket.TryParse(Packet(Captured).AsSpan(0, 26)));
    }
}
