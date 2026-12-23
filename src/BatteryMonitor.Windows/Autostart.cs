using System.Diagnostics;
using Microsoft.Win32;
using Windows.ApplicationModel;

namespace BatteryMonitor.Windows;

/// <summary>Starts the app when the current user signs in to Windows.</summary>
public static class Autostart
{
    private const string ValueName = "BatteryMonitor";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    // Task Manager keeps its own on/off switch here. An odd first byte means the user turned the app off.
    private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    // Must match the startup task in packaging/msix/AppxManifest.xml.
    private const string TaskId = "BatteryMonitor";

    private static string Command => $"\"{Environment.ProcessPath}\"";

    public static async Task<bool> IsEnabledAsync() => PackageIdentity.Exists
        ? (await StartupTask.GetAsync(TaskId)).State is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy
        : IsRunKeyEnabled();

    public static async Task SetEnabledAsync(bool enabled)
    {
        if (!PackageIdentity.Exists)
        {
            SetRunKey(enabled);
            return;
        }

        var task = await StartupTask.GetAsync(TaskId);
        if (!enabled)
            task.Disable();
        else if (await task.RequestEnableAsync() == StartupTaskState.DisabledByUser)
            // Windows does not let the app undo a switch the user turned off, so show the user that switch.
            Process.Start(new ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true })?.Dispose();
    }

    private static bool IsRunKeyEnabled()
    {
        using var run = Registry.CurrentUser.OpenSubKey(RunKey);
        using var approved = Registry.CurrentUser.OpenSubKey(ApprovedKey);
        bool isTurnedOff = approved?.GetValue(ValueName) is byte[] and [var state, ..] && state % 2 == 1;
        return !isTurnedOff && string.Equals(run?.GetValue(ValueName) as string, Command, StringComparison.OrdinalIgnoreCase);
    }

    private static void SetRunKey(bool enabled)
    {
        using var run = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled)
            run.SetValue(ValueName, Command);
        else
            run.DeleteValue(ValueName, throwOnMissingValue: false);

        using var approved = Registry.CurrentUser.OpenSubKey(ApprovedKey, writable: true);
        approved?.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
