using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BatteryMonitor.Core;

public enum AppTheme { System, Light, Dark }
public enum DeviceFilter { All, Connected, Active }
public sealed record DeviceStyle(string? Name, DeviceKind Icon);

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
    string? SkippedVersion = null,
    Dictionary<string, DeviceStyle>? DeviceStyles = null)
{
    // Do not persist a Bluetooth address, PnP path or original friendly name.
    private static string StyleKey(string id) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(id)));

    // HRB has connection tokens only. A new USB session can reuse any token.
    [JsonIgnore]
    private Dictionary<string, DeviceStyle>? SessionStyles { get; init; }

    public DeviceStyle? StyleFor(string id) => RelayBattery.IsSession(id)
        ? SessionStyles?.GetValueOrDefault(id)
        : DeviceStyles?.GetValueOrDefault(StyleKey(id));

    public AppSettings WithStyle(string id, string? name, DeviceKind icon)
    {
        bool session = RelayBattery.IsSession(id);
        var previous = session ? SessionStyles : DeviceStyles;
        var styles = previous is null ? new Dictionary<string, DeviceStyle>() : new(previous);
        string key = session ? id : StyleKey(id);
        if (string.IsNullOrWhiteSpace(name) && icon == DeviceKind.Unknown)
            styles.Remove(key);
        else
            styles[key] = new(string.IsNullOrWhiteSpace(name) ? null : name.Trim(), icon);
        return session
            ? this with { SessionStyles = styles.Count == 0 ? null : styles }
            : this with { DeviceStyles = styles.Count == 0 ? null : styles };
    }

    public BatteryDevice Customize(BatteryDevice device) =>
        StyleFor(device.Id) is { } style ? device with
        {
            Name = style.Name ?? device.Name,
            Kind = style.Icon == DeviceKind.Unknown ? device.Kind : style.Icon
        } : device;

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
