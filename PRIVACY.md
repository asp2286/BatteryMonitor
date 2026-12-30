# BatteryMonitor privacy policy

Effective December 30, 2026

BatteryMonitor is published by INNOVATIVE INFLUENCE TECHNOLOGY, LLC. It shows battery levels for supported wireless devices on your computer.

**BatteryMonitor does not transmit your device details or battery readings.** BatteryMonitor has no account, ads or analytics. The Store build makes no network connections. The portable build contacts GitHub only for update checks that you request or enable.

## What the app reads

- **Bluetooth battery messages.** AirPods regularly broadcast short messages with their model, battery levels and charging state. The app listens for this one type of message and uses the levels, the time, the signal strength and the temporary Bluetooth address of the sender. It can also receive messages from other people's AirPods nearby. It ignores models that are not paired with your computer.
- **Your paired Bluetooth devices.** The app uses names, addresses, connection states, local identifiers, hardware IDs and categories from Windows to identify accessories, choose icons and combine readings.
- **Bluetooth battery levels.** The app reads battery properties from Windows and requests the standard Battery Level characteristic from connected Bluetooth LE devices. Where available it subscribes to battery changes. It does not read keyboard input.
- **USB and Bluetooth HID battery reports.** The app requests battery and charging information from supported Magic Mouse devices. For Bluetooth LE accessories connected through HID-Relay, the app reads device roles, temporary connection tokens, battery levels and their validity. Newer receivers also provide the manufacturer, model and product identifiers when available. These fields are used to choose display names locally. The relay omits Bluetooth addresses and BLE charging status. The app does not track mouse movement, clicks or keystrokes.

## How this data is used and stored

The app uses these readings to show battery levels and low battery notifications. Battery readings are held in memory and discarded on exit.

- A low battery notification contains the device name and battery level. Windows keeps it in the notification center until you or Windows remove it.
- If you turn on "Start with Windows", that choice is stored in Windows on your computer.
- When you close the welcome guide, the app saves an empty file on your computer to remember that you have seen it.
- Settings are stored locally in `settings.json`, including the time of the last successful update check and which release you skipped or were notified about. Custom names and icons for BLE devices on HID-Relay are held in memory for the connection only. For other devices the app stores the name you enter, the icon choice and a hash of the local identifier. It does not save raw Bluetooth addresses or a device inventory. Choose **Reset** for that device and save to remove its customization.
- The portable version also stores its own name in the Windows registry so that Windows can show its notifications.

## Optional device diagnostics

Opening **Device diagnostics** lets you preview a local report for one device. The selector can show names of connected devices even when a battery reading is unavailable. The report includes app and Windows versions, device type, connection, sources checked, results, battery readings, precision and observation age. You can include public vendor and product IDs when available. This option starts off.

The report omits device names, account names, addresses, serial numbers, hardware paths, input events, raw packets and other devices. BatteryMonitor does not keep a diagnostic log, save the report to disk or upload it.

**Copy report** places the preview text on the system clipboard. Clipboard history or sync may retain it or share it across your devices, depending on your Windows settings. **Device form** opens GitHub without attaching the report. If you choose to paste it into an issue and submit it, that information becomes public.

## Who receives data

The portable build queries the public BatteryMonitor releases API when you select **Check for updates** or **Check now**. If you enable automatic checks in the welcome guide or Settings, the app checks once a day while running and may retry after a failed check. Automatic checks are off by default. GitHub receives your IP address and standard request information identifying BatteryMonitor. The request does not include your settings, installed version or device data. The app compares versions on your computer. See the [GitHub Privacy Statement](https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement).

Opening a link from BatteryMonitor takes you to GitHub in your default browser.

Microsoft may collect installation, usage and crash information about apps through Windows and Microsoft Store, depending on your Windows settings, and may show developers reports based on it. The [Microsoft Privacy Statement](https://privacy.microsoft.com/privacystatement) covers that information.

## Your choices

- Exit the app to stop all battery monitoring. Turning off Bluetooth on the PC still allows readings from a USB receiver.
- Turn off its notifications in Windows notification settings.
- For the Microsoft Store version, uninstall BatteryMonitor from Windows Settings.
- For the portable version, turn off "Start with Windows", choose "Exit" from the tray menu and delete the app folder. To remove your preferences and welcome marker, delete `settings.json` and `welcome.seen` in `%LOCALAPPDATA%\BatteryMonitor`.

## Changes and contact

If the app starts to handle data differently, this page will be updated first. Its history is public in the [project repository](https://github.com/asp2286/BatteryMonitor/commits/main/PRIVACY.md).

For questions, [open an issue](https://github.com/asp2286/BatteryMonitor/issues). Issues are public, so do not include private information.
