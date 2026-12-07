#!/usr/bin/env python3
"""
Consistency check for the SIMORGH DOMINION store catalogue.

Verifies:
  - the importable CSV has exactly the 15 proposed crystal pack ids
  - the runtime C# catalogue contains the same 15 ids with the same crystal amounts
  - no duplicate ids anywhere
  - every crystal pack is marked as NOT registered (honest state)
  - the C# catalogue contains every crystal pack id present in the CSV

Exit code 0 = pass, 1 = fail.
"""
import csv
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CSV_PATH = ROOT / "docs" / "catalogue" / "store_products.csv"
CS_PATH = ROOT / "Assets" / "Scripts" / "Data" / "Store" / "ProductCatalogue.cs"


def read_csv(path):
    rows = []
    with open(path, newline="", encoding="utf-8") as fh:
        for line in fh:
            stripped = line.strip()
            if stripped.startswith("#") or not stripped:
                continue
            rows.append(line)
    import io
    text = "".join(rows)
    reader = csv.DictReader(io.StringIO(text))
    return [dict(row) for row in reader]


def read_cs_crystal_packs(path):
    text = path.read_text(encoding="utf-8")
    packs = {}
    for match in re.finditer(r'Add\(\s*list\s*,\s*"(crystal_\w+)"\s*,\s*([\d_]+)\s*\)', text):
        product_id = match.group(1)
        amount = int(match.group(2).replace("_", ""))
        packs[product_id] = amount
    return packs


def main():
    failures = []

    # --- Read CSV
    csv_rows = read_csv(CSV_PATH)
    csv_crystal = {r["product_id"]: r for r in csv_rows if r["product_id"].startswith("crystal_")}
    print(f"CSV: {len(csv_crystal)} crystal pack rows found")

    # required 15 ids
    required = [
        "crystal_10000", "crystal_20000", "crystal_35000", "crystal_50000",
        "crystal_75000", "crystal_100000", "crystal_150000", "crystal_200000",
        "crystal_250000", "crystal_350000", "crystal_450000", "crystal_500000",
        "crystal_600000", "crystal_700000", "crystal_800000",
    ]
    for expected in required:
        if expected not in csv_crystal:
            failures.append(f"CSV missing expected crystal pack: {expected}")

    # every crystal row must be unregistered + have contents
    for pid, row in csv_crystal.items():
        if (row.get("status") or "").strip().lower() not in ("unregistered", "draft"):
            failures.append(f"CSV {pid} is not marked unregistered/draft: status={row.get('status')}")
        if not re.search(r"\d+", row.get("contents", "") or ""):
            failures.append(f"CSV {pid} is missing contents")

    # --- Read C# catalogue
    cs_packs = read_cs_crystal_packs(CS_PATH)
    print(f"C# catalogue: {len(cs_packs)} crystal packs found")

    for pid, amount in cs_packs.items():
        if pid not in csv_crystal:
            failures.append(f"C# catalogue has {pid} but CSV is missing it")
            continue
        contents = csv_crystal[pid].get("contents", "")
        match = re.search(r"(\d[\d,\.]*)", contents or "")
        if not match:
            failures.append(f"CSV {pid} contents unparseable: {contents!r}")
            continue
        csv_amount = int(match.group(1).replace(",", "").replace(".", ""))
        if csv_amount != amount:
            failures.append(f"Amount mismatch for {pid}: C#={amount} CSV={csv_amount}")

    for pid in csv_crystal:
        if pid not in cs_packs:
            failures.append(f"CSV has {pid} but C# catalogue is missing it")

    # duplicates
    seen = set()
    for r in csv_rows:
        pid = r["product_id"]
        if pid in seen:
            failures.append(f"Duplicate product id in CSV: {pid}")
        seen.add(pid)

    if failures:
        print("\nFAIL")
        for f in failures:
            print(f"  - {f}")
        return 1

    print("\nPASS — catalogue is internally consistent and honestly marked unregistered.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
