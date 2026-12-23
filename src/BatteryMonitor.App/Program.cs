using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using BatteryMonitor.Windows;

namespace BatteryMonitor.App;

internal static class Program
{
    /// <summary>Signaled when the user starts the app while it is already running.</summary>
    public static readonly EventWaitHandle ShowRequested = new(false, EventResetMode.AutoReset, "BatteryMonitor.ShowRequested");

    [STAThread]
    public static void Main(string[] args)
    {
        // Explorer extracts only the exe when it is started from inside the zip, and Avalonia then crashes without a word.
        if (!CanLoad("libSkiaSharp") || !CanLoad("libHarfBuzzSharp"))
        {
            ErrorMessage.Show("Some files of BatteryMonitor are missing.\n\nIf you opened it from the zip file, extract the whole zip to a folder first, then run BatteryMonitor.exe from there.");
            return;
        }

        using var mutex = new Mutex(initiallyOwned: true, "BatteryMonitor.SingleInstance", out bool isFirst);
        if (!isFirst)
        {
            if (!args.Contains(Autostart.Argument))
                ShowRequested.Set();
            return;
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
    }

    private static bool CanLoad(string library) => NativeLibrary.TryLoad(library, typeof(Program).Assembly, searchPath: null, out _);

    // The Avalonia previewer looks this method up by name.
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UsePlatformDetect()
        // GPU rendering costs tens of megabytes, which one small window does not need.
        .With(new Win32PlatformOptions { RenderingMode = [Win32RenderingMode.Software] })
        .LogToTrace();
}
