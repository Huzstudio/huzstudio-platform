"""Verify the two reviewed bootstrap packages before restore/build."""
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
manifest = json.loads((ROOT / "vendor/manifest.json").read_text())
feed = ROOT / "vendor/nuget"
expected = manifest["packages"]
if set(expected) != {item.name for item in feed.iterdir()}:
    raise SystemExit("Bootstrap feed inventory mismatch")
for name, digest in expected.items():
    if hashlib.sha512((feed / name).read_bytes()).hexdigest() != digest:
        raise SystemExit("Bootstrap package checksum mismatch")
print("Bootstrap package inventory and SHA-512 verified.")
