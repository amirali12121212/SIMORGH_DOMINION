#!/usr/bin/env python3
"""
Validates the content pack manifest.

Checks:
  - manifest.json parses
  - manifest.version is a positive int
  - minGameVersion is present
  - every section in the manifest has a matching JSON file AND a checksum
  - every JSON file listed in checksums actually exists in the content folder
  - every checksum matches the actual file bytes (sha256)
  - every section in the manifest also validates with validate_content.py

Exit 0 = pass, 1 = fail. This is the "content update" gate: a corrupted or
hand-edited pack cannot reach the game.
"""
import hashlib
import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CONTENT = ROOT / "Assets" / "Resources" / "Game" / "Content"
MANIFEST = CONTENT / "manifest.json"


def fail(msg):
    print(f"FAIL: {msg}")
    return 1


def main():
    if not MANIFEST.exists():
        return fail("manifest.json is missing")

    try:
        manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
    except Exception as e:
        return fail(f"manifest.json is not valid JSON: {e}")

    if not isinstance(manifest.get("version"), int) or manifest.get("version", 0) < 1:
        return fail("manifest.version must be a positive integer")

    if not manifest.get("minGameVersion"):
        return fail("manifest.minGameVersion is missing")

    sections = manifest.get("sections", [])
    if not isinstance(sections, list) or not sections:
        return fail("manifest.sections must be a non-empty list")

    checksums_raw = manifest.get("checksums", [])
    if not isinstance(checksums_raw, list):
        return fail("manifest.checksums must be a list of {section, sha256} entries")
    checksums = {}
    for entry in checksums_raw:
        if not isinstance(entry, dict) or not entry.get("section") or not entry.get("sha256"):
            return fail("each checksum entry must have section and sha256")
        checksums[entry["section"]] = entry["sha256"]

    # Every manifest section must exist as a JSON file
    for section in sections:
        f = CONTENT / f"{section}.json"
        if not f.exists():
            return fail(f"section '{section}' listed in manifest but missing file {f.relative_to(ROOT)}")

    # Every checksum must match the file content
    for section, expected in checksums.items():
        f = CONTENT / f"{section}.json"
        if not f.exists():
            return fail(f"checksum listed for '{section}' but file is missing")
        actual = hashlib.sha256(f.read_bytes()).hexdigest()
        if actual != expected:
            return fail(f"checksum mismatch for '{section}' (expected {expected}, got {actual})")

    # Every section in checksums must be in sections
    for section in checksums:
        if section not in sections:
            return fail(f"checksum listed for '{section}' but it is not in manifest.sections")

    # Delegation to the content validator
    result = subprocess.run(["python3", str(ROOT / "tools" / "validate_content.py")], capture_output=True, text=True)
    if result.returncode != 0:
        return fail(f"validate_content.py failed:\n{result.stdout}\n{result.stderr}")

    print(f"PASS — content pack v{manifest['version']} validates ({len(sections)} sections).")
    return 0


if __name__ == "__main__":
    sys.exit(main())
