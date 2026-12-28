using BatteryMonitor.Core;

namespace BatteryMonitor.Core.Tests;

public class BluetoothBatteryTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;

    [Theory]
    [InlineData("00", 0)]
    [InlineData("20", 32)]
    [InlineData("64", 100)]
    [InlineData("65", null)]
    [InlineData("FF", null)]
    [InlineData("0001", null)]
    [InlineData("", null)]
    public void Standard_level_is_one_byte_and_zero_is_valid(string hex, int? expected)
    {
        var value = BluetoothBattery.Parse(Convert.FromHexString(hex), Now);
        Assert.Equal(expected, value?.Percent);
        if (value != null)
        {
            Assert.False(value.IsCharging);
            Assert.Equal($"{expected}%", value.DisplayText);
        }
    }

    [Fact]
    public void Composite_keyboard_prefers_primary_category_then_appearance_then_HID()
    {
        string[] reports = ["HID_DEVICE_UP:0001_U:0002", "HID_DEVICE_UP:0001_U:0006"];
        Assert.Equal(DeviceKind.Keyboard, BluetoothBattery.Classify(["Input.Keyboard"], 0x03C2, reports));
        Assert.Equal(DeviceKind.Keyboard, BluetoothBattery.Classify([], 0x03C1, reports));
        Assert.Equal(DeviceKind.Mouse, BluetoothBattery.Classify([], 0x03C2, reports));
        Assert.Equal(DeviceKind.Keyboard, BluetoothBattery.Classify([], 0, reports));
        Assert.Equal(DeviceKind.Unknown, BluetoothBattery.Classify(["Unknown"], 0, []));
    }

    [Fact]
    public void Windows_cache_alone_cannot_create_or_renew_a_low_alert()
    {
        var initial = BluetoothBattery.ObserveWindows(15, null, Now)!;
        Assert.False(initial.IsFresh(Now));
        var catalog = new BatteryCatalog();
        catalog.Replace("windows", [Keyboard("kb", initial)]);
        Assert.Null(BatteryDevice.LowestPercent(catalog.Snapshot(Now), Now));
        var alerts = new LowBatteryAlerts();
        Assert.Empty(alerts.Update(Keyboard("kb", initial).FreshOnly(Now)));
        Assert.Same(initial, BluetoothBattery.ObserveWindows(15, initial, Now.AddMinutes(1)));
        var changed = BluetoothBattery.ObserveWindows(14, initial, Now)!;
        Assert.Single(alerts.Update(Keyboard("kb", changed).FreshOnly(Now)));
        var expired = BluetoothBattery.ObserveWindows(14, changed, Now.AddMinutes(5))!;
        Assert.False(expired.IsFresh(Now.AddMinutes(5)));
        Assert.Null(BluetoothBattery.ObserveWindows(255, changed, Now));
    }

    [Fact]
    public void Switching_sources_keeps_one_device_and_one_alert()
    {
        var id = Guid.NewGuid();
        var catalog = new BatteryCatalog();
        var alerts = new LowBatteryAlerts();
        var windows = Keyboard("a", new(11, false, Now.AddSeconds(-1))) with { ContainerId = id };
        var ble = Keyboard("b", new(12, false, Now)) with { ContainerId = id };
        catalog.Replace("windows", [windows]);
        catalog.Replace("ble", [ble]);
        var first = Assert.Single(catalog.Snapshot(Now));
        Assert.Equal(12, first.Parts[0].Level!.Percent);
        Assert.Single(alerts.Update(first));
        catalog.Replace("ble", []);
        var fallback = Assert.Single(catalog.Snapshot(Now));
        Assert.Equal(first.Id, fallback.Id);
        Assert.Empty(alerts.Update(fallback));
        catalog.Replace("windows", []);
        Assert.Empty(catalog.Snapshot(Now));
    }

    [Fact]
    public void Fresh_parts_win_over_an_aggregate_but_stale_parts_do_not()
    {
        var id = Guid.NewGuid();
        var aggregate = Keyboard("a", new(90, false, Now)) with { ContainerId = id };
        var detail = aggregate with
        {
            Id = "b", Parts = [new("Battery 1", new(20, false, Now.AddMinutes(-4))), new("Battery 2", new(80, false, Now.AddMinutes(-4)))]
        };
        var catalog = new BatteryCatalog();
        catalog.Replace("battery", [aggregate, detail]);
        Assert.Equal(20, BatteryDevice.LowestPercent(catalog.Snapshot(Now), Now));
        var later = Now.AddMinutes(1);
        Assert.Equal(90, BatteryDevice.LowestPercent(catalog.Snapshot(later), later));
    }

    [Fact]
    public void Duplicate_names_and_unknown_containers_are_not_identity()
    {
        var catalog = new BatteryCatalog();
        catalog.Replace("receiver", [Keyboard("slot1", new(50, false, Now)) with { ContainerId = Guid.Empty },
            Keyboard("slot2", new(70, false, Now)) with { ContainerId = Guid.Empty }]);
        catalog.Replace("ble", [Keyboard("direct", new(32, false, Now))]);
        Assert.Equal(3, catalog.Snapshot(Now).Count);
        Assert.Equal(32, BatteryDevice.LowestPercent(catalog.Snapshot(Now), Now));
    }

    private static BatteryDevice Keyboard(string id, BatteryLevel reading) =>
        new(id, "Keyboard", "Bluetooth LE", true, [new("Battery", reading)], Kind: DeviceKind.Keyboard);
}
