using BatteryMonitor.Core;

namespace BatteryMonitor.Core.Tests;

public class LowBatteryAlertsTests
{
    private readonly LowBatteryAlerts _alerts = new();

    private static BatteryLevel Level(int percent, bool charging = false) => new(percent, charging, DateTimeOffset.UnixEpoch);

    private string[] Update(BatteryLevel? left, BatteryLevel? right = null, BatteryLevel? @case = null, string name = "Mine") =>
        [.. _alerts.Update(new BatteryDevice(name, name, "Bluetooth", true,
            [new("Left", left), new("Right", right), new("Case", @case)])).Select(p => p.Label)];

    [Fact]
    public void Warns_once_when_a_level_becomes_low()
    {
        Assert.Empty(Update(Level(20)));
        Assert.Equal(["Left"], Update(Level(10)));
        Assert.Empty(Update(Level(10)));
        Assert.Empty(Update(Level(0)));
    }

    [Fact]
    public void Warns_when_the_first_known_level_is_already_low() => Assert.Equal(["Left"], Update(Level(10)));

    [Fact]
    public void Does_not_warn_while_charging() => Assert.Empty(Update(Level(10, charging: true)));

    [Fact]
    public void Warns_again_after_charging()
    {
        Update(Level(10));
        Assert.Empty(Update(Level(10, charging: true)));
        Assert.Equal(["Left"], Update(Level(10)));
    }

    [Fact]
    public void Does_not_warn_again_when_the_level_flickers_around_the_limit()
    {
        Update(Level(10));
        Assert.Empty(Update(Level(20)));
        Assert.Empty(Update(Level(10)));

        Assert.Empty(Update(Level(30)));
        Assert.Equal(["Left"], Update(Level(10)));
    }

    [Fact]
    public void Combines_parts_and_lists_all_low_ones_when_another_joins()
    {
        Assert.Equal(["Left", "Right"], Update(Level(10), Level(10), Level(50)));
        Assert.Equal(["Left", "Right", "Case"], Update(Level(10), Level(10), Level(10)));
    }

    [Fact]
    public void A_new_alert_does_not_include_missing_or_recovered_parts()
    {
        Update(Level(10), Level(10));
        Assert.Equal(["Case"], Update(null, Level(20), Level(10)));
    }

    [Fact]
    public void Tracks_devices_separately()
    {
        Assert.Equal(["Left"], Update(Level(10), name: "A"));
        Assert.Equal(["Left"], Update(Level(10), name: "B"));
    }

    [Fact]
    public void Ignores_unknown_levels() => Assert.Empty(Update(null));
}
