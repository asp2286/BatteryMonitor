using Microsoft.Win32;

namespace BatteryMonitor.Windows;

/// <summary>Starts the app when the current user signs in to Windows.</summary>
public static class Autostart
{
    private const string ValueName = "BatteryMonitor";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    // Task Manager keeps its own on/off switch here. An odd first byte means the user turned the app off.
    private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    private static string Command => $"\"{Environment.ProcessPath}\"";

    public static bool IsEnabled
    {
        get
        {
            using var run = Registry.CurrentUser.OpenSubKey(RunKey);
            using var approved = Registry.CurrentUser.OpenSubKey(ApprovedKey);
            bool isTurnedOff = approved?.GetValue(ValueName) is byte[] and [var state, ..] && state % 2 == 1;
            return !isTurnedOff && string.Equals(run?.GetValue(ValueName) as string, Command, StringComparison.OrdinalIgnoreCase);
        }
    }

    public static void SetEnabled(bool enabled)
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
