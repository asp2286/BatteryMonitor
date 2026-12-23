using System.Runtime.InteropServices;

namespace BatteryMonitor.Windows;

/// <summary>Shows a plain Windows error box, for failures that happen before the app has its own UI.</summary>
public static partial class ErrorMessage
{
    private const uint IconError = 0x10;
    private const uint SetForeground = 0x10000;

    public static void Show(string text) => MessageBox(0, text, "BatteryMonitor", IconError | SetForeground);

    [LibraryImport("user32.dll", EntryPoint = "MessageBoxW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int MessageBox(nint owner, string text, string caption, uint type);
}
