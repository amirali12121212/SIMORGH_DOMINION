#!/usr/bin/env python3
"""Regenerates manifest.json checksums from the current content files.

Usage: python3 tools/update_content_manifest.py [--bump]

Rewrites the checksums in manifest.json to match the current JSON bytes.
`--bump` bumps the manifest version (and records the change in description).
"""
import argparse
import hashlib
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CONTENT = ROOT / "Assets" / "Resources" / "Game" / "Content"
MANIFEST = CONTENT / "manifest.json"

def sha256_file(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--bump", action="store_true", help="bump manifest version")
    args = ap.parse_args()

    manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
    sections = manifest.get("sections", [])

    checksums = []
    for section in sections:
        f = CONTENT / f"{section}.json"
        if not f.exists():
            print(f"FAIL: missing section file {f.name}")
            return 1
        checksums.append({"section": section, "sha256": sha256_file(f)})

    manifest["checksums"] = checksums
    if args.bump:
        manifest["version"] = int(manifest.get("version", 0)) + 1
        manifest["description"] = (manifest.get("description", "") + " v" + str(manifest["version"])).strip()
    MANIFEST.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"OK — manifest v{manifest['version']} re-synced ({len(sections)} sections).")
    return 0

if __name__ == "__main__":
    sys.exit(main())
