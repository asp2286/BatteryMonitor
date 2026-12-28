namespace BatteryMonitor.Core;

public enum DeviceKind { Unknown, Keyboard, Mouse, Headphones, Controller, Pen, Trackpad, Speaker }

public static class BluetoothBattery
{
    public static BatteryLevel? Parse(ReadOnlySpan<byte> data, DateTimeOffset now) =>
        data is [<= 100] ? new BatteryLevel(data[0], false, now) : null;

    // Do not renew a cached value just because Windows returned it again.
    public static BatteryLevel? ObserveWindows(int percent, BatteryLevel? previous, DateTimeOffset now) =>
        percent switch
        {
            < 0 or > 100 => null,
            _ when previous?.Percent == percent => previous,
            _ => new BatteryLevel(percent, false, now, LastKnownOnly: previous is null)
        };

    // Some keyboards expose mouse and media interfaces as well. Prefer the primary
    // endpoint category over individual HID collections. Never guess from a name.
    public static DeviceKind Classify(IEnumerable<string> categories, ushort appearance, IEnumerable<string> hardwareIds)
    {
        foreach (string category in categories)
        {
            var kind = category switch
            {
                "Input.Keyboard" => DeviceKind.Keyboard,
                "Input.Mouse" => DeviceKind.Mouse,
                "Input.Touchpad" => DeviceKind.Trackpad,
                "Input.Pen" => DeviceKind.Pen,
                "Input.Gaming" or "Input.Gamepad" => DeviceKind.Controller,
                "Audio.Headphone" or "Audio.Headset" => DeviceKind.Headphones,
                "Audio.Speaker" => DeviceKind.Speaker,
                _ => DeviceKind.Unknown
            };
            if (kind != DeviceKind.Unknown)
                return kind;
        }

        // Bluetooth Assigned Numbers, HID appearances.
        return appearance switch
        {
            0x03C1 => DeviceKind.Keyboard,
            0x03C2 => DeviceKind.Mouse,
            0x03C3 or 0x03C4 => DeviceKind.Controller,
            0x03C7 => DeviceKind.Pen,
            0x03C9 => DeviceKind.Trackpad,
            _ when hardwareIds.Contains("HID_DEVICE_UP:0001_U:0006", StringComparer.OrdinalIgnoreCase) => DeviceKind.Keyboard,
            _ when hardwareIds.Contains("HID_DEVICE_UP:0001_U:0002", StringComparer.OrdinalIgnoreCase) => DeviceKind.Mouse,
            _ => DeviceKind.Unknown
        };
    }
}
