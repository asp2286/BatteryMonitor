using Avalonia.Controls;
using Avalonia.Input;

namespace BatteryMonitor.App;

public partial class WelcomeWindow : Window
{
    private readonly (Control Picture, string Heading, string Description)[] _steps;
    private readonly bool _offerUpdates;
    private int _index;

    public WelcomeWindow(Preferences preferences) : this()
    {
        if (preferences.IsStore)
            return;

        _offerUpdates = true;
        void Refresh()
        {
            Automatic.IsChecked = preferences.Value.AutomaticUpdates;
            SaveError.IsVisible = !preferences.Saved;
        }

        Refresh();
        Automatic.IsCheckedChanged += (_, _) => preferences.SetAutomaticUpdates(Automatic.IsChecked == true);
        preferences.Changed += Refresh;
        Closed += (_, _) => preferences.Changed -= Refresh;
    }

    public WelcomeWindow()
    {
        InitializeComponent();
        _steps =
        [
            (Pairing, "See your batteries in one place",
                "Connect a Bluetooth keyboard or mouse, plug in HID-Relay, or open your paired AirPods case nearby. Devices that report battery levels appear here."),
            (Levels, "Read the battery levels",
                "A lightning bolt means charging. Gray numbers show older readings. Some devices report in steps. For AirPods, 80%+ means 80–89%."),
            (Tray, "Find BatteryMonitor in the tray",
                "The number by the clock shows the lowest charge. Look under the arrow if it’s hidden. Click the number for details. You can adjust low battery alerts in Settings."),
        ];
        Back.Click += (_, _) => ShowStep(_index - 1);
        Skip.Click += (_, _) => Close();
        Next.Click += (_, _) =>
        {
            if (_index == _steps.Length - 1)
                Close();
            else
                ShowStep(_index + 1);
        };
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
                Close();
        };
        ShowStep(0);
    }

    private void ShowStep(int index)
    {
        _index = index;
        var step = _steps[index];
        foreach (var item in _steps)
            item.Picture.IsVisible = item.Picture == step.Picture;

        PositionLabel.Text = $"Step {index + 1} of {_steps.Length}";
        Heading.Text = step.Heading;
        Description.Text = step.Description;
        Back.IsVisible = index > 0;
        bool lastStep = index == _steps.Length - 1;
        Skip.IsVisible = !lastStep;
        Next.Content = lastStep ? "Show batteries" : "Next";
        UpdateOption.IsVisible = _offerUpdates && lastStep;
        // Keep the navigation buttons in place when the checkbox appears.
        Illustration.Height = UpdateOption.IsVisible ? 134 : 174;
    }
}
