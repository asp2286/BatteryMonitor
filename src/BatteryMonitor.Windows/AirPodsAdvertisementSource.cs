using System.Runtime.InteropServices.WindowsRuntime;
using BatteryMonitor.Core;
using Windows.Devices.Bluetooth.Advertisement;

namespace BatteryMonitor.Windows;

/// <summary>Listens for AirPods battery packets. Needs neither a connection nor a driver.</summary>
public sealed class AirPodsAdvertisementSource
{
    private const ushort AppleCompanyId = 0x004C;
    private const byte ManufacturerDataSection = 0xFF;
    private const int ErrorNotReady = unchecked((int)0x800710DF);
    private const int ErrorNotConnected = unchecked((int)0x8007048F);

    private readonly BluetoothLEAdvertisementWatcher _watcher = new() { ScanningMode = BluetoothLEScanningMode.Passive };

    public AirPodsAdvertisementSource()
    {
        // Company ID (little-endian), then message type 07 and length 19.
        byte[] prefix = [0x4C, 0x00, 0x07, 0x19];
        _watcher.AdvertisementFilter.BytePatterns.Add(
            new BluetoothLEAdvertisementBytePattern(ManufacturerDataSection, 0, prefix.AsBuffer()));
        _watcher.Received += OnReceived;
    }

    /// <summary>Raised on a thread-pool thread.</summary>
    public event Action<AirPodsAdvertisement>? Received;

    /// <summary>
    /// Returns true if the watcher is running; otherwise tries to start it and returns false.
    /// Windows stops the watcher when Bluetooth is off, and can do so shortly after a start that looked
    /// successful. So a start counts only once a later call finds the watcher still running.
    /// </summary>
    public bool EnsureStarted()
    {
        if (_watcher.Status == BluetoothLEAdvertisementWatcherStatus.Started)
            return true;

        try
        {
            _watcher.Start();
        }
        catch (Exception e) when (e.HResult is ErrorNotReady or ErrorNotConnected || e is UnauthorizedAccessException)
        {
            // Bluetooth can be off or blocked while USB receivers still work.
        }

        return false;
    }

    public void Stop() => _watcher.Stop();

    private void OnReceived(BluetoothLEAdvertisementWatcher sender, BluetoothLEAdvertisementReceivedEventArgs args)
    {
        foreach (var section in args.Advertisement.GetManufacturerDataByCompanyId(AppleCompanyId))
        {
            if (AirPodsPacket.TryParse(section.Data.ToArray()) is { } packet)
                Received?.Invoke(new AirPodsAdvertisement(args.BluetoothAddress, args.RawSignalStrengthInDBm, args.Timestamp, packet));
        }
    }
}
