using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using BatteryMonitor.Core;
using BatteryMonitor.Windows;

namespace BatteryMonitor.App;

public partial class App : Application
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(5);

    // Everything below is used on the UI thread only.
    private readonly AirPodsTracker _tracker = new();
    private readonly LowBatteryAlerts _alerts = new();
    private readonly AirPodsAdvertisementSource _source = new();
    private readonly TrayIcon _tray = new();
    private MainWindow? _window;
    private int? _shownPercent;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _window = new MainWindow();

            var show = new NativeMenuItem("Show");
            show.Click += (_, _) => ShowWindow();
            var autostart = new NativeMenuItem("Start with Windows") { ToggleType = MenuItemToggleType.CheckBox };
            autostart.Click += async (_, _) =>
            {
                await Autostart.SetEnabledAsync(!await Autostart.IsEnabledAsync());
                autostart.IsChecked = await Autostart.IsEnabledAsync();
            };
            var exit = new NativeMenuItem("Exit");
            exit.Click += (_, _) => desktop.Shutdown();

            _tray.Icon = TrayIconRenderer.Render(null);
            _tray.Menu = [show, autostart, new NativeMenuItemSeparator(), exit];
            _tray.Clicked += (_, _) => ToggleWindow();
            TrayIcon.SetIcons(this, [_tray]);

            _source.Received += advertisement => Dispatcher.UIThread.Post(() =>
            {
                if (_tracker.Process(advertisement))
                {
                    WarnAboutLowBatteries();
                    Refresh();
                }
            });
            desktop.Exit += (_, _) =>
            {
                _source.Stop();
                _tray.Dispose();
            };

            // Also resumes listening after Bluetooth is turned back on, and grays out stale levels.
            DispatcherTimer.Run(() => { Refresh(); return true; }, RefreshInterval);
            Refresh();
            ReloadPaired();
            ShowAutostartState(autostart);

            ThreadPool.RegisterWaitForSingleObject(Program.ShowRequested, (_, _) => Dispatcher.UIThread.Post(ShowWindow), null, Timeout.Infinite, executeOnlyOnce: false);
            // The tray icon alone is easy to miss, so a start by the user also opens the window.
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
        Refresh();
        _window!.Show();
        _window.Activate();
        ReloadPaired();
    }

    private static async void ShowAutostartState(NativeMenuItem item) => item.IsChecked = await Autostart.IsEnabledAsync();

    private async void ReloadPaired()
    {
        _tracker.SetPaired(await PairedAirPodsReader.ReadAsync());
        Refresh();
    }

    private void WarnAboutLowBatteries()
    {
        var now = DateTimeOffset.Now;
        foreach (var device in _tracker.Devices)
        {
            var low = _alerts.Update(device);
            if (low.Count > 0)
                Notifications.Show($"{device.Name}: low battery", DeviceRow.Describe(low.Select(p => new BatteryPart(p.Label, p.Level, now))));
        }
    }

    private void Refresh()
    {
        bool isListening = _source.EnsureStarted();
        var now = DateTimeOffset.Now;
        var rows = _tracker.Devices.Select(device => new DeviceRow(device, now)).ToList();

        _window!.Update(rows, isListening);

        var lowest = _tracker.GetLowestPercent(now);
        if (lowest != _shownPercent)
        {
            _tray.Icon = TrayIconRenderer.Render(lowest);
            _shownPercent = lowest;
        }

        _tray.ToolTipText = rows.Count == 0 ? "BatteryMonitor" : string.Join(Environment.NewLine, rows.Select(r => r.Summary));
    }
}
