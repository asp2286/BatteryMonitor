using Microsoft.Win32;
using Windows.UI.Notifications;

namespace BatteryMonitor.Windows;

/// <summary>Shows standard Windows notifications.</summary>
public static class Notifications
{
    public const string AppId = "BatteryMonitor";

    public static void Show(string title, string text)
    {
        // Windows shows notifications of an app without an installer only if its ID is registered.
        using (var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\AppUserModelId\{AppId}"))
            key.SetValue("DisplayName", "BatteryMonitor");

        var content = ToastNotificationManager.GetTemplateContent(ToastTemplateType.ToastText02);
        var lines = content.GetElementsByTagName("text");
        lines[0].AppendChild(content.CreateTextNode(title));
        lines[1].AppendChild(content.CreateTextNode(text));
        ToastNotificationManager.CreateToastNotifier(AppId).Show(new ToastNotification(content));
    }
}
