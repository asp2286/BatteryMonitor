using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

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

    public void Update(IReadOnlyList<DeviceRow> rows, bool isListening)
    {
        Devices.ItemsSource = rows;
        Message.Text = !isListening ? "Bluetooth is off or not available."
            : rows.Count == 0 ? "No paired AirPods found. Pair them in Windows Bluetooth settings."
            : rows.All(r => r.Parts.All(p => p.LastSeen is null)) ? "Waiting for AirPods. Open the case near this computer."
            : null;
        Message.IsVisible = Message.Text is not null;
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
