using Avalonia.Controls;
using BatteryMonitor.Core;

namespace BatteryMonitor.App;

public partial class DeviceStyleWindow : Window
{
    public DeviceStyleWindow() => InitializeComponent();

    public DeviceStyleWindow(Preferences preferences, IReadOnlyList<BatteryDevice> devices) : this()
    {
        Cancel.Click += (_, _) => Close();
        if (devices.Count == 0)
        {
            Empty.IsVisible = true;
            Editor.IsVisible = Reset.IsVisible = Save.IsVisible = false;
            Cancel.Content = "Close";
            return;
        }

        var kinds = Enum.GetValues<DeviceKind>();
        var pending = new Dictionary<string, DeviceStyle>();
        BatteryDevice? current = null;
        void Remember()
        {
            if (current != null && Icons.SelectedIndex >= 0)
                pending[current.Id] = new(Alias.Text, kinds[Icons.SelectedIndex]);
        }

        Devices.ItemsSource = devices.Select(d => $"{d.Name} ({d.Connection})").ToArray();
        Devices.SelectionChanged += (_, _) =>
        {
            Remember();
            if (Devices.SelectedIndex < 0)
                return;
            current = devices[Devices.SelectedIndex];
            var style = pending.GetValueOrDefault(current.Id) ?? preferences.Value.StyleFor(current.Id);
            StyleHint.Text = RelayBattery.IsSession(current.Id)
                ? "HID-Relay changes apply only during this connection and end when you exit the app."
                : "These changes apply only in BatteryMonitor.";
            Alias.PlaceholderText = current.Name;
            Alias.Text = style?.Name;
            Icons.ItemsSource = kinds.Select(k => k == DeviceKind.Unknown
                ? $"Automatic ({current.Kind})" : k.ToString()).ToArray();
            Icons.SelectedIndex = Math.Max(0, Array.IndexOf(kinds, style?.Icon ?? DeviceKind.Unknown));
        };
        Reset.Click += (_, _) =>
        {
            Alias.Text = null;
            Icons.SelectedIndex = 0;
        };
        Save.Click += (_, _) =>
        {
            Remember();
            var next = preferences.Value;
            foreach (var (id, style) in pending)
                next = next.WithStyle(id, style.Name, style.Icon);
            preferences.Apply(next);
            Close();
        };
        Devices.SelectedIndex = 0;
    }
}
