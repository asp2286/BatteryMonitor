using Microsoft.Win32;
using Windows.UI.Notifications;

namespace BatteryMonitor.Windows;

/// <summary>Shows standard Windows notifications.</summary>
public static class Notifications
{
    public const string AppId = "BatteryMonitor";

    public static void Show(string title, string text)
    {
        var content = ToastNotificationManager.GetTemplateContent(ToastTemplateType.ToastText02);
        var lines = content.GetElementsByTagName("text");
        lines[0].AppendChild(content.CreateTextNode(title));
        lines[1].AppendChild(content.CreateTextNode(text));
        try
        {
            CreateNotifier().Show(new ToastNotification(content));
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Runtime.InteropServices.COMException)
        {
            // Notifications are optional. Windows may block the notifier or its registration.
        }
    }

    private static ToastNotifier CreateNotifier()
    {
        if (PackageIdentity.Exists)
            return ToastNotificationManager.CreateToastNotifier();

        // Windows shows notifications of an app without a package only if its ID is registered.
        using (var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\AppUserModelId\{AppId}"))
            key.SetValue("DisplayName", "BatteryMonitor");
        return ToastNotificationManager.CreateToastNotifier(AppId);
    }
}
