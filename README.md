# BatteryMonitor

A small open-source Windows tray app that shows the battery level of your wireless devices in one place.

> **Status: early development.** There is nothing to download yet. The list below is the plan for the first version, not a list of working features.

## Planned for the first version

- Battery sources:
  - AirPods, from the Bluetooth LE packets they broadcast
  - Bluetooth LE devices that implement the standard Battery Service
  - Bluetooth headsets whose battery level Windows already reports
- Tray icon showing the lowest battery level, and a compact window listing all devices
- Low battery notification
- Start with Windows

Each battery source will be a separate module, so support for new devices can be added without changing the rest of the app.

## Planned technology

C#, .NET 10, WPF. Windows 10 and 11. No custom drivers.

## License

[MIT](LICENSE)

Not affiliated with or endorsed by Apple or any other device manufacturer. AirPods is a trademark of Apple Inc.
