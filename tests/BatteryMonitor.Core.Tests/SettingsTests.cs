using BatteryMonitor.Core;

namespace BatteryMonitor.Core.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("BatteryMonitor-");

    public void Dispose() => _dir.Delete(recursive: true);

    [Fact]
    public void Custom_names_and_icons_are_local_to_one_identity_and_can_be_reset()
    {
        var device = new BatteryDevice("private-id", "Original name", "Bluetooth LE", true, [],
            Kind: DeviceKind.Keyboard);
        var store = new SettingsStore(_dir.FullName);
        var original = new AppSettings();
        var edited = original.WithStyle(device.Id, "  Desk  ", DeviceKind.Pen);
        Assert.True(store.TrySave(edited));
        var json = File.ReadAllText(Path.Combine(_dir.FullName, "settings.json"));
        Assert.DoesNotContain(device.Id, json);
        Assert.DoesNotContain(device.Name, json);
        var saved = store.Load(false);
        Assert.Equal(device with { Name = "Desk", Kind = DeviceKind.Pen }, saved.Customize(device));
        var other = device with { Id = "another" };
        Assert.Equal(other, saved.Customize(other));
        Assert.Equal(device, original.Customize(device));
        Assert.Equal(original, saved.WithStyle(device.Id, " ", DeviceKind.Unknown));
    }

    [Fact]
    public void Rc_defaults_apply_only_to_a_new_profile_and_network_checks_are_opt_in()
    {
        var store = new SettingsStore(_dir.FullName);
        var initial = store.Load(isRc: true);
        Assert.True(initial.IncludeRc);
        Assert.False(initial.AutomaticUpdates);
        Assert.False(store.Load(isRc: false).IncludeRc);
        var edited = initial with
        {
            Devices = DeviceFilter.Connected, Theme = AppTheme.Dark, IncludeRc = false,
            Threshold = 40, Alerts = false, ShowLastKnown = false, AutomaticUpdates = true,
            LastCheck = DateTimeOffset.UnixEpoch, SkippedVersion = "1.2.3", NotifiedVersion = "1.2.4"
        };
        Assert.True(store.TrySave(initial));
        Assert.True(store.TrySave(edited));
        Assert.Equal(edited, new SettingsStore(_dir.FullName).Load(isRc: true));
    }

    [Fact]
    public void Broken_json_and_invalid_choices_are_safe()
    {
        string path = Path.Combine(_dir.FullName, "settings.json");
        var store = new SettingsStore(_dir.FullName);
        File.WriteAllText(path, "{");
        Assert.Equal(new AppSettings(), store.Load(false));
        File.WriteAllText(path, """{"Threshold":-5,"Theme":-1,"Devices":7,"Alerts":false}""");
        Assert.Equal(new AppSettings { Alerts = false }, store.Load(false));
        File.WriteAllText(path, """{"Devices":"FutureOption"}""");
        Assert.Equal(new AppSettings(), store.Load(false));
    }

    [Fact]
    public void Save_failure_does_not_replace_the_existing_file()
    {
        var store = new SettingsStore(_dir.FullName);
        Assert.True(store.TrySave(new AppSettings()));
        Directory.CreateDirectory(Path.Combine(_dir.FullName, "settings.json.tmp"));
        Assert.False(store.TrySave(new AppSettings { Alerts = false }));
        Assert.True(store.Load(false).Alerts);
    }

    [Fact]
    public void Daily_check_respects_restart_clock_change_and_notification_choices()
    {
        var now = DateTimeOffset.UtcNow;
        Assert.False(new AppSettings().CheckDue(now));
        var value = new AppSettings { AutomaticUpdates = true, NotifiedVersion = "1.1.0", SkippedVersion = "1.2.0" };
        Assert.True(value.CheckDue(now));
        value = value with { LastCheck = now };
        Assert.False(value.CheckDue(now.AddHours(23)));
        Assert.True(value.CheckDue(now.AddHours(24)));
        Assert.True(value.CheckDue(now.AddDays(-1)));
        Assert.False(value.ShouldNotify("1.1.0"));
        Assert.False(value.ShouldNotify("1.2.0"));
        Assert.True(value.ShouldNotify("1.3.0"));
    }

    [Fact]
    public void Connected_and_recent_are_independent_and_filter_the_tray_minimum()
    {
        var now = DateTimeOffset.UnixEpoch;
        var tracker = new AirPodsTracker();
        tracker.SetPaired([new("A", 1, true), new("B", 2), new("C", 3)]);
        tracker.Process(new(1, -30, now, new(1, new(70, false), null, null)));
        tracker.Process(new(2, -35, now, new(2, null, null, new(10, false))));
        string[] Names(DeviceFilter filter, int minutes) =>
            [.. tracker.Devices.Where(d => d.IsVisible(filter, now.AddMinutes(minutes))).Select(d => d.Name)];
        int? Lowest(DateTimeOffset time, DeviceFilter filter) =>
            BatteryDevice.LowestPercent(tracker.Devices.Where(d => d.IsVisible(filter, time)), time);
        Assert.Equal(["A", "B", "C"], Names(DeviceFilter.All, 5));
        Assert.Equal(["A"], Names(DeviceFilter.Connected, 0));
        Assert.Equal(["A", "B"], Names(DeviceFilter.Active, 4));
        Assert.Equal(["A"], Names(DeviceFilter.Active, 5));
        Assert.Equal(70, Lowest(now, DeviceFilter.Connected));
        Assert.Equal(10, Lowest(now, DeviceFilter.Active));
        Assert.Null(Lowest(now.AddMinutes(5), DeviceFilter.Active));

        tracker.SetPaired([new("A", 1), new("B", 2, true)]);
        Assert.Equal(["B"], Names(DeviceFilter.Connected, 0));
        Assert.Equal(10, Lowest(now, DeviceFilter.Connected));
        Assert.Null(tracker.Devices.Last().FreshOnly(now.AddMinutes(5)).Parts.Single(p => p.Label == "Case").Level);
        Assert.NotNull(tracker.Devices.Last().Parts.Single(p => p.Label == "Case").Level);
    }

    [Fact]
    public void Same_model_remains_connected_if_either_pair_is_connected()
    {
        var tracker = new AirPodsTracker();
        tracker.SetPaired([new("A", 1), new("B", 1, true)]);
        Assert.True(Assert.Single(tracker.Devices).IsConnected);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(30)]
    [InlineData(50)]
    public void Changing_threshold_keeps_one_step_of_hysteresis(int threshold)
    {
        var alerts = new LowBatteryAlerts(threshold);
        IReadOnlyList<DevicePart> Read(int charge) =>
            alerts.Update(new("test", "Test", "Bluetooth", true, [new("Battery", new(charge, false, DateTimeOffset.UnixEpoch))]));
        Assert.Empty(Read(threshold));
        Assert.Single(Read(threshold - 10));
        Assert.Empty(Read(threshold));
        Assert.Empty(Read(threshold - 10));
        Assert.Empty(Read(threshold + 10));
        Assert.Single(Read(threshold - 10));
    }
}
