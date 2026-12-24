using System.Runtime.InteropServices;

namespace BatteryMonitor.Windows;

/// <summary>Tells the MSIX package from the portable build.</summary>
public static partial class PackageIdentity
{
    private const int NoPackage = 15700; // APPMODEL_ERROR_NO_PACKAGE

    /// <summary>
    /// True when the app runs from its MSIX package. Windows then gives it a private view of the registry,
    /// so whatever other programs must see is declared in the package manifest instead.
    /// </summary>
    public static bool Exists { get; } = HasPackage();

    private static bool HasPackage()
    {
        uint length = 0;
        return GetCurrentPackageFullName(ref length, 0) != NoPackage;
    }

    public static string SettingsDirectory => Exists
        ? global::Windows.Storage.ApplicationData.Current.LocalFolder.Path
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BatteryMonitor");

    [LibraryImport("kernel32.dll")]
    private static partial int GetCurrentPackageFullName(ref uint length, nint name);
}
