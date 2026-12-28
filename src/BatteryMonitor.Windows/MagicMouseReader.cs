using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using BatteryMonitor.Core;
using Windows.Devices.Enumeration;
using Windows.Devices.HumanInterfaceDevice;
using Windows.Storage;

namespace BatteryMonitor.Windows;

/// <summary>Reads the vendor battery collection independently of the PC's Bluetooth radio.</summary>
public static class MagicMouseReader
{
    private const ushort RelayVendor = 0x2E8A;
    private const ushort RelayProduct = 0x000A;

    // Limit access to the vendor collection, never the standard mouse or keyboard interface.
    private static string BatteryCollection(ushort vendor, ushort product) =>
        $"({HidDevice.GetDeviceSelector(0xFF00, 0x0014, vendor, product)})";

    // The Bluetooth HID service can identify Apple by its USB vendor ID or Bluetooth company ID.
    private static readonly string Selector = string.Join(" OR ",
        BatteryCollection(RelayVendor, RelayProduct),
        BatteryCollection(0x05AC, 0x0269), BatteryCollection(0x05AC, 0x0323),
        BatteryCollection(0x004C, 0x0269), BatteryCollection(0x004C, 0x0323));

    public static DeviceWatcher Watch(Action changed)
    {
        var watcher = DeviceInformation.CreateWatcher(Selector);
        watcher.Added += (sender, _) =>
        {
            if (sender.Status == DeviceWatcherStatus.EnumerationCompleted)
                changed();
        };
        watcher.Removed += (_, _) => changed();
        watcher.Start();
        return watcher;
    }

    public static async Task<IReadOnlyList<BatteryDevice>> ReadAsync()
    {
        var devices = new List<BatteryDevice>();
        const string container = "System.Devices.ContainerId";
        var collections = await DeviceInformation.FindAllAsync(Selector, new[] { container });
        foreach (var item in collections)
        {
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                using var hid = await HidDevice.FromIdAsync(item.Id, FileAccessMode.Read).AsTask(timeout.Token);
                if (hid is null)
                    continue;

                string connection = hid.VendorId == RelayVendor ? "HID-Relay" : "Bluetooth";
                var report = await hid.GetInputReportAsync(MagicMouseBattery.ReportId).AsTask(timeout.Token);
                var level = MagicMouseBattery.ParseSnapshot(report.Data.ToArray(), DateTimeOffset.Now);
                if (level is not null)
                    devices.Add(new BatteryDevice(item.Id, "Magic Mouse", connection, true,
                        new[] { new DevicePart("Battery", level) }, Kind: DeviceKind.Mouse,
                        ContainerId: hid.VendorId != RelayVendor && item.Properties.TryGetValue(container, out var id)
                            ? id as Guid? : null));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or COMException
                                       or InvalidOperationException or ArgumentException or OperationCanceledException)
            {
                // A mouse can disconnect between enumeration and reading, or lack GET_REPORT support.
            }
        }
        return devices;
    }
}
