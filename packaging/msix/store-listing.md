# Microsoft Store listing

Texts to paste into Partner Center. Describe only what the released version does (Store policy 10.1.1).

## Description

See how much charge your AirPods have left, right from the Windows taskbar.

BatteryMonitor sits in the tray and shows the lowest battery level as a number. Click it to see the left earbud, the right earbud and the charging case separately, and whether they are charging. Choose when to receive low battery notifications in Settings.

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

A small tray app that shows the battery level of your AirPods: left, right and case. It warns you when they run low. Free, open source, no ads.

## Product features

- Lowest battery level always visible in the tray
- Separate levels for the left earbud, right earbud and case
- Adjustable low battery threshold (20% by default)
- Show all paired, connected or recently active AirPods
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

- Bluetooth adapter with Bluetooth Low Energy
- AirPods or AirPods Pro with a charging case, paired with this computer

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

Without AirPods, the window says "No paired AirPods found". With Bluetooth off, it says "Bluetooth is off or not available". Both are expected.

With AirPods: pair them in Windows Bluetooth settings, start the app and open the case near the computer. The levels should appear within several seconds.
