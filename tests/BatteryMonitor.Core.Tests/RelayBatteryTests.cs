using System.Text.Json;
using BatteryMonitor.Core;

namespace BatteryMonitor.Core.Tests;

public class RelayBatteryTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;

    // The firmware's v1 reference report. Slot 0 is really at zero, slot 1 has a pending second cell.
    private static byte[] Reference() => Convert.FromHexString(
        "0148524201000700" + "2a000000010301000200000000000000" + "2b000000020302000249010000000000");

    private static IReadOnlyList<BatteryDevice> Parse(byte[] data, string mount = "usb") =>
        RelayBattery.ParseSnapshot(data, mount, Now);

    [Fact]
    public void Decodes_reference_report_without_merging_the_two_peripherals()
    {
        var devices = Parse(Reference());
        Assert.Equal(2, devices.Count);
        Assert.Equal("BLE keyboard", devices[0].Name);
        Assert.Equal(DeviceKind.Keyboard, devices[0].Kind);
        Assert.Equal("HID-Relay", devices[0].Connection);
        Assert.Equal(new BatteryLevel(0, false, Now), Assert.Single(devices[0].Parts).Level);
        Assert.Equal(DeviceKind.Mouse, devices[1].Kind);
        Assert.Equal(73, devices[1].Parts[0].Level?.Percent);
        Assert.Null(devices[1].Parts[1].Level);
        Assert.Equal(0, BatteryDevice.LowestPercent(devices, Now));
        Assert.NotEqual(devices[0].Id, devices[1].Id);
        Assert.Null(devices[0].ContainerId);
    }

    [Fact]
    public void Captured_keyboard_can_disconnect_and_return_with_a_new_token()
    {
        var first = Convert.FromHexString("01485242010003000100000001030100021f00000000000000000000000000000000000000000000");
        var empty = Convert.FromHexString("01485242010004000000000000000000000000000000000000000000000000000000000000000000");
        var next = Convert.FromHexString("01485242010008000200000001030100022000000000000000000000000000000000000000000000");
        var last = Convert.FromHexString("01485242010021000200000001030100023500000000000000000000000000000000000000000000");
        var a = Assert.Single(Parse(first));
        Assert.Equal(31, a.Parts[0].Level?.Percent);
        Assert.Empty(Parse(empty));
        var b = Assert.Single(Parse(next));
        Assert.NotEqual(a.Id, b.Id);
        Assert.Equal(32, b.Parts[0].Level?.Percent);
        var c = Assert.Single(Parse(last));
        Assert.Equal(b.Id, c.Id);
        Assert.Equal(53, c.Parts[0].Level?.Percent);
        Assert.NotEqual(c.Id, Assert.Single(Parse(last, "new mount")).Id);
        var settings = new AppSettings().WithStyle(c.Id, "Desk alias", DeviceKind.Keyboard);
        Assert.Equal("Desk alias", settings.Customize(c).Name);
        Assert.NotEqual("Desk alias", settings.Customize(a).Name);
        Assert.DoesNotContain("Desk alias", JsonSerializer.Serialize(settings));
    }

    [Fact]
    public void Stale_zero_is_last_known_only_and_never_creates_an_alert()
    {
        var data = Reference();
        data[16] = 3;
        var devices = Parse(data);
        Assert.True(devices[0].Parts[0].Level?.LastKnownOnly);
        Assert.Null(devices[0].FreshOnly(Now).Parts[0].Level);
        Assert.Empty(new LowBatteryAlerts().Update(devices[0]));
        Assert.Equal(73, BatteryDevice.LowestPercent(devices, Now));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void Discovery_states_without_batteries_do_not_invent_a_level(byte state)
    {
        var data = Reference();
        data[13] = state;
        data[14] = data[16] = 0;
        Assert.Equal(DeviceKind.Mouse, Assert.Single(Parse(data)).Kind);
    }

    [Fact]
    public void Keeps_cell_order_and_handles_counter_wrap_and_overflow_flag()
    {
        var data = Reference();
        data[6] = data[7] = 255;
        data[30] = 3;
        data[31] = 1;
        data[34] = 4;
        data[36] = 2;
        data[37] = 100;
        var mouse = Parse(data)[1];
        Assert.Equal(3, mouse.Parts.Count);
        Assert.Null(mouse.Parts[1].Level);
        Assert.Equal(100, mouse.Parts[2].Level?.Percent);
        data[6] = data[7] = 0;
        data[37] = 64;
        Assert.Equal(64, Parse(data)[1].Parts[2].Level?.Percent);
    }

    [Theory]
    [InlineData(0, 0xB1)]
    [InlineData(1, 0)]
    [InlineData(4, 2)]
    [InlineData(5, 1)]
    [InlineData(8, 0)]
    [InlineData(12, 4)]
    [InlineData(13, 2)]
    [InlineData(14, 4)]
    [InlineData(15, 1)]
    [InlineData(15, 2)]
    [InlineData(16, 5)]
    [InlineData(17, 101)]
    [InlineData(19, 7)]
    [InlineData(23, 1)]
    [InlineData(24, 42)]
    [InlineData(35, 1)]
    public void Rejects_invalid_snapshots_including_duplicate_tokens(int index, byte value)
    {
        var data = Reference();
        data[index] = value;
        Assert.Empty(Parse(data));
    }

    [Fact]
    public void Rejects_wrong_size_and_padded_empty_replies()
    {
        Assert.Empty(Parse(Reference()[..39]));
        Assert.Empty(Parse([.. Reference(), 0]));
        var data = new byte[40];
        data[0] = 1;
        Assert.Empty(Parse(data));
    }
}
