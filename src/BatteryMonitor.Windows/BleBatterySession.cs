using System.Runtime.InteropServices.WindowsRuntime;
using BatteryMonitor.Core;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;

namespace BatteryMonitor.Windows;

/// <summary>One paired endpoint. Keep handles only while the device is connected and has a battery service.</summary>
internal sealed partial class BleBatterySession(Action changed) : IDisposable
{
    private readonly List<GattDeviceService> _services = [];
    private readonly List<Cell> _cells = [];
    private BluetoothLEDevice? _device;
    private DateTimeOffset _nextRead;
    public CheckResult? Failure { get; private set; }

    public async Task<IReadOnlyList<DevicePart>> ReadAsync(string endpoint, CancellationToken token)
    {
        if (_device?.ConnectionStatus == BluetoothConnectionStatus.Disconnected)
            Dispose();

        if (DateTimeOffset.UtcNow >= _nextRead)
        {
            // Notifications update immediately. Periodic reads also keep an unchanged
            // level fresh, without polling every time the popup opens.
            Failure = null;
            _nextRead = DateTimeOffset.UtcNow.AddMinutes(1);
            try
            {
                if (_device is null)
                    await DiscoverAsync(endpoint, token);
                if (_cells.Count == 0)
                {
                    CloseHandles();
                    _nextRead = DateTimeOffset.UtcNow.AddMinutes(5);
                    return [];
                }

                foreach (var cell in _cells)
                {
                    var status = await cell.RefreshAsync(token);
                    if (status != GattCommunicationStatus.Success)
                        Failure = ReadError(status);
                }
                _nextRead = DateTimeOffset.UtcNow.AddMinutes(2);
            }
            catch (Exception ex) when (BluetoothBatteryReader.Unavailable(ex))
            {
                Failure = BluetoothBatteryReader.Failure(ex);
                CloseHandles();
            }
        }

        return _cells.Select((cell, i) =>
            new DevicePart(_cells.Count == 1 ? "Battery" : $"Battery {i + 1}", cell.Level)).ToArray();
    }

    private static CheckResult ReadError(GattCommunicationStatus status) =>
        status == GattCommunicationStatus.AccessDenied ? CheckResult.Denied : CheckResult.Failed;

    private async Task DiscoverAsync(string endpoint, CancellationToken token)
    {
        _device = await BluetoothLEDevice.FromIdAsync(endpoint).AsTask(token);
        if (_device?.ConnectionStatus != BluetoothConnectionStatus.Connected)
            return;

        var services = await _device.GetGattServicesForUuidAsync(GattServiceUuids.Battery).AsTask(token);
        if (services.Status != GattCommunicationStatus.Success)
        {
            Failure = ReadError(services.Status);
            return;
        }
        if (services.Services.Count == 0)
            Failure = CheckResult.NoService;
        _services.AddRange(services.Services);
        foreach (var service in _services)
        {
            var result = await service.GetCharacteristicsForUuidAsync(GattCharacteristicUuids.BatteryLevel).AsTask(token);
            if (result.Status != GattCommunicationStatus.Success)
            {
                Failure = ReadError(result.Status);
                continue;
            }
            foreach (var characteristic in result.Characteristics)
            {
                if (!characteristic.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Read))
                    continue;
                var cell = new Cell(characteristic, changed);
                _cells.Add(cell);
                await cell.SubscribeAsync(token);
            }
        }
        // Stable ordering for multiple BAS instances, without guessing left/right.
        _cells.Sort((a, b) => a.Handle.CompareTo(b.Handle));
    }

    private void CloseHandles()
    {
        foreach (var cell in _cells)
            cell.Dispose();
        _cells.Clear();
        foreach (var service in _services)
            service.Dispose();
        _services.Clear();
        _device?.Dispose();
        _device = null;
    }

    public void Dispose()
    {
        CloseHandles();
        _nextRead = default;
    }

    private sealed partial class Cell(GattCharacteristic characteristic, Action changed) : IDisposable
    {
        private volatile BatteryLevel? _level;
        private bool _subscribed;
        public BatteryLevel? Level => _level;
        public ushort Handle => characteristic.AttributeHandle;

        public async Task SubscribeAsync(CancellationToken token)
        {
            if (!characteristic.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Notify))
                return;
            try
            {
                characteristic.ValueChanged += OnChanged;
                _subscribed = true;
                var result = await characteristic.WriteClientCharacteristicConfigurationDescriptorAsync(
                    GattClientCharacteristicConfigurationDescriptorValue.Notify).AsTask(token);
                if (result != GattCommunicationStatus.Success)
                    Dispose();
            }
            catch (Exception ex) when (BluetoothBatteryReader.Unavailable(ex))
            {
                // A read may still work when Windows denies notifications.
                Dispose();
            }
        }

        private static BatteryLevel? Parse(IBuffer? buffer) =>
            buffer?.Length == 1 ? BluetoothBattery.Parse(buffer.ToArray(), DateTimeOffset.Now) : null;

        private void OnChanged(GattCharacteristic sender, GattValueChangedEventArgs args)
        {
            if (Parse(args.CharacteristicValue) is { } value)
            {
                _level = value;
                changed();
            }
        }

        public async Task<GattCommunicationStatus> RefreshAsync(CancellationToken token)
        {
            var before = _level;
            var result = await characteristic.ReadValueAsync(BluetoothCacheMode.Uncached).AsTask(token);
            if (result.Status == GattCommunicationStatus.Success && Parse(result.Value) is { } value)
                Interlocked.CompareExchange(ref _level, value, before);
            return result.Status;
        }

        public void Dispose()
        {
            if (_subscribed)
            {
                characteristic.ValueChanged -= OnChanged;
                _subscribed = false;
            }
        }
    }
}
