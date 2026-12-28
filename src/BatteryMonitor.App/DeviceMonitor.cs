using System.Runtime.InteropServices;
using Avalonia.Threading;
using Windows.Devices.Enumeration;

namespace BatteryMonitor.App;

/// <summary>Serializes reads for one source. Device changes during a read trigger one more pass.</summary>
internal sealed class DeviceMonitor<T>(
    Func<Action, DeviceWatcher> watch,
    Func<Task<IReadOnlyList<T>>> read,
    Action<IReadOnlyList<T>> apply) : IDisposable
{
    private DeviceWatcher? _watcher;
    private bool _reading;
    private bool _pending;
    private bool _disposed;

    public bool IsWatching => _watcher?.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted;

    public async void Reload()
    {
        if (_disposed)
            return;
        if (_reading)
        {
            _pending = true;
            return;
        }

        if (!IsWatching)
        {
            try
            {
                _watcher = watch(() => Dispatcher.UIThread.Post(Reload));
            }
            catch (Exception ex) when (IsUnavailable(ex))
            {
                // Try a one-shot read even if Windows cannot send connection events.
            }
        }

        _reading = true;
        IReadOnlyList<T> devices;
        try
        {
            devices = await read();
        }
        catch (Exception ex) when (IsUnavailable(ex))
        {
            // One source can be unavailable while other devices continue reporting.
            return;
        }
        finally
        {
            _reading = false;
            if (_pending && !_disposed)
            {
                _pending = false;
                Dispatcher.UIThread.Post(Reload);
            }
        }

        if (!_disposed)
            apply(devices);
    }

    private static bool IsUnavailable(Exception ex) =>
        ex is UnauthorizedAccessException or COMException or InvalidOperationException or IOException
            or OperationCanceledException or ArgumentException;

    public void Dispose()
    {
        _disposed = true;
        if (IsWatching)
            _watcher!.Stop();
    }
}
