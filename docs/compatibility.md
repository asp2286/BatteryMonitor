# Device compatibility

Check the connection as well as the model. Each row covers battery reporting in BatteryMonitor on that connection. A working keyboard or mouse alone does not establish battery support.

- **Verified** means a live battery reading was confirmed on hardware.
- **Partial** means only some parts or functions were confirmed.
- **Untested** means we have no hardware confirmation for this path.
- **Unsupported** means the tested app version has no working battery path for this connection.

A dash means no recorded result. Precision describes the reported step. A product key in the first column identifies the accessory model. Check the App column for features that require a pre-release build. SIG and USB are different ID namespaces. A receiver can have a different ID from the accessory.

| Model and revision | Connection | Status | Precision | Charging | OS | App | Last test | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Keychron B1 Pro** · B1P-K8-RU · `SIG:3434:0711` | Bluetooth LE | Verified | 1% | Unknown | Windows 11 | 0.4.0-rc.1 | 2026-12-28 | Battery Service and keyboard icon verified alongside Magic Mouse. |
| **Keychron B1 Pro** · B1P-K8-RU · `SIG:3434:0711` | BLE via HID-Relay | Verified | 1% | Unavailable | Windows 11 | 0.4.0-rc.2 | 2026-12-29 | Live HRB reading and HRI model matched the direct Bluetooth device. |
| **Keychron B1 Pro** · B1P-K8-RU · `SIG:3434:0711` | 2.4 GHz receiver | Unsupported | — | — | Windows 11 | 0.4.0-rc.1 | 2026-12-28 | Receiver USB:3434:D027 exposed no standard battery field, directly or through a KVM. No supported vendor query. |
| **Apple Magic Mouse 2** · Lightning · `USB:05AC:0269` | Bluetooth | Verified | 1% | Unknown | Windows | 0.3.0 | — | Live HID report 0x90 verified on product 0269. |
| **Apple Magic Mouse 2** · Lightning · `USB:05AC:0269` | HID-Relay | Verified | 1% | Yes | Windows 11 | 0.4.0-rc.2 | 2026-12-29 | Battery and charging flag observed. A zero-filled receiver cache is ambiguous. |
| **Apple Magic Mouse** · USB-C · `USB:05AC:0323` | Bluetooth | Untested | — | Unknown | Windows | — | — | Direct connection needs a hardware check in #10. |
| **Apple Magic Mouse** · USB-C · `USB:05AC:0323` | HID-Relay | Untested | — | Unknown | Windows | — | — | Battery reporting needs independent confirmation. |
| **Apple AirPods Pro** · Generation unrecorded | BLE advertisements | Partial | 10% bands | Per part when reported | Windows 11 | 0.4.0-rc.1 | 2026-12-29 | Right earbud observed. Other parts can be absent. Same-model pairs can be confused. |

AirPods advertise levels in tens. For example, 90%+ covers 90–99%. Identical models nearby can share a row. HID-Relay needs HRB v1 for BLE levels and HRI v1 for model names. Its Classic Magic Mouse path uses report 0x90.

[Request a device or confirm a reading](https://github.com/asp2286/BatteryMonitor/issues/new?template=device.yml) · [Sample report](device-report.md) · [Roadmap](https://github.com/asp2286/BatteryMonitor/issues/2)

To contribute, edit [devices.json](devices.json) and run `python tools/compatibility.py` from the repository root. Include evidence for each connection. Use only public product IDs. Keep serial numbers, addresses, raw logs and personal names out of the catalog.
