using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using BatteryMonitor.Core;
using BatteryMonitor.Windows;

namespace BatteryMonitor.App;

public partial class App : Application
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(5);

    // Everything below is used on the UI thread only.
    private readonly AirPodsTracker _airPods = new();
    private readonly BatteryCatalog _catalog = new();
    private readonly BluetoothBatteryReader _bluetooth = new();
    private readonly DeviceMonitor<PairedAirPods> _pairedMonitor;
    private readonly RelayBatteryReader _relay = new();
    private readonly DeviceMonitor<BatteryDevice> _relayMonitor;
    private readonly DeviceMonitor<BatteryDevice>[] _monitors;
    private readonly Preferences _preferences = new(new SettingsStore(PackageIdentity.SettingsDirectory), PackageIdentity.Exists);
    private AppSettings _applied = new();
    private SettingsWindow? _settings;
    private LowBatteryAlerts _alerts = new();
    private bool _exiting;
    private readonly AirPodsAdvertisementSource _source = new();
    private readonly TrayIcon _tray = new();
    private MainWindow? _window;
    private WelcomeWindow? _welcome;
    private bool _showWelcome = !WelcomeState.HasSeenGuide;
    private int? _shownPercent;

    public App()
    {
        _pairedMonitor = new(PairedAirPodsReader.Watch, PairedAirPodsReader.ReadAsync, devices =>
        {
            _airPods.SetPaired(devices);
            UpdateAirPods();
        });
        var bluetooth = new DeviceMonitor<BatteryDevice>(BluetoothBatteryReader.Watch, _bluetooth.ReadAsync,
            devices => UpdateSource("bluetooth", devices));
        _bluetooth.LevelChanged += () => Dispatcher.UIThread.Post(bluetooth.Reload);
        _relayMonitor = new(_relay.Watch, _relay.ReadAsync, devices => UpdateSource("relay", devices));
        _monitors =
        [
            bluetooth,
            _relayMonitor,
            new(MagicMouseReader.Watch, MagicMouseReader.ReadAsync, devices => UpdateSource("mouse", devices))
        ];
    }

    private void UpdateAirPods() => UpdateSource("airpods", _airPods.Devices.ToArray());

    private void UpdateSource(string name, IReadOnlyList<BatteryDevice> devices)
    {
        _catalog.Replace(name, devices);
        Refresh();
    }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _window = new MainWindow();
            _window.SettingsRequested += ShowSettings;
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
                if (!_exiting && _airPods.Process(advertisement))
                    UpdateAirPods();
            });
            desktop.Exit += (_, _) =>
            {
                _exiting = true;
                _preferences.Changed -= ApplyPreferences;
                _preferences.Dispose();
                _pairedMonitor.Dispose();
                foreach (var monitor in _monitors)
                    monitor.Dispose();
                _bluetooth.Dispose();
                _source.Stop();
                _tray.Dispose();
            };

            // Also resumes listening after Bluetooth is turned back on, and grays out stale levels.
            DispatcherTimer.Run(() =>
            {
                // HRB changes are available via GET_REPORT only. This reads the receiver's cache.
                if (_relay.HasReceiver)
                    _relayMonitor.Reload();
                Refresh();
                return !_exiting;
            }, RefreshInterval);
            ApplyPreferences();
            // Retry an aborted watcher after Bluetooth is enabled again.
            DispatcherTimer.Run(() =>
            {
                if (!_pairedMonitor.IsWatching)
                    _pairedMonitor.Reload();
                foreach (var monitor in _monitors)
                    monitor.Reload();
                return !_exiting;
            }, TimeSpan.FromMinutes(1));
            if (!_preferences.IsStore)
                DispatcherTimer.Run(() =>
                {
                    _ = _preferences.CheckAsync(manual: false);
                    return !_exiting;
                }, TimeSpan.FromMinutes(1));

            ThreadPool.RegisterWaitForSingleObject(Program.ShowRequested, (_, _) => Dispatcher.UIThread.Post(ShowWindow), null, Timeout.Infinite, executeOnlyOnce: false);
            if (desktop.Args?.Contains(Autostart.Argument) == true)
                ReloadDevices();
            else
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
        ReloadDevices();
        if (_showWelcome || _welcome is not null)
        {
            ShowGuide();
            return;
        }

        Refresh();
        _window!.Show();
        _window.Activate();
    }

    private void ReloadDevices()
    {
        _pairedMonitor.Reload();
        foreach (var monitor in _monitors)
            monitor.Reload();
    }

    private void ShowGuide()
    {
        if (_welcome is null)
        {
            _window!.Hide();
            _welcome = new WelcomeWindow(_preferences);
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
            _settings = new SettingsWindow(_preferences, () => _catalog.Snapshot(DateTimeOffset.Now),
                () => _catalog.Snapshot(DateTimeOffset.Now, forDiagnostics: true));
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
        Refresh();
    }

    private void WarnAboutLowBatteries(IEnumerable<BatteryDevice> devices, DateTimeOffset now)
    {
        if (!_applied.Alerts)
            return;
        foreach (var device in devices)
        {
            var low = _alerts.Update(device.FreshOnly(now));
            if (low.Count > 0)
                Notifications.Show($"{device.Name}: low battery", DeviceRow.Describe(low.Select(p => new BatteryPart(p.Label, p.Level, now, _applied.Threshold))));
        }
    }

    private void Refresh()
    {
        if (_exiting)
            return;
        bool isListening = _source.EnsureStarted();
        var now = DateTimeOffset.Now;
        var devices = _catalog.Snapshot(now)
            .Where(d => d.IsVisible(_applied.Devices, now))
            .Select(_applied.Customize)
            .OrderBy(d => d.Name, StringComparer.CurrentCulture)
            .ToList();
        var rows = devices
            .Select(d => new DeviceRow(_applied.ShowLastKnown ? d : d.FreshOnly(now), now, _applied.Threshold, isListening))
            .ToList();

        _window!.Update(rows, isListening, _applied.Devices);
        WarnAboutLowBatteries(devices, now);

        var lowest = BatteryDevice.LowestPercent(devices, now);
        if (lowest != _shownPercent)
        {
            _tray.Icon = TrayIconRenderer.Render(lowest, _applied.Threshold);
            _shownPercent = lowest;
        }

        _tray.ToolTipText = rows.Count == 0 ? "BatteryMonitor" : string.Join(Environment.NewLine, rows.Select(r => r.Summary));
    }
}
