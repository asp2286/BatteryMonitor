using System.Buffers.Binary;
using System.Text;

namespace BatteryMonitor.Core;

internal readonly record struct RelayIdentity(uint Token, string? Name, ProductId? Product, CheckResult Status);

/// <summary>Optional HRI v1 names are valid for one USB mount, slot and BLE connection only.</summary>
public sealed class RelaySession
{
    private readonly string _mount = Guid.NewGuid().ToString("N");
    private readonly RelayIdentity[] _slots = new RelayIdentity[2];
    private static readonly UTF8Encoding Utf8 = new(false, true);

    // The reader serializes calls for this receiver. Missing HRI support never blocks HRB.
    public async Task<IReadOnlyList<BatteryDevice>> ReadAsync(
        Func<Task<byte[]>> readBattery, Func<byte, Task<byte[]>> readFeature)
    {
        byte[] report = await readBattery();
        for (int i = 0; i < _slots.Length; ++i)
        {
            uint token = RelayBattery.Token(report, i);
            if (token == _slots[i].Token)
                continue;

            _slots[i] = default;
            if (token == 0)
                continue;

            byte id = (byte)(2 + i);
            byte[] feature = await readFeature(id);
            if (feature.Length != 64 || feature[0] != id ||
                !feature.AsSpan(1, 3).SequenceEqual("HRI"u8) || feature[4] != 1)
            {
                // Old firmware may fail the request or return a zero-padded reply.
                _slots[i] = new(token, null, null, CheckResult.NoReading);
                continue;
            }
            if (BinaryPrimitives.ReadUInt32LittleEndian(feature.AsSpan(7)) != token || feature[5] == 1)
                continue; // Pending names can change without moving the battery counter.

            string? name = DisplayName(feature, out var product);
            if (name != null || product != null)
            {
                report = await readBattery();
                if (RelayBattery.Token(report, i) != token)
                    continue;
            }
            var result = name != null || product != null ? CheckResult.Observed
                : feature[5] == 4 ? CheckResult.Failed : CheckResult.NoReading;
            _slots[i] = new(token, name, product, result);
        }

        // A second slot's feature read may have raced a disconnect of the first.
        for (int i = 0; i < _slots.Length; ++i)
            if (RelayBattery.Token(report, i) != _slots[i].Token)
                _slots[i] = default;

        return RelayBattery.ParseSession(report, _mount, DateTimeOffset.Now, _slots);
    }

    private static string? DisplayName(ReadOnlySpan<byte> data, out ProductId? id)
    {
        id = null;
        int flags = data[6], m = data[18], n = data[19];
        if (data[5] != 2 || flags is 0 or > 31 || m + n > 44 ||
            ((flags & 2) != 0) != (m != 0) || ((flags & 4) != 0) != (n != 0) ||
            ((flags & 8) != 0 && m == 0) || ((flags & 16) != 0 && n == 0) ||
            data[(20 + m + n)..].ContainsAnyExcept((byte)0))
            return null;

        if ((flags & 1) != 0)
        {
            byte source = data[11];
            if (source is not (1 or 2))
                return null;
            ushort vendor = BinaryPrimitives.ReadUInt16LittleEndian(data[12..]);
            ushort product = BinaryPrimitives.ReadUInt16LittleEndian(data[14..]);
            // Vendor IDs from Bluetooth SIG and USB-IF occupy separate namespaces.
            id = new ProductId(source, vendor, product);
            if (DeviceCatalog.Lookup(id.Value) is { } modelName)
                return modelName;
        }
        else if (data[11..18].ContainsAnyExcept((byte)0))
            return null;

        string brand = Text(data.Slice(20, m));
        string model = Text(data.Slice(20 + m, n));
        if ((flags & 16) != 0 && model.Length > 0)
            model += "…";
        if (model.Length == 0)
            return brand.Length == 0 ? null : (flags & 8) != 0 ? brand + "…" : brand;
        if (brand.Length == 0 || model.StartsWith(brand, StringComparison.OrdinalIgnoreCase))
            return model;
        return (flags & 8) != 0 ? model : $"{brand} {model}";
    }

    private static string Text(ReadOnlySpan<byte> bytes)
    {
        try
        {
            var value = Utf8.GetString(bytes);
            // Only display single-line text without directional control characters.
            return value.Any(c => char.IsControl(c) || c is '\u061C' or '\u200E' or '\u200F'
                or >= '\u2028' and <= '\u202E' or >= '\u2066' and <= '\u2069') ? "" : value.Trim();
        }
        catch (DecoderFallbackException)
        {
            return "";
        }
    }
}
