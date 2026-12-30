using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using BatteryMonitor.Core;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace BatteryMonitor.Windows;

/// <summary>Serialized by DeviceMonitor. Enumerate paired endpoints, never initiate pairing or query sleeping devices.</summary>
public sealed partial class BluetoothBatteryReader : IDisposable
{
    private const string Connected = "System.Devices.Aep.IsConnected";
    private const string Container = "System.Devices.Aep.ContainerId";
    private const string Category = "System.Devices.Aep.Category";
    private const string Appearance = "System.Devices.Aep.Bluetooth.Le.Appearance";
    private const string BatteryLife = "System.Devices.BatteryLife";
    private const string BluetoothLevel = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
    private const string HardwareIds = "System.Devices.HardwareIds";
    private static readonly string[] Properties = { Connected, Container, Category, Appearance, BatteryLife };
    private static readonly string Le = BluetoothLEDevice.GetDeviceSelectorFromPairingState(true);
    private static readonly string Classic = BluetoothDevice.GetDeviceSelectorFromPairingState(true);

    private readonly ConcurrentDictionary<string, BleBatterySession> _sessions = new();
    private readonly ConcurrentDictionary<string, BatteryLevel> _windows = new();
    private readonly CancellationTokenSource _stop = new();
    private bool _reading;

    public event Action? LevelChanged;

    public static DeviceWatcher Watch(Action changed)
    {
        var watcher = DeviceInformation.CreateWatcher($"({Le}) OR ({Classic})",
            new[] { Connected }, DeviceInformationKind.AssociationEndpoint);
        watcher.Added += (sender, _) =>
        {
            if (sender.Status == DeviceWatcherStatus.EnumerationCompleted)
                changed();
        };
        watcher.Removed += (_, _) => changed();
        watcher.Updated += (_, update) =>
        {
            if (update.Properties.ContainsKey(Connected))
                changed();
        };
        watcher.Start();
        return watcher;
    }

    public async Task<IReadOnlyList<BatteryDevice>> ReadAsync()
    {
        ObjectDisposedException.ThrowIf(_stop.IsCancellationRequested, this);
        _reading = true;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            var le = await DeviceInformation.FindAllAsync(Le, Properties).AsTask(timeout.Token);
            var classic = await DeviceInformation.FindAllAsync(Classic, Properties).AsTask(timeout.Token);
            var online = le.Concat(classic).Where(d => Property(d, Connected) is true).ToArray();
            var ids = online.Select(d => d.Id).ToHashSet();

            foreach (var id in _sessions.Keys.Where(id => !ids.Contains(id)).ToArray())
            {
                if (_sessions.TryRemove(id, out var session))
                    session.Dispose();
            }
            foreach (var id in _windows.Keys.Where(id => !ids.Contains(id)).ToArray())
                _windows.TryRemove(id, out _);

            // Run different devices concurrently so one unreachable peripheral cannot
            // consume a full timeout per device.
            var leIds = le.Select(d => d.Id).ToHashSet();
            var readings = await Task.WhenAll(online.Select(d => ReadDeviceAsync(d, leIds.Contains(d.Id))));
            return readings.OfType<BatteryDevice>().ToArray();
        }
        finally
        {
            _reading = false;
            if (_stop.IsCancellationRequested)
                CloseSessions();
        }
    }

    private async Task<BatteryDevice?> ReadDeviceAsync(DeviceInformation endpoint, bool isLe)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(6));
        Guid? container = Property(endpoint, Container) as Guid?;
        IReadOnlyList<DevicePart> parts = [];
        var checks = new List<SourceCheck>();
        if (isLe)
        {
            if (!_sessions.TryGetValue(endpoint.Id, out var session))
                _sessions[endpoint.Id] = session = new BleBatterySession(() => LevelChanged?.Invoke());
            try
            {
                parts = await session.ReadAsync(endpoint.Id, timeout.Token);
                checks.Add(new(BatterySource.BleBatteryService, session.Failure ??
                    DeviceDiagnostics.ResultOf(parts, DateTimeOffset.Now)));
            }
            catch (Exception ex) when (Unavailable(ex))
            {
                checks.Add(new(BatterySource.BleBatteryService, Failure(ex)));
                session.Dispose();
                _sessions.TryRemove(endpoint.Id, out _);
            }
        }

        var categories = Property(endpoint, Category) as string[] ?? [];
        ushort appearance = Property(endpoint, Appearance) as ushort? ?? 0;
        var kind = BluetoothBattery.Classify(categories, appearance, []);
        bool live = parts.Any(p => p.Level?.IsFresh(DateTimeOffset.Now) == true);
        if (!live || kind == DeviceKind.Unknown)
        {
            var nodes = await NodesAsync(container, _stop.Token);
            if (kind == DeviceKind.Unknown)
                kind = BluetoothBattery.Classify(categories, appearance,
                    nodes.SelectMany(d => Property(d, HardwareIds) as string[] ?? []));

            // Windows can retain an unchanged percentage long after disconnection.
            // Only a change observed during this connection establishes freshness.
            var windowsResult = CheckResult.NoReading;
            if (!live && WindowsPercent(endpoint, nodes) is int percent)
            {
                _windows.TryGetValue(endpoint.Id, out var previous);
                var now = DateTimeOffset.Now;
                if (BluetoothBattery.ObserveWindows(percent, previous, now) is { } observed)
                {
                    _windows[endpoint.Id] = observed;
                    windowsResult = observed.IsFresh(now) ? CheckResult.Observed : CheckResult.LastKnown;
                    if (parts.All(p => p.Level is null) || observed.IsFresh(now))
                        parts = new[] { new DevicePart("Battery", observed) };
                }
            }
            if (!live)
                checks.Add(new(BatterySource.WindowsProperties, windowsResult));
        }

        var connection = isLe ? "Bluetooth LE" : "Bluetooth";
        return new BatteryDevice(endpoint.Id, string.IsNullOrWhiteSpace(endpoint.Name) ? "Bluetooth device" : endpoint.Name,
            connection, true, parts, Kind: kind, ContainerId: container)
        {
            Diagnostics = new(isLe ? DeviceTransport.BluetoothLe : DeviceTransport.Bluetooth,
                checks.ToArray(), DiagnosticsOnly: parts.Count == 0)
        };
    }

    private static object? Property(DeviceInformation device, string name) =>
        device.Properties.TryGetValue(name, out var value) ? value : null;

    private static int? WindowsPercent(DeviceInformation endpoint, IReadOnlyList<DeviceInformation> nodes)
    {
        foreach (var item in nodes.Prepend(endpoint))
            foreach (var key in new[] { BatteryLife, BluetoothLevel })
                if (Property(item, key) is byte percent && percent <= 100)
                    return percent;
        return null;
    }

    private static async Task<IReadOnlyList<DeviceInformation>> NodesAsync(Guid? container, CancellationToken token)
    {
        if (container is not Guid id || id == Guid.Empty)
            return [];
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(2));
            return await DeviceInformation.FindAllAsync($"System.Devices.ContainerId:=\"{id:B}\"",
                new[] { BatteryLife, BluetoothLevel, HardwareIds }, DeviceInformationKind.Device).AsTask(timeout.Token);
        }
        catch (Exception ex) when (Unavailable(ex))
        {
            return [];
        }
    }

    internal static CheckResult Failure(Exception ex) => ex switch
    {
        OperationCanceledException => CheckResult.TimedOut,
        UnauthorizedAccessException => CheckResult.Denied,
        _ => CheckResult.Failed
    };

    internal static bool Unavailable(Exception ex) => ex is UnauthorizedAccessException or COMException
        or InvalidOperationException or IOException or ArgumentException or OperationCanceledException;

    public void Dispose()
    {
        if (_stop.IsCancellationRequested)
            return;
        _stop.Cancel();
        if (!_reading)
            CloseSessions();
    }

    private void CloseSessions()
    {
        foreach (var session in _sessions.Values)
            session.Dispose();
        _sessions.Clear();
        _stop.Dispose();
    }
}
