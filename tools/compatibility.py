"""Regenerate the public compatibility table from the embedded device catalog."""
import argparse
import json
import re
from datetime import date
from pathlib import Path

docs = Path(__file__).resolve().parents[1] / "docs"
table = docs / "compatibility.md"
header = """# Device compatibility

Check the connection as well as the model. Each row covers battery reporting in BatteryMonitor on that connection. A working keyboard or mouse alone does not establish battery support.

- **Verified** means a live battery reading was confirmed on hardware.
- **Partial** means only some parts or functions were confirmed.
- **Untested** means we have no hardware confirmation for this path.
- **Unsupported** means the tested app version has no working battery path for this connection.

A dash means no recorded result. Precision describes the reported step. A product key in the first column identifies the accessory model. Check the App column for features that require a pre-release build. SIG and USB are different ID namespaces. A receiver can have a different ID from the accessory.

| Model and revision | Connection | Status | Precision | Charging | OS | App | Last test | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |"""

footer = """
AirPods advertise levels in tens. For example, 90%+ covers 90–99%. Identical models nearby can share a row. HID-Relay needs HRB v1 for BLE levels and HRI v1 for model names. Its Classic Magic Mouse path uses report 0x90.

[Request a device or confirm a reading](https://github.com/asp2286/BatteryMonitor/issues/new?template=device.yml) · [Sample report](device-report.md) · [Roadmap](https://github.com/asp2286/BatteryMonitor/issues/2)

To contribute, edit [devices.json](devices.json) and run `python tools/compatibility.py` from the repository root. Include evidence for each connection. Use only public product IDs. Keep serial numbers, addresses, raw logs and personal names out of the catalog.
"""

def render():
    lines = [header]
    products, rows = set(), set()
    for device in json.loads((docs / "devices.json").read_text(encoding="utf-8")):
        name = device["model"]
        product = device.get("product")
        if product:
            if not re.fullmatch(r"(SIG|USB):[0-9A-F]{4}:[0-9A-F]{4}", product) or product in products:
                raise ValueError(f"Invalid or duplicate product {product}")
            products.add(product)
        label = f"**{name}** · {device['revision']}" + (f" · `{product}`" if product else "")
        for check in device["checks"]:
            key = (label, check["connection"])
            if key in rows or check["status"] not in {"Verified", "Partial", "Untested", "Unsupported"}:
                raise ValueError(key)
            rows.add(key)
            if check["lastTest"] != "—":
                date.fromisoformat(check["lastTest"])
            fields = [label] + [check[k] for k in (
                "connection", "status", "precision", "charging", "os", "version", "lastTest", "evidence")]
            if any(not s.strip() or "|" in s or len(s.splitlines()) != 1 for s in fields):
                raise ValueError(key)
            lines.append("| " + " | ".join(fields) + " |")
    return "\n".join(lines + [footer])

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true")
    if parser.parse_args().check:
        if table.read_text(encoding="utf-8") != render():
            raise SystemExit("Run python tools/compatibility.py to update the table.")
    else:
        table.write_text(render(), encoding="utf-8")
