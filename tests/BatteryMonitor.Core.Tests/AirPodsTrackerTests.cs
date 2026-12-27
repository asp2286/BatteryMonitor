using BatteryMonitor.Core;

namespace BatteryMonitor.Core.Tests;

public class AirPodsTrackerTests
{
    private const ushort Pro = 0x200E;
    private const ushort Gen4 = 0x2019;
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly AirPodsTracker _tracker = new();

    private bool Send(int percent, ulong address = 1, int rssi = -50, double atSeconds = 0, ushort model = Pro, int? casePercent = null) =>
        _tracker.Process(new AirPodsAdvertisement(address, rssi, T0.AddSeconds(atSeconds), new AirPodsPacket(
            model, new(percent, false), new(percent, false), casePercent is { } c ? new BatteryReading(c, false) : null)));

    [Fact]
    public void Ignores_models_that_are_not_paired()
    {
        _tracker.SetPaired([new("Mine", Pro)]);

        Assert.False(Send(50, model: Gen4));
        Assert.Null(Assert.Single(_tracker.Devices).Parts.Single(p => p.Label == "Left").Level);
    }

    [Fact]
    public void Tracks_paired_models_separately()
    {
        _tracker.SetPaired([new("B", Pro), new("A", Gen4)]);

        Assert.True(Send(50));
        Assert.True(Send(70, address: 2, model: Gen4));

        Assert.Equal([("A", 70), ("B", 50)], _tracker.Devices.Select(d => (d.Name, d.Parts[0].Level!.Percent)));
    }

    [Fact]
    public void Ignores_a_second_source_of_the_same_model_unless_it_is_clearly_stronger()
    {
        _tracker.SetPaired([new("Mine", Pro)]);

        Assert.True(Send(50, address: 1, rssi: -60));
        Assert.False(Send(80, address: 2, rssi: -51, atSeconds: 1));
        Assert.True(Send(80, address: 2, rssi: -50, atSeconds: 1));
    }

    [Fact]
    public void Accepts_a_new_address_after_the_old_one_goes_silent()
    {
        _tracker.SetPaired([new("Mine", Pro)]);

        Assert.True(Send(50, address: 1, rssi: -50));
        Assert.False(Send(40, address: 2, rssi: -70, atSeconds: 10));
        Assert.True(Send(40, address: 2, rssi: -70, atSeconds: 11));
    }

    [Fact]
    public void Keeps_the_last_case_level_when_a_packet_omits_it()
    {
        _tracker.SetPaired([new("Mine", Pro)]);

        Send(50, casePercent: 20);
        Send(40, atSeconds: 60);

        var device = Assert.Single(_tracker.Devices);
        Assert.Equal(new BatteryLevel(20, false, T0, true), device.Parts.Single(p => p.Label == "Case").Level);
        Assert.Equal(new BatteryLevel(40, false, T0.AddSeconds(60), true), device.Parts.Single(p => p.Label == "Left").Level);
    }

    [Fact]
    public void Lowest_percent_skips_stale_levels()
    {
        _tracker.SetPaired([new("Mine", Pro)]);
        Assert.Null(BatteryDevice.LowestPercent(_tracker.Devices, T0));

        Send(50, casePercent: 20);
        Send(40, atSeconds: 60);

        Assert.Equal(20, BatteryDevice.LowestPercent(_tracker.Devices, T0.AddSeconds(299)));
        Assert.Equal(40, BatteryDevice.LowestPercent(_tracker.Devices, T0.AddSeconds(300)));
        Assert.Null(BatteryDevice.LowestPercent(_tracker.Devices, T0.AddSeconds(360)));
    }

    [Fact]
    public void Refreshing_paired_list_keeps_levels_and_drops_removed_devices()
    {
        _tracker.SetPaired([new("Old name", Pro), new("Other", Gen4)]);
        Send(50);

        _tracker.SetPaired([new("New name", Pro)]);

        var device = Assert.Single(_tracker.Devices);
        Assert.Equal("New name", device.Name);
        Assert.Equal(50, device.Parts[0].Level!.Percent);
    }

    [Fact]
    public void Paired_devices_of_one_model_share_an_entry()
    {
        _tracker.SetPaired([new("B", Pro), new("A", Pro)]);

        Assert.Equal("A / B", Assert.Single(_tracker.Devices).Name);
    }
}
