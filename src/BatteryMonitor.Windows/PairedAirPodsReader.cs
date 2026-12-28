using System.Globalization;
using System.Text.RegularExpressions;
using BatteryMonitor.Core;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace BatteryMonitor.Windows;

public static partial class PairedAirPodsReader
{
    private const string AddressProperty = "System.Devices.Aep.DeviceAddress";
    private const string ConnectedProperty = "System.Devices.Aep.IsConnected";
    private const string InstanceIdProperty = "System.Devices.DeviceInstanceId";
    private const string ContainerProperty = "System.Devices.Aep.ContainerId";

    /// <summary>Signal when the paired list or connection state changes, without polling the Bluetooth stack.</summary>
    public static DeviceWatcher Watch(Action changed)
    {
        var watcher = DeviceInformation.CreateWatcher(
            BluetoothDevice.GetDeviceSelectorFromPairingState(true), new[] { ConnectedProperty });
        watcher.Added += (sender, _) =>
        {
            if (sender.Status == DeviceWatcherStatus.EnumerationCompleted)
                changed();
        };
        watcher.Removed += (_, _) => changed();
        watcher.Updated += (_, update) =>
        {
            if (update.Properties.ContainsKey(ConnectedProperty))
                changed();
        };
        watcher.Start();
        return watcher;
    }

    /// <summary>Lists the supported AirPods paired with this computer.</summary>
    public static async Task<IReadOnlyList<PairedAirPods>> ReadAsync()
    {
        // Arrays, not collection expressions: the WinRT generator does not cover the list type the compiler makes for those.
        var paired = await DeviceInformation.FindAllAsync(
            BluetoothDevice.GetDeviceSelectorFromPairingState(true), new[] { AddressProperty, ConnectedProperty, ContainerProperty });
        var services = await DeviceInformation.FindAllAsync(
            $"{InstanceIdProperty}:~<\"BTHENUM\\{{\"", new[] { InstanceIdProperty }, DeviceInformationKind.Device);

        // The paired device has the user's name for it; only its service nodes carry the model ID.
        var modelIds = new Dictionary<string, ushort>(StringComparer.OrdinalIgnoreCase);
        foreach (var service in services)
        {
            if (service.Properties[InstanceIdProperty] is string id && AppleServiceId().Match(id) is { Success: true } match)
                modelIds[match.Groups["address"].Value] = ushort.Parse(match.Groups["model"].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }

        var result = new List<PairedAirPods>();
        foreach (var device in paired)
        {
            if (device.Properties[AddressProperty] is string address
                && modelIds.TryGetValue(address.Replace(":", ""), out var modelId)
                && AirPodsModels.IsSupported(modelId))
            {
                result.Add(new PairedAirPods(device.Name, modelId,
                    device.Properties.TryGetValue(ConnectedProperty, out var connected) && connected is true,
                    device.Properties.TryGetValue(ContainerProperty, out var id) ? id as Guid? : null));
            }
        }

        return result;
    }

    // BTHENUM\{service}_VID&0001004c_PID&200e\...&<address>_C00000000, where 0001 is the Bluetooth SIG and 004c is Apple.
    [GeneratedRegex(@"_VID&0001004C_PID&(?<model>[0-9A-F]{4})\\.*&(?<address>[0-9A-F]{12})_", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AppleServiceId();
}
