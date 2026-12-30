using System.Text.Json;

namespace BatteryMonitor.Core;

public readonly record struct ProductId(byte Source, ushort Vendor, ushort Product)
{
    // The source is part of the Bluetooth PnP key. A USB VID and a SIG company ID can overlap.
    public string? Key => Source switch
    {
        1 => $"SIG:{Vendor:X4}:{Product:X4}",
        2 => $"USB:{Vendor:X4}:{Product:X4}",
        _ => null
    };
}

public static class DeviceCatalog
{
    private static readonly Dictionary<string, string> Models = Load();

    public static string? Lookup(ProductId product) =>
        product.Key is string key ? Models.GetValueOrDefault(key) : null;

    private static Dictionary<string, string> Load()
    {
        using var stream = typeof(DeviceCatalog).Assembly.GetManifestResourceStream("BatteryMonitor.devices.json")!;
        using var json = JsonDocument.Parse(stream);
        var models = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in json.RootElement.EnumerateArray())
            if (item.TryGetProperty("product", out var key))
                models.Add(key.GetString()!, item.GetProperty("model").GetString()!);
        return models;
    }
}
