using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using BatteryMonitor.Core;
using BatteryMonitor.Windows;
using Windows.Devices.Enumeration;

namespace BatteryMonitor.App;

public partial class App : Application
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(5);

    // Everything below is used on the UI thread only.
    private readonly AirPodsTracker _tracker = new();
    private readonly Preferences _preferences = new(new SettingsStore(PackageIdentity.SettingsDirectory), PackageIdentity.Exists);
    private AppSettings _applied = new();
    private SettingsWindow? _settings;
    private LowBatteryAlerts _alerts = new();
    private DeviceWatcher? _watcher;
    private bool _readingPaired;
    private bool _reloadPending;
    private bool _exiting;
    private readonly AirPodsAdvertisementSource _source = new();
    private readonly TrayIcon _tray = new();
    private MainWindow? _window;
    private WelcomeWindow? _welcome;
    private bool _showWelcome = !WelcomeState.HasSeenGuide;
    private int? _shownPercent;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _window = new MainWindow();
            _preferences.Changed += ApplyPreferences;

            var show = new NativeMenuItem("Show");
            show.Click += (_, _) => ShowWindow();
            var guide = new NativeMenuItem("Getting started");
            guide.Click += (_, _) => ShowGuide();
            var settings = new NativeMenuItem("Settings…");
            settings.Click += (_, _) => ShowSettings();
            var updates = new NativeMenuItem("Check for updates…");
            updates.Click += async (_, _) =>
            {
                ShowSettings();
                await _preferences.CheckAsync(manual: true);
            };
            var exit = new NativeMenuItem("Exit");
            exit.Click += (_, _) => desktop.Shutdown();

            _tray.Icon = TrayIconRenderer.Render(null, _preferences.Value.Threshold);
            _tray.Menu = _preferences.IsStore
                ? [show, settings, guide, new NativeMenuItemSeparator(), exit]
                : [show, settings, updates, guide, new NativeMenuItemSeparator(), exit];
            _tray.Clicked += (_, _) => ToggleWindow();
            TrayIcon.SetIcons(this, [_tray]);

            _source.Received += advertisement => Dispatcher.UIThread.Post(() =>
            {
                if (!_exiting && _tracker.Process(advertisement))
                {
                    WarnAboutLowBatteries();
                    Refresh();
                }
            });
            desktop.Exit += (_, _) =>
            {
                _exiting = true;
                _preferences.Changed -= ApplyPreferences;
                _preferences.Dispose();
                if (_watcher?.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted)
                    _watcher.Stop();
                _source.Stop();
                _tray.Dispose();
            };

            // Also resumes listening after Bluetooth is turned back on, and grays out stale levels.
            DispatcherTimer.Run(() => { Refresh(); return true; }, RefreshInterval);
            ApplyPreferences();
            ReloadPaired();
            // Retry an aborted watcher after Bluetooth is enabled again.
            DispatcherTimer.Run(() =>
            {
                if (_watcher?.Status is not (DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted))
                    ReloadPaired();
                return !_exiting;
            }, TimeSpan.FromMinutes(1));
            if (!_preferences.IsStore)
                DispatcherTimer.Run(() =>
                {
                    _ = _preferences.CheckAsync(manual: false);
                    return !_exiting;
                }, TimeSpan.FromMinutes(1));

            ThreadPool.RegisterWaitForSingleObject(Program.ShowRequested, (_, _) => Dispatcher.UIThread.Post(ShowWindow), null, Timeout.Infinite, executeOnlyOnce: false);
            if (desktop.Args?.Contains(Autostart.Argument) != true)
                ShowWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void ToggleWindow()
    {
        // Clicking the tray icon takes focus from an open window, which hides it before the click arrives.
        if (_window!.IsVisible || _window.WasJustHidden)
            _window.Hide();
        else
            ShowWindow();
    }

    private void ShowWindow()
    {
        if (_showWelcome || _welcome is not null)
        {
            ShowGuide();
            return;
        }

        Refresh();
        _window!.Show();
        _window.Activate();
        ReloadPaired();
    }

    private void ShowGuide()
    {
        if (_welcome is null)
        {
            _window!.Hide();
            _welcome = new WelcomeWindow();
            _welcome.Closing += OnGuideClosing;
            _welcome.Show();
        }

        if (_welcome.WindowState == WindowState.Minimized)
            _welcome.WindowState = WindowState.Normal;
        _welcome.Activate();
    }

    private void OnGuideClosing(object? sender, WindowClosingEventArgs e)
    {
        if (e.CloseReason is WindowCloseReason.ApplicationShutdown or WindowCloseReason.OSShutdown)
            return;

        _welcome = null;
        if (_showWelcome)
        {
            _showWelcome = false;
            WelcomeState.MarkGuideSeen();
        }
        // Wait until focus has left the guide before opening the auto-hiding popup.
        Dispatcher.UIThread.Post(ShowWindow);
    }

    private void ShowSettings()
    {
        _window!.Hide();
        if (_settings == null)
        {
            _settings = new SettingsWindow(_preferences);
            _settings.Closed += (_, _) => _settings = null;
            _settings.Show();
        }
        if (_settings.WindowState == WindowState.Minimized)
            _settings.WindowState = WindowState.Normal;
        _settings.Activate();
    }

    private void ApplyPreferences()
    {
        var previous = _applied;
        _applied = _preferences.Value;
        RequestedThemeVariant = _applied.Theme switch
        {
            AppTheme.Dark => ThemeVariant.Dark,
            AppTheme.Light => ThemeVariant.Light,
            _ => ThemeVariant.Default
        };
        if (_applied.Threshold != previous.Threshold || _applied.Alerts != previous.Alerts)
        {
            _alerts = new LowBatteryAlerts(_applied.Threshold);
            _shownPercent = null;
        }
        if (_applied.Devices != previous.Devices)
            ReloadPaired();
        Refresh();
    }

    private async void ReloadPaired()
    {
        if (_exiting)
            return;
        if (_readingPaired)
        {
            _reloadPending = true;
            return;
        }

        _readingPaired = true;
        try
        {
            var devices = await PairedAirPodsReader.ReadAsync();
            if (!_exiting)
            {
                _tracker.SetPaired(devices);
                Refresh();
                if (_watcher?.Status is not (DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted))
                    _watcher = PairedAirPodsReader.Watch(() => Dispatcher.UIThread.Post(ReloadPaired));
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Runtime.InteropServices.COMException or InvalidOperationException)
        {
            // Bluetooth may become unavailable during enumeration. Keep the last known devices.
        }
        finally
        {
            _readingPaired = false;
            if (_reloadPending)
            {
                _reloadPending = false;
                Dispatcher.UIThread.Post(ReloadPaired);
            }
        }
    }

    private void WarnAboutLowBatteries()
    {
        if (!_applied.Alerts)
            return;
        var now = DateTimeOffset.Now;
        foreach (var device in _tracker.Devices.Where(d => d.IsVisible(_applied.Devices, now)))
        {
            var low = _alerts.Update(device.FreshOnly(now));
            if (low.Count > 0)
                Notifications.Show($"{device.Name}: low battery", DeviceRow.Describe(low.Select(p => new BatteryPart(p.Label, p.Level, now, _applied.Threshold))));
        }
    }

    private void Refresh()
    {
        bool isListening = _source.EnsureStarted();
        var now = DateTimeOffset.Now;
        var rows = _tracker.Devices
            .Where(d => d.IsVisible(_applied.Devices, now))
            .Select(d => new DeviceRow(_applied.ShowLastKnown ? d : d.FreshOnly(now), now, _applied.Threshold))
            .ToList();

        string? message = null;
        if (rows.Count == 0)
            message = !_tracker.Devices.Any() ? "No paired AirPods found. Pair them in Windows Bluetooth settings."
                : _applied.Devices == DeviceFilter.Connected ? "No AirPods connected to this PC."
                : "No active AirPods. Open the case near this computer.";
        _window!.Update(rows, isListening, message);

        var lowest = _tracker.GetLowestPercent(now, _applied.Devices);
        if (lowest != _shownPercent)
        {
            _tray.Icon = TrayIconRenderer.Render(lowest, _applied.Threshold);
            _shownPercent = lowest;
        }

        _tray.ToolTipText = rows.Count == 0 ? "BatteryMonitor" : string.Join(Environment.NewLine, rows.Select(r => r.Summary));
    }
}
