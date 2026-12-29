using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using BatteryMonitor.Core;
using Windows.Devices.Enumeration;
using Windows.Devices.HumanInterfaceDevice;
using Windows.Storage;

namespace BatteryMonitor.Windows;

/// <summary>Read the HRB collection and optional HRI feature reports. Its interface number can change after a KVM switch.</summary>
public sealed class RelayBatteryReader
{
    private static readonly string Selector = HidDevice.GetDeviceSelector(0xFF31, 0x0042, 0x2E8A, 0x000A);
    private readonly ConcurrentDictionary<string, RelaySession> _mounts = new(StringComparer.OrdinalIgnoreCase);

    public bool HasReceiver { get; private set; }

    public DeviceWatcher Watch(Action changed)
    {
        var watcher = DeviceInformation.CreateWatcher(Selector);
        watcher.Added += (sender, _) =>
        {
            if (sender.Status == DeviceWatcherStatus.EnumerationCompleted)
                changed();
        };
        watcher.Removed += (sender, item) =>
        {
            _mounts.TryRemove(item.Id, out _);
            changed();
        };
        watcher.Start();
        return watcher;
    }

    public async Task<IReadOnlyList<BatteryDevice>> ReadAsync()
    {
        var devices = new List<BatteryDevice>();
        try
        {
            var collections = await DeviceInformation.FindAllAsync(Selector);
            HasReceiver = collections.Count != 0;
            foreach (string key in _mounts.Keys)
                if (!collections.Any(c => key.Equals(c.Id, StringComparison.OrdinalIgnoreCase)))
                    _mounts.TryRemove(key, out _);

            foreach (var item in collections)
            {
                try
                {
                    // A reboot can reuse a token and the same USB path for a different peripheral.
                    var mount = _mounts.GetOrAdd(item.Id, _ => new RelaySession());
                    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                    using var hid = await HidDevice.FromIdAsync(item.Id, FileAccessMode.Read).AsTask(timeout.Token);
                    if (hid is null)
                        continue;

                    async Task<byte[]> ReadBattery() =>
                        (await hid.GetInputReportAsync(RelayBattery.ReportId).AsTask(timeout.Token)).Data.ToArray();

                    async Task<byte[]> ReadFeature(byte id)
                    {
                        try
                        {
                            return (await hid.GetFeatureReportAsync(id).AsTask(timeout.Token)).Data.ToArray();
                        }
                        catch (Exception ex) when (Unavailable(ex))
                        {
                            return []; // Battery-only receivers do not implement HRI.
                        }
                    }

                    var snapshot = await mount.ReadAsync(ReadBattery, ReadFeature);
                    if (_mounts.TryGetValue(item.Id, out var current) && current == mount)
                        devices.AddRange(snapshot);
                }
                catch (Exception ex) when (Unavailable(ex))
                {
                    // Drop the previous reading immediately, even if the collection still enumerates.
                }
            }
        }
        catch (Exception ex) when (Unavailable(ex))
        {
            _mounts.Clear();
            return [];
        }
        return devices;
    }

    private static bool Unavailable(Exception ex) => ex is IOException or UnauthorizedAccessException
        or COMException or InvalidOperationException or ArgumentException or OperationCanceledException;
}
