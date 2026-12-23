using Avalonia;
using Avalonia.Controls;

namespace BatteryMonitor.App;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        using var mutex = new Mutex(initiallyOwned: true, "BatteryMonitor.SingleInstance", out bool isFirst);
        if (!isFirst)
            return;

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
    }

    // The Avalonia previewer looks this method up by name.
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();
}
