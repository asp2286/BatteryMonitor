# Example device report

Use [the GitHub device form](https://github.com/asp2286/BatteryMonitor/issues/new?template=device.yml) for one model and one connection. Check [known results](compatibility.md) first.

The following example illustrates the level of detail to provide.

| Field | Example |
| --- | --- |
| Request | Confirm compatibility |
| Model and revision | Keychron B1 Pro, B1P-K8-RU |
| Connection | BLE through HID-Relay, HRB v1 and HRI v1 |
| Environment | Windows 11, BatteryMonitor 0.4.0-rc.2 portable, 2026-12-29 |
| Public product key | `SIG:3434:0711` |
| Expected | The receiver reports 55%. Charging status is unknown. |
| Observed | One keyboard row, correct model, 55%, no charging icon. |
| Steps | Pair with the relay, open the tray popup, compare with the receiver. |
| Reconnect | Disconnect the keyboard, refresh, reconnect and refresh again. Record whether the old reading disappears and a new one arrives. If you skipped this check, say so. |

## Optional diagnostics

In builds with **Settings → Devices → Device diagnostics**, open the preview, select just the device you are testing and review the text. Product IDs are optional. **Copy report** puts the displayed text on the clipboard. The app never submits an issue for you.

Example preview with public IDs enabled

```text
BatteryMonitor 0.4.0-rc.2
Windows build: 10.0.26300.0
Type: Keyboard
Connection: BLE via HID-Relay
Product (source:VID:PID): SIG:3434:0711

Source checks
- HID-Relay battery (HRB): data received
- HID-Relay identity (HRI): data received

Battery readings
- Part 1: 55%, 1% steps, current, observation age 0s
```

**Refresh** uses the app's most recent observations. For a receiver this age measures when BatteryMonitor read the receiver, which may have cached the accessory's value. Devices on unsupported receivers or inaccessible HID interfaces may have no entry.

If a device is missing from the list, describe its connection and expected behavior manually. Never include serial numbers, addresses, personal or account names, raw hardware paths, unedited screenshots, packets or logs. GitHub issues are public.
