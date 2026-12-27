# Microsoft Store listing

Texts to paste into Partner Center. Describe only what the released version does (Store policy 10.1.1).

## Description

Check your wireless devices’ battery levels from the Windows taskbar.

BatteryMonitor shows the lowest recent battery level in the tray. Click the number to see each device and how it connects. Choose when to receive low battery notifications in Settings.

Connect Magic Mouse 2 directly over Bluetooth to see its battery percentage. Compatible HID-Relay receivers can also report Magic Mouse battery levels over USB, even when Bluetooth on the PC is off. This requires relay firmware that supports the mouse battery report.

The app reads the battery messages that AirPods broadcast over Bluetooth. It needs no driver and works even when the AirPods are connected to your phone.

Good to know:
- Pair your AirPods with this computer once, so that the app can recognize them.
- Levels update while the AirPods are broadcasting, for example when you open the case near the computer.
- AirPods broadcast levels in steps of 10%, rounded down. 89% is shown as "80%+".
- Someone else's AirPods of the same model nearby can be mistaken for yours.
- AirPods Max and other headphones are not supported.

BatteryMonitor is free and open source. It has no ads and no account, and it sends no data anywhere.

BatteryMonitor is not affiliated with or endorsed by Apple Inc. AirPods is a trademark of Apple Inc.

## Short description

See battery levels for supported wireless devices in the Windows tray. Get an alert when a battery runs low. Free and open source.

## Product features

- Lowest recent battery level in the tray
- Magic Mouse 2 battery percentage over Bluetooth or through a compatible HID-Relay receiver
- Separate levels for the left earbud, right earbud and case
- Adjustable low battery threshold (20% by default)
- Filter by connected or recently active devices
- Shows what is charging
- Optional start with Windows
- Light and dark theme
- No ads, no account, no data collection

## Search terms

- battery level
- bluetooth battery
- earbuds battery
- headphones battery
- battery tray
- low battery alert

## Additional system requirements, minimum hardware

- AirPods or AirPods Pro with a charging case, paired with a PC that supports Bluetooth Low Energy, or
- Magic Mouse 2 connected directly over Bluetooth, or
- Magic Mouse 2 or USB-C Magic Mouse with a compatible HID-Relay receiver and battery-reporting firmware

## Copyright and trademark info

Copyright (c) 2026 INNOVATIVE INFLUENCE TECHNOLOGY, LLC. AirPods is a trademark of Apple Inc.

## Links

- Privacy policy: https://github.com/asp2286/BatteryMonitor/blob/main/PRIVACY.md
- Website: https://github.com/asp2286/BatteryMonitor
- Support: https://github.com/asp2286/BatteryMonitor/issues

## Restricted capability: runFullTrust

BatteryMonitor is a Win32 desktop app written in C# with the Avalonia UI framework and packaged as MSIX. Its only executable, BatteryMonitor.exe, uses the Windows.FullTrustApplication entry point, which requires runFullTrust. The app needs to run as a desktop process to show a tray icon with a menu and to keep listening for Bluetooth battery messages while its window is hidden. It does not ask for administrator rights, install drivers or services, or change other apps or system settings. It makes no network connections. The source code is public: https://github.com/asp2286/BatteryMonitor

## Notes for certification

Thank you for testing BatteryMonitor. No account is needed.

On the first manual launch, a three-step guide explains pairing, battery readings and the tray icon. The guide uses example levels so you can try it without AirPods. Select "Skip tour" or finish with "Show batteries" to see the live battery window.

The battery window opens in the bottom right corner of the screen. It closes when you click elsewhere, and the app keeps running in the tray. Look for a gray square with a dash or a colored square with a number, possibly behind the "Show hidden icons" arrow. Click it to open the window again. Right-click it for Show, Settings, Getting started or Exit. Settings includes Start with Windows, device filters, themes and alerts. Getting started reopens the guide.

When the default filter has no matching devices, the window shows "No active devices" and a Settings button. Bluetooth can be turned off on the PC while a compatible HID-Relay receiver reports a mouse battery over USB.

With AirPods: pair them in Windows Bluetooth settings, start the app and open the case near the computer. The levels should appear within several seconds.
