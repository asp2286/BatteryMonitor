# BatteryMonitor

A small open-source Windows tray app that shows the battery level of your wireless devices in one place.

> **Status: early development.** There is no release to download yet. You can build the app from source.

## Works now

- AirPods battery levels, left, right and case, read from the Bluetooth LE packets they broadcast. No connection or driver is needed
- Tray icon showing the lowest level, and a compact window listing your paired AirPods
- Notification when a level drops below 20%, once per discharge
- Optional start with Windows, switched on in the tray menu

AirPods broadcast levels rounded down to 10%, so 89% is shown as "80%+". Levels update only while the AirPods are broadcasting, for example when the case is opened nearby. AirPods Max are not supported.

The packets do not say who owns the AirPods. They are matched to your paired AirPods by model, so someone else's AirPods of the same model nearby can be mistaken for yours.

## Planned for the first version

- Bluetooth LE devices that implement the standard Battery Service
- Bluetooth headsets whose battery level Windows already reports

## Later

- [Linux support](https://github.com/asp2286/BatteryMonitor/issues/1)

## Build

Requires Windows 10 or 11 and the .NET 10 SDK or newer.

```
dotnet run --project src/BatteryMonitor.App
dotnet test --solution BatteryMonitor.slnx
```

## License

[MIT](LICENSE)

Not affiliated with or endorsed by Apple or any other device manufacturer. AirPods is a trademark of Apple Inc.
