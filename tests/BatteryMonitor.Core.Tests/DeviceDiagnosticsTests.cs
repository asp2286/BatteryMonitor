using BatteryMonitor.Core;

namespace BatteryMonitor.Core.Tests;

public class DeviceDiagnosticsTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch.AddDays(10);
    private static string Preview(BatteryDevice device, bool ids = false) =>
        DiagnosticReport.Create(device, ReleaseVersion.Parse("0.4.0-rc.2"), new Version(10, 0, 26100), Now, ids);

    private static BatteryDevice Keyboard() => new(
        @"HID\VID_3434&PID_0711\SN-PRIVATE-1234", "Alice’s keyboard", "AA:BB:CC:DD:EE:FF", true,
        [new(@"C:\Users\private_user\file", new(53, false, Now.AddSeconds(-12)))],
        "raw=01485242 pressed keys", DeviceKind.Keyboard, Guid.Parse("12345678-1234-5678-1234-567812345678"))
    {
        Diagnostics = new(DeviceTransport.BleRelay, [
            new(BatterySource.RelayBattery, CheckResult.Observed),
            new(BatterySource.RelayIdentity, CheckResult.Observed)
        ], new(1, 0x3434, 0x0711))
    };

    [Fact]
    public void Only_typed_fields_reach_the_preview_even_when_product_ids_are_enabled()
    {
        var device = Keyboard();
        var report = Preview(device);
        Assert.DoesNotContain("3434", report);
        Assert.DoesNotContain("0711", report);
        Assert.Contains("BatteryMonitor 0.4.0-rc.2", report);
        Assert.Contains("26100", report);
        Assert.Contains("Type: Keyboard", report);
        Assert.Contains("BLE via HID-Relay", report);
        Assert.Contains("HID-Relay battery (HRB): data received", report);
        Assert.Contains("53%, 1% steps, current, observation age 12s", report);
        var optedIn = Preview(device, true);
        Assert.Contains("SIG:3434:0711", optedIn);
        var substitutions = device with
        {
            Name = "Another user", Id = "another-session", Connection = "Other personal name",
            ContainerId = Guid.NewGuid(), WaitingHint = "private error",
            Parts = [device.Parts[0] with { Label = "private label" }]
        };
        Assert.Equal(report, Preview(substitutions));
        Assert.Equal(optedIn, Preview(substitutions, true));
        foreach (var secret in new[] { "Alice", "PRIVATE", "AA:BB", "private_user", @"HID\", "pressed",
                     "01485242", "12345678", "Keychron", "SN-" })
            Assert.DoesNotContain(secret, optedIn);
    }

    [Fact]
    public void Cached_and_rounded_readings_keep_their_actual_precision_and_age()
    {
        var device = Keyboard() with
        {
            Parts = [new("A", new(0, false, Now, RoundedToTens: true)),
                new("B", new(100, false, Now, LastKnownOnly: true)), new("C", null)]
        };
        var report = Preview(device);
        Assert.Contains("<10%, 10% bands", report);
        Assert.Contains("100%, 1% steps, last known, observation age unknown", report);
        Assert.Contains("Part 3: unknown", report);
        Assert.DoesNotContain("charged", report);
    }

    [Fact]
    public void Missing_devices_are_diagnostic_only_and_an_unrelated_device_is_excluded()
    {
        var catalog = new BatteryCatalog();
        var missing = Keyboard() with
        {
            Parts = [], Diagnostics = new(DeviceTransport.BluetoothLe, [
                new(BatterySource.BleBatteryService, CheckResult.Denied),
                new(BatterySource.WindowsProperties, CheckResult.NoReading)
            ], DiagnosticsOnly: true)
        };
        var unrelated = Keyboard() with { Id = "second", ContainerId = Guid.NewGuid() };
        catalog.Replace("bt", [missing, unrelated]);
        Assert.Single(catalog.Snapshot(Now));
        var report = Preview(Assert.Single(catalog.Snapshot(Now, true), d => d.Parts.Count == 0), true);
        Assert.Contains("BLE Battery Service: access denied", report);
        Assert.Contains("Windows battery properties: no data", report);
        Assert.Contains("No reading available", report);
        Assert.DoesNotContain("HID-Relay", report);
        Assert.DoesNotContain("53%", report);
        Assert.DoesNotContain("3434", report);
        catalog.Replace("bt", []);
        Assert.Empty(catalog.Snapshot(Now, true));
    }

    [Fact]
    public void Diagnostics_combine_attempts_for_the_same_container_without_changing_the_tray()
    {
        var a = Keyboard() with { Diagnostics = new(DeviceTransport.BluetoothLe,
            [new(BatterySource.BleBatteryService, CheckResult.Observed)]) };
        var b = a with { Id = "other-endpoint", Parts = [], Diagnostics = new(DeviceTransport.Bluetooth,
            [new(BatterySource.WindowsProperties, CheckResult.NoReading)], DiagnosticsOnly: true) };
        var catalog = new BatteryCatalog();
        catalog.Replace("bt", [a, b]);
        Assert.Single(Assert.Single(catalog.Snapshot(Now)).Diagnostics!.Checks);
        var selected = Assert.Single(catalog.Snapshot(Now, true));
        Assert.Equal(2, selected.Diagnostics!.Checks.Length);
        Assert.Equal(53, selected.Parts[0].Level?.Percent);
    }

    [Fact]
    public async Task Relay_without_a_service_is_diagnosable_but_does_not_show_zero()
    {
        var session = new RelaySession();
        var data = new byte[40];
        Convert.FromHexString("01485242010008000100000001020000").CopyTo(data, 0);
        var devices = await session.ReadAsync(() => Task.FromResult(data), _ => Task.FromResult(Array.Empty<byte>()));
        var catalog = new BatteryCatalog();
        catalog.Replace("relay", devices);
        Assert.Empty(catalog.Snapshot(Now));
        var report = Preview(Assert.Single(catalog.Snapshot(Now, true)));
        Assert.Contains("service absent", report);
        Assert.DoesNotContain("0%", report);
    }

    [Fact]
    public void Product_lookup_requires_source_vendor_and_product()
    {
        Assert.Equal("Keychron B1 Pro", DeviceCatalog.Lookup(new(1, 0x3434, 0x0711)));
        Assert.Null(DeviceCatalog.Lookup(new(2, 0x3434, 0x0711)));
        Assert.Null(DeviceCatalog.Lookup(new(1, 0x3434, 0xD027)));
        Assert.Null(DeviceCatalog.Lookup(new(0, 0x3434, 0x0711)));
        Assert.Equal("Apple Magic Mouse 2", DeviceCatalog.Lookup(new(2, 0x05AC, 0x0269)));
    }
}
