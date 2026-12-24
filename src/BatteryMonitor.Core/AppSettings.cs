using System.Text.Json;
using System.Text.Json.Serialization;

namespace BatteryMonitor.Core;

public enum AppTheme { System, Light, Dark }
public enum DeviceFilter { All, Connected, Active }

public sealed record AppSettings(
    AppTheme Theme = AppTheme.System,
    DeviceFilter Devices = DeviceFilter.Active,
    bool ShowLastKnown = true,
    bool Alerts = true,
    int Threshold = 20,
    bool AutomaticUpdates = false,
    bool IncludeRc = false,
    DateTimeOffset? LastCheck = null,
    string? NotifiedVersion = null,
    string? SkippedVersion = null)
{
    public bool CheckDue(DateTimeOffset now) => AutomaticUpdates &&
        (LastCheck is not { } last || last > now || now - last >= TimeSpan.FromDays(1));

    public bool ShouldNotify(string version) => version != NotifiedVersion && version != SkippedVersion;
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(AppSettings))]
internal partial class SettingsJson : JsonSerializerContext;

public sealed class SettingsStore(string directory)
{
    private readonly string _path = Path.Combine(directory, "settings.json");

    public AppSettings Load(bool isRc)
    {
        var defaults = new AppSettings { IncludeRc = isRc };
        try
        {
            var value = JsonSerializer.Deserialize(File.ReadAllBytes(_path), SettingsJson.Default.AppSettings);
            if (value is null)
                return defaults;

            return value with
            {
                Theme = Enum.IsDefined(value.Theme) ? value.Theme : defaults.Theme,
                Devices = Enum.IsDefined(value.Devices) ? value.Devices : defaults.Devices,
                Threshold = value.Threshold is >= 10 and <= 50 && value.Threshold % 10 == 0 ? value.Threshold : defaults.Threshold
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return defaults;
        }
    }

    public bool TrySave(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(directory);
            var bytes = JsonSerializer.SerializeToUtf8Bytes(settings, SettingsJson.Default.AppSettings);
            File.WriteAllBytes(_path + ".tmp", bytes);
            File.Move(_path + ".tmp", _path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
