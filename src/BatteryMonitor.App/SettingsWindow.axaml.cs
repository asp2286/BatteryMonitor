using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using BatteryMonitor.Core;
using BatteryMonitor.Windows;

namespace BatteryMonitor.App;

public partial class SettingsWindow : Window
{
    private bool _changingStart;
    private static readonly Geometry InfoIcon = Geometry.Parse("M11,2 A9,9 0 1 1 10.99,2 Z M11,10 V15 M11,7 V7.25");
    private static readonly Geometry OkIcon = Geometry.Parse("M11,2 A9,9 0 1 1 10.99,2 Z M7,11 L10,14 L15,8");

    public SettingsWindow() => InitializeComponent();

    public SettingsWindow(Preferences preferences, Func<IReadOnlyList<BatteryDevice>>? devices = null,
        Func<IReadOnlyList<BatteryDevice>>? diagnostics = null) : this()
    {
        if (devices is not null)
        {
            CustomizeRow.IsVisible = true;
            Customize.Click += async (_, _) => await new DeviceStyleWindow(preferences, devices()).ShowDialog(this);
        }
        if (diagnostics != null)
        {
            DiagnosticsRow.IsVisible = true;
            Diagnostics.Click += async (_, _) => await new DiagnosticsWindow(diagnostics).ShowDialog(this);
        }
        var value = preferences.Value;
        ThemeChoice.ItemsSource = new[] { "System", "Light", "Dark" };
        ThemeChoice.SelectedIndex = (int)value.Theme;
        DeviceChoice.ItemsSource = new[] { "All devices", "Connected only", "Active devices" };
        DeviceChoice.SelectedIndex = (int)value.Devices;
        LastKnown.IsChecked = value.ShowLastKnown;
        Alerts.IsChecked = value.Alerts;
        Threshold.ItemsSource = new[] { "10%", "20%", "30%", "40%", "50%" };
        Threshold.SelectedIndex = value.Threshold / 10 - 1;
        IncludeRc.IsChecked = value.IncludeRc;
        PortableUpdates.IsVisible = !preferences.IsStore;
        StoreUpdates.IsVisible = preferences.IsStore;
        StoreVersion.Text = $"Version {Preferences.VersionText}";

        Start.IsEnabled = false;
        Activated += async (_, _) => await SyncStartupAsync();
        Start.Click += async (_, _) => await SyncStartupAsync(Start.IsChecked == true);
        ThemeChoice.SelectionChanged += (_, _) => Save(preferences);
        DeviceChoice.SelectionChanged += (_, _) => Save(preferences);
        LastKnown.IsCheckedChanged += (_, _) => Save(preferences);
        Alerts.IsCheckedChanged += (_, _) => Save(preferences);
        Threshold.SelectionChanged += (_, _) => Save(preferences);
        Automatic.IsCheckedChanged += (_, _) => preferences.SetAutomaticUpdates(Automatic.IsChecked == true);
        IncludeRc.IsCheckedChanged += (_, _) => Save(preferences);
        Check.Click += async (_, _) => await preferences.CheckAsync(manual: true);
        Skip.Click += (_, _) => preferences.Skip();
        ViewRelease.Click += (_, _) =>
        {
            if (preferences.Available is { } release)
                Open($"{ReleaseChecker.Repository}/releases/tag/{release}");
        };
        About.Click += async (_, _) => await new AboutWindow().ShowDialog(this);
        void Refresh() => UpdateStatus(preferences);
        preferences.Changed += Refresh;
        Closed += (_, _) => preferences.Changed -= Refresh;
        KeyDown += (_, e) => { if (e.Key == Key.Escape && !e.Handled) Close(); };
        Refresh();
    }

    private async Task SyncStartupAsync(bool? enabled = null)
    {
        if (_changingStart)
            return;
        _changingStart = true;
        Start.IsEnabled = false;
        try
        {
            if (enabled is { } requested)
                await Autostart.SetEnabledAsync(requested);
            Start.IsChecked = await Autostart.IsEnabledAsync();
            StartError.IsVisible = false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException
                                   or Win32Exception or System.Runtime.InteropServices.COMException or System.Security.SecurityException)
        {
            if (enabled.HasValue)
                Start.IsChecked = !enabled.Value;
            StartError.Text = "Can't access startup preferences. Check Windows Settings → Apps → Startup.";
            StartError.IsVisible = true;
        }
        finally
        {
            _changingStart = false;
            Start.IsEnabled = !StartError.IsVisible;
        }
    }

    private void Save(Preferences preferences)
    {
        if (DeviceChoice.SelectedIndex < 0 || ThemeChoice.SelectedIndex < 0 || Threshold.SelectedIndex < 0)
            return;
        preferences.Apply(preferences.Value with
        {
            Theme = (AppTheme)ThemeChoice.SelectedIndex,
            Devices = (DeviceFilter)DeviceChoice.SelectedIndex,
            ShowLastKnown = LastKnown.IsChecked == true,
            Alerts = Alerts.IsChecked == true,
            Threshold = (Threshold.SelectedIndex + 1) * 10,
            IncludeRc = IncludeRc.IsChecked == true
        });
    }

    private void UpdateStatus(Preferences preferences)
    {
        var value = preferences.Value;
        SaveStatus.Text = preferences.Saved ? "Changes are saved automatically" : "Couldn't save changes. Check folder permissions.";
        ThresholdRow.IsEnabled = value.Alerts;
        ThresholdRow.Opacity = value.Alerts ? 1 : 0.55;
        DeviceHint.Text = value.Devices switch
        {
            DeviceFilter.All => "Paired devices and USB receivers",
            DeviceFilter.Connected => "Connected to this PC",
            _ => "Connected or seen in the last 5 minutes"
        };
        if (preferences.IsStore)
            return;

        Automatic.IsChecked = value.AutomaticUpdates;
        var available = preferences.Available;
        Check.IsEnabled = !preferences.Checking;
        Offer.IsVisible = available != null && !preferences.Checking;
        Status.Text = preferences.Checking ? "Checking GitHub…"
            : preferences.Failed ? "Couldn't check for updates"
            : available != null ? $"Version {available} is available"
            : preferences.Skipped ? $"Skipped version {value.SkippedVersion}"
            : preferences.Checked ? "You’re up to date"
            : "Check GitHub for updates";
        StateIcon.Data = preferences.Checked && !preferences.Skipped && !preferences.Failed && !preferences.Checking && available == null ? OkIcon : InfoIcon;
        VersionLabel.Text = $"Version {Preferences.VersionText}";
        if (value.LastCheck is { } last)
            ToolTip.SetTip(VersionLabel, $"Last checked {last.LocalDateTime:g}");
        else
            ToolTip.SetTip(VersionLabel, null);
    }

    private void Open(string url)
    {
        LinkError.IsVisible = !AboutWindow.TryOpen(url);
        LinkError.Text = $"Open in your browser: {url}";
    }
}
