using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using BatteryMonitor.Core;

namespace BatteryMonitor.App;

public partial class DiagnosticsWindow : Window
{
    private const string Form = ReleaseChecker.Repository + "/issues/new?template=device.yml";
    private BatteryDevice[] _devices = [];
    private DateTimeOffset _observed;

    public DiagnosticsWindow() => InitializeComponent();

    public DiagnosticsWindow(Func<IReadOnlyList<BatteryDevice>> snapshot) : this()
    {
        void Refresh()
        {
            string? previous = Selected?.Id;
            _observed = DateTimeOffset.Now;
            Device.SelectedIndex = -1;
            _devices = snapshot().OrderBy(d => d.Name, StringComparer.CurrentCulture).ToArray();
            Device.ItemsSource = _devices.Select((d, i) => $"{i + 1}. {d.Name} ({d.Connection})").ToArray();
            int index = Array.FindIndex(_devices, d => d.Id == previous);
            Device.SelectedIndex = index < 0 && _devices.Length == 1 && previous == null ? 0 : index;
            RenderPreview();
        }

        Device.SelectionChanged += (_, _) =>
        {
            IncludeProduct.IsChecked = false;
            RenderPreview();
        };
        IncludeProduct.IsCheckedChanged += (_, _) => RenderPreview();
        Reload.Click += (_, _) => Refresh();
        Dismiss.Click += (_, _) => Close();
        KeyDown += (_, e) => { if (e.Key == Key.Escape && !e.Handled) Close(); };
        Request.Click += (_, _) => Status.Text = AboutWindow.TryOpen(Form)
            ? "The form opens in your browser. Paste the report only if you choose to share it."
            : $"Open in your browser: {Form}";
        Copy.Click += async (_, _) =>
        {
            if (Selected == null || Preview.Text is not { Length: > 0 } report)
                return;
            try
            {
                var clipboard = TopLevel.GetTopLevel(this)?.Clipboard ?? throw new InvalidOperationException();
                await clipboard.SetValueAsync(DataFormat.Text, report);
                if (Preview.Text == report)
                    Status.Text = "Report copied. Review it before posting to a public issue.";
            }
            catch (Exception ex) when (ex is ExternalException or InvalidOperationException or IOException
                                       or UnauthorizedAccessException or NotSupportedException or OperationCanceledException)
            {
                Status.Text = "Clipboard unavailable. Select the preview text and copy it manually.";
            }
        };
        Refresh();
    }

    private BatteryDevice? Selected => _devices.ElementAtOrDefault(Device.SelectedIndex);

    private void RenderPreview()
    {
        var selected = Selected;
        Device.IsEnabled = _devices.Length > 0;
        Copy.IsEnabled = selected != null;
        IncludeProduct.IsEnabled = selected?.Diagnostics?.Product?.Key != null;
        Preview.Text = selected == null
            ? _devices.Length == 0 ? "No devices detected. Connect or wake a device, then refresh."
                : "Select one device to preview its report."
            : DiagnosticReport.Create(selected, ReleaseVersion.Parse(Preferences.Version),
                Environment.OSVersion.Version, _observed, IncludeProduct.IsChecked == true);
        Preview.CaretIndex = 0;
        Status.Text = "Refresh uses the latest readings. The GitHub form opens without device data.";
    }
}
