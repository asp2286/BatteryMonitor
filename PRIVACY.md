# BatteryMonitor privacy policy

Effective December 24, 2026

BatteryMonitor is published by INNOVATIVE INFLUENCE TECHNOLOGY, LLC. It shows the battery level of your AirPods on your computer.

**BatteryMonitor does not send your data anywhere.** It makes no network connections and has no account, ads or analytics.

## What the app reads

- **Bluetooth battery messages.** AirPods regularly broadcast short messages with their model, battery levels and charging state. The app listens for this one type of message and uses the levels, the time, the signal strength and the temporary Bluetooth address of the sender. It can also receive messages from other people's AirPods nearby. It ignores models that are not paired with your computer.
- **Your paired Bluetooth devices.** The app asks Windows for the names, addresses and model numbers of paired devices to find your AirPods and show them by name. It ignores the other devices.

## How this data is used and stored

The app uses this data only to show battery levels and low battery notifications. It keeps the data in memory while it runs, and the data is gone when you exit. The app does not write it to a file.

- A low battery notification contains the name of your AirPods and their battery level. Windows keeps it in the notification center until you or Windows remove it.
- If you turn on "Start with Windows", that choice is stored in Windows on your computer.
- When you close the welcome guide, the app saves an empty file on your computer to remember that you have seen it.
- The portable version also stores its own name in the Windows registry so that Windows can show its notifications.

## Who receives data

The app shares no data with the publisher or anyone else.

Microsoft may collect installation, usage and crash information about apps through Windows and Microsoft Store, depending on your Windows settings, and may show developers reports based on it. The [Microsoft Privacy Statement](https://privacy.microsoft.com/privacystatement) covers that information.

## Your choices

- Exit the app or turn off Bluetooth to stop it from reading Bluetooth messages.
- Turn off its notifications in Windows notification settings.
- For the Microsoft Store version, uninstall BatteryMonitor from Windows Settings.
- For the portable version, turn off "Start with Windows", choose "Exit" from the tray menu and delete the app folder. To remove the welcome guide marker as well, delete `%LOCALAPPDATA%\BatteryMonitor\welcome.seen` if it exists.

## Changes and contact

If the app starts to handle data differently, this page will be updated first. Its history is public in the [project repository](https://github.com/asp2286/BatteryMonitor/commits/main/PRIVACY.md).

For questions, [open an issue](https://github.com/asp2286/BatteryMonitor/issues). Issues are public, so do not include private information.
