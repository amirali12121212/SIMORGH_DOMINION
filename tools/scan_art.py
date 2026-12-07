#!/usr/bin/env python3
"""
Scans Assets/Art and prints the art manifest (used to keep
ART_PIPELINE.md's manifest table honest). With --update,
rewrites the manifest block between ART_MANIFEST markers.
"""
import argparse
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "Assets" / "Art"
DOC = ROOT / "ART_PIPELINE.md"

# filename → description (kept in sync with ART_PIPELINE.md spec)
DESCRIPTIONS = {
    "bldg_keep_l1.png": "Keep level 1",
    "bldg_keep_l2.png": "Keep level 2",
    "bldg_keep_l3.png": "Keep level 3",
    "bldg_barracks_l1.png": "Barracks level 1",
    "bldg_barracks_l2.png": "Barracks level 2",
    "bldg_treasury_l1.png": "Treasury level 1",
    "bldg_archery_tower_l1.png": "Archery tower level 1",
    "icon_crystal.png": "Crystal resource icon",
    "icon_coin.png": "Coin (gold) icon",
    "icon_wheat.png": "Wheat (food) resource icon",
    "icon_iron.png": "Iron resource icon",
    "soldier_infantry.png": "Infantry soldier",
    "soldier_archer.png": "Archer soldier",
    "hero_simorgh_portrait.png": "Hero portrait: Simorgh warrior",
    "env_ground_top.png": "Kingdom ground tile",
    "env_kingdom_bg.png": "Kingdom skyline background",
    "store_banner_01.png": "Store banner illustration",
    "bldg_gold_mine_l1.png": "Gold mine level 1",
    "bldg_gold_mine_l2.png": "Gold mine level 2",
    "bldg_iron_mine_l1.png": "Iron mine level 1",
    "bldg_lumber_mill_l1.png": "Lumber mill level 1",
    "bldg_warehouse_l1.png": "Warehouse level 1",
    "bldg_workshop_l1.png": "Workshop level 1",
    "bldg_temple_l1.png": "Temple level 1",
    "bldg_treasury_l2.png": "Treasury level 2 (upgraded)",
    "soldier_spearman_01.png": "Spearman soldier sprite",
    "soldier_heavy_guard_01.png": "Heavy guard soldier sprite",
}


def collect():
    files = []
    for f in sorted(ART.rglob("*")):
        if f.is_file() and f.suffix.lower() in (".png", ".jpg", ".jpeg"):
            files.append(f)
    return files


def manifest_lines():
    lines = []
    for f in collect():
        rel = f.relative_to(ROOT)
        desc = DESCRIPTIONS.get(f.name, "(unclassified)")
        lines.append(f"- `{rel.as_posix()}` — {desc} ({f.stat().st_size//1024} KB)")
    return lines


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--update", action="store_true",
                        help="Rewrite the ART_MANIFEST block in this doc")
    args = parser.parse_args()

    files = collect()
    print(f"Found {len(files)} art assets:")
    total = 0
    for f in files:
        total += f.stat().st_size
        print(f"  {f.relative_to(ROOT)}  ({f.stat().st_size//1024} KB)")
    print(f"Total: {total/1024/1024:.1f} MB")

    if args.update:
        doc = DOC.read_text(encoding="utf-8")
        new_block = "\n".join(manifest_lines())
        doc = re.sub(
            r"(<!-- ART_MANIFEST_START -->).*?(<!-- ART_MANIFEST_END -->)",
            lambda m: m.group(1) + "\n" + new_block + "\n" + m.group(2),
            doc,
            flags=re.DOTALL,
        )
        DOC.write_text(doc, encoding="utf-8")
        print("ART_PIPELINE.md manifest updated.")


if __name__ == "__main__":
    main()
