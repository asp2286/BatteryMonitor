# BatteryMonitor

![BatteryMonitor showing battery levels for AirPods Pro and Magic Mouse](docs/images/batterymonitor.png)

A small open-source Windows tray app that shows the battery level of your wireless devices in one place.

[Download the latest stable release for Windows x64](https://github.com/asp2286/BatteryMonitor/releases/latest)

## Works now

- AirPods battery levels, left, right and case, read from the Bluetooth LE packets they broadcast. No connection or driver is needed
- Magic Mouse 2 battery percentage over Bluetooth, plus Magic Mouse support through a compatible HID-Relay receiver
- Tray icon showing the lowest fresh level and a compact window listing devices and their connection types
- Low battery alerts once per discharge, with a configurable threshold (20% by default)
- Optional start with Windows and system, light or dark themes
- Right-click the tray icon and choose **Settings** to change preferences. Changes are saved immediately.

## Which devices appear?

**Active devices** (default) shows devices connected to this PC or seen in the last five minutes. **Connected only** includes direct connections and devices reporting through a receiver. **All devices** also shows inactive paired AirPods. The same filter applies to the tray, tooltip and low battery alerts. Stale readings can be shown in gray, but never count toward the tray minimum or trigger alerts.

## Magic Mouse

HID-Relay needs firmware that exposes the mouse's battery through HID input report `0x90` on collection `FF00:0014`. The receiver works even when Bluetooth on the PC is off. BatteryMonitor checks the report on device changes, when the popup opens, and once a minute. A mouse appears when a reading is available. A zero-filled reply from an empty relay cache is treated as unknown.

Direct Bluetooth requires Windows to expose the same readable HID report. Battery readings have been verified on hardware both through HID-Relay and over a direct Bluetooth connection to Magic Mouse 2 (product ID `0269`). Direct Bluetooth on the USB-C model (product ID `0323`) still needs hardware testing.

## Updates

The portable build can check GitHub Releases on demand. To get notified of new versions, enable daily checks on the last step of the welcome guide or in **Settings → Updates**. Daily checks are off by default.

**Include release candidates (RC)** starts on for RC builds and off for stable builds. **View release** opens the download page in your browser. To update, exit the app and extract the entire new ZIP over the old files. Microsoft Store handles updates for the Store build.

## AirPods limitations

AirPods broadcast levels rounded down to 10%, so 89% is shown as "80%+". Levels update only while the AirPods are broadcasting, for example when the case is opened nearby. AirPods Max are not supported.

The packets do not say who owns the AirPods. They are matched to your paired AirPods by model, so someone else's AirPods of the same model nearby can be mistaken for yours.

## In development for 0.4.0

The development build reads the standard Bluetooth LE Battery Service on paired, connected devices. It checks for changes via notifications where supported and periodically reads the level directly. For devices with several batteries, generic labels follow the order of the Bluetooth attribute handles.

### BLE devices through HID-Relay

Pair a Bluetooth LE keyboard or mouse with a receiver running HID-Relay firmware that supports HRB v1. The app reads the receiver's USB snapshot every five seconds while its BLE collection is available (`2E8A:000A`, usage `FF31:0042`, input report `0x01`, 40 bytes). It also checks when you open the popup or switch USB devices. No Bluetooth connection to the PC is needed. The Classic Magic Mouse report remains separate.

Each of the two BLE connections can expose up to three battery levels. Only valid levels count toward tray percentages and alerts. Stale values are marked as last known. The report identifies a keyboard or mouse by role and provides a temporary connection token. On newer firmware BatteryMonitor reads optional HRI v1 feature reports (`0x02` and `0x03`) and matches them to the same connection before and after each name lookup. It uses the reported product identifiers, manufacturer and model to choose a name. With older firmware the role is still shown. The relay does not expose the peripheral address or BLE charging status. Custom names and icons for these connections last until the connection or app session ends.

### Direct connections and settings

The app also checks Windows battery properties when a live reading is unavailable. An initial Windows value of unknown age is shown as **Last known**. It can affect the tray and alerts only after a change is observed during that connection.

Open **Settings → Devices → Customize** to change a display name or icon locally. **Reset** restores automatic detection for the selected device. Save to apply the changes.

### Check a device or report a problem

See the [compatibility table](docs/compatibility.md) for results by model, connection and app version. For example, the Keychron B1 Pro reports battery levels over Bluetooth LE and through HID-Relay. Its own 2.4 GHz receiver has no supported battery reading yet.

In development builds with **Settings → Devices → Device diagnostics**, choose **Preview…** and select a device. **Refresh** updates the snapshot. Review the text before choosing **Copy report**. Product IDs are optional. BatteryMonitor does not upload the report.

[Request or confirm a device](https://github.com/asp2286/BatteryMonitor/issues/new?template=device.yml) · [Sample report](docs/device-report.md) · [Device support roadmap](https://github.com/asp2286/BatteryMonitor/issues/2)

## Later

- [Linux support](https://github.com/asp2286/BatteryMonitor/issues/1)

## Build

Requires Windows 10 or 11 and the .NET 10 SDK or newer.

```
dotnet run --project src/BatteryMonitor.App
dotnet test --solution BatteryMonitor.slnx
```

To make a native build that runs without .NET installed:

```
dotnet publish src/BatteryMonitor.App -c Release -r win-x64 -o artifacts/BatteryMonitor
```

This also needs the Visual Studio C++ build tools. If the linker step fails because `vswhere.exe` is not found, add `C:\Program Files (x86)\Microsoft Visual Studio\Installer` to `PATH`.

## Privacy

BatteryMonitor does not transmit device details or battery readings. Only the portable build offers optional update checks through GitHub. See the [privacy policy](PRIVACY.md).

## License

[MIT](LICENSE)

Not affiliated with or endorsed by Apple or any other device manufacturer. AirPods is a trademark of Apple Inc.
