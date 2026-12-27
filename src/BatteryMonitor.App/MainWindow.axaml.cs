using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using BatteryMonitor.Core;

namespace BatteryMonitor.App;

/// <summary>Popup in the corner next to the tray. It is hidden, never closed, until the app exits.</summary>
public partial class MainWindow : Window
{
    private const int ScreenMargin = 12;
    private static readonly TimeSpan JustHidden = TimeSpan.FromMilliseconds(300);

    private long _hiddenAt;

    public MainWindow()
    {
        InitializeComponent();
        OpenSettings.Click += (_, _) => SettingsRequested?.Invoke();
        Deactivated += (_, _) =>
        {
            _hiddenAt = Stopwatch.GetTimestamp();
            Hide();
        };
        Opened += (_, _) => MoveToCorner();
        SizeChanged += (_, _) => MoveToCorner();
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
                Hide();
        };
        Closing += (_, e) =>
        {
            if (e.CloseReason == WindowCloseReason.WindowClosing)
            {
                e.Cancel = true;
                Hide();
            }
        };
    }

    public bool WasJustHidden => _hiddenAt != 0 && Stopwatch.GetElapsedTime(_hiddenAt) < JustHidden;

    public event Action? SettingsRequested;

    public void Update(IReadOnlyList<DeviceRow> rows, bool isListening, DeviceFilter filter)
    {
        Devices.ItemsSource = rows;
        EmptyState.IsVisible = rows.Count == 0;
        if (rows.Count > 0)
            return;

        EmptyTitle.Text = filter switch
        {
            DeviceFilter.Connected => "No connected devices",
            DeviceFilter.Active => "No active devices",
            _ => "No supported devices found"
        };
        Message.Text = !isListening ? "Bluetooth is unavailable. Turn it on or connect a supported USB receiver."
            : filter == DeviceFilter.Connected ? "Connect a device or change the device filter in Settings."
            : filter == DeviceFilter.Active ? "Wake a device or select All devices in Settings."
            : "Pair a supported Bluetooth device or connect a compatible USB receiver.";
    }

    private void MoveToCorner()
    {
        if (Screens.Primary is not { } screen)
            return;

        var size = PixelSize.FromSize(FrameSize ?? ClientSize, screen.Scaling);
        int margin = (int)(ScreenMargin * screen.Scaling);
        Position = screen.WorkingArea.BottomRight - new PixelPoint(size.Width + margin, size.Height + margin);
    }
}
