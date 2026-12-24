using System.ComponentModel;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using BatteryMonitor.Core;

namespace BatteryMonitor.App;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        VersionLabel.Text = $"Version {Preferences.VersionText} · MIT";
        Project.Click += (_, _) => Open("");
        Report.Click += (_, _) => Open("/issues/new");
        Privacy.Click += (_, _) => Open("/blob/main/PRIVACY.md");
        Licenses.Click += (_, _) => Open("/tree/main/licenses");
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }

    private void Open(string path)
    {
        string url = ReleaseChecker.Repository + path;
        Error.IsVisible = !TryOpen(url);
        Error.Text = $"Open in your browser: {url}";
    }

    internal static bool TryOpen(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }
}
