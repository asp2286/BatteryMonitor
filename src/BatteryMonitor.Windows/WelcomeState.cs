using Windows.Storage;

namespace BatteryMonitor.Windows;

/// <summary>Only the fact that the guide was dismissed is stored, once per Windows user.</summary>
public static class WelcomeState
{
    private static string MarkerPath => Path.Combine(
        PackageIdentity.Exists
            ? ApplicationData.Current.LocalFolder.Path
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BatteryMonitor"),
        "welcome.seen");

    public static bool HasSeenGuide => File.Exists(MarkerPath);

    public static void MarkGuideSeen()
    {
        try
        {
            var path = MarkerPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, string.Empty);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A read-only profile can still use the app. The guide will reappear on the next launch.
        }
    }
}
