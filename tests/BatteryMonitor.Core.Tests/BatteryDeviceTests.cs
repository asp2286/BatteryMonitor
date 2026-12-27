using BatteryMonitor.Core;

namespace BatteryMonitor.Core.Tests;

public class BatteryDeviceTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;

    [Theory]
    [InlineData("900010", 16, false)]
    [InlineData("900320", 32, true)]
    [InlineData("90036400", 100, true)]
    [InlineData("900300", 0, true)]
    public void Mouse_snapshots_keep_exact_percent(string hex, int percent, bool charging)
    {
        var reading = MagicMouseBattery.ParseSnapshot(Convert.FromHexString(hex), Now);
        Assert.NotNull(reading);
        Assert.Equal(new BatteryLevel(percent, charging, Now), reading);
        Assert.Equal($"{percent}%", reading.DisplayText);
    }

    [Theory]
    [InlineData("")]
    [InlineData("90")]
    [InlineData("9000")]
    [InlineData("900000")]
    [InlineData("900065")]
    [InlineData("910010")]
    public void Ignores_unknown_or_invalid_mouse_reports(string hex) =>
        Assert.Null(MagicMouseBattery.ParseSnapshot(Convert.FromHexString(hex), Now));

    [Fact]
    public void Tray_combines_exact_and_rounded_levels_and_ignores_stale_parts()
    {
        var tracker = new AirPodsTracker();
        tracker.SetPaired([new("AirPods", 1)]);
        tracker.Process(new(1, -40, Now, new(1, new(80, false), null, new(10, false))));
        var airPods = Assert.Single(tracker.Devices);
        var mouse = new BatteryDevice("relay", "Magic Mouse", "HID-Relay", true,
            [new("Battery", new(16, false, Now.AddMinutes(1)))]);

        Assert.Equal("80%+", airPods.Parts[0].Level!.DisplayText);
        Assert.Equal(10, BatteryDevice.LowestPercent([airPods, mouse], Now.AddMinutes(1)));
        Assert.Equal(16, BatteryDevice.LowestPercent([airPods, mouse], Now.AddMinutes(5)));
        Assert.Null(BatteryDevice.LowestPercent([airPods, mouse], Now.AddMinutes(6)));
    }

    [Fact]
    public void Alerts_use_device_identity_even_for_identical_names()
    {
        var alerts = new LowBatteryAlerts();
        var mouse = new BatteryDevice("relay", "Magic Mouse", "HID-Relay", true, [new("Battery", new(16, false, Now))]);
        Assert.Single(alerts.Update(mouse));
        Assert.Single(alerts.Update(mouse with { Id = "direct", Connection = "Bluetooth" }));
        Assert.Empty(alerts.Update(mouse with { Name = "Renamed" }));
    }
}
