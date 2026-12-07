#!/usr/bin/env python3
"""
Validates the game content files in Assets/Resources/Game/Content/.

Checks:
  - JSON parses
  - buildings: unique ids; level counts match maxLevel; each level has a cost
    and health; referenced resources exist; images exist in Assets/Art
  - units: unique ids; levels have health/attack/speed/cost; images exist
  - heroes: unique ids; levels have stats; images exist
  - stages: unique ids; strictly increasing difficulty; enemy unit ids exist;
    rewards use valid resources
  - economy: storageCaps/startingResources cover all resources; sane positive values
  - consistency with resources.json

Exit 0 = pass, 1 = fail. No engine needed.
"""
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CONTENT = ROOT / "Assets" / "Resources" / "Game" / "Content"
ART = ROOT / "Assets" / "Art"

failures = []


def fail(msg):
    failures.append(msg)


def load_json(name):
    path = CONTENT / name
    if not path.exists():
        fail(f"missing file: {path.relative_to(ROOT)}")
        return None
    try:
        return json.loads(path.read_text(encoding="utf-8"))
    except Exception as e:
        fail(f"{name}: invalid JSON — {e}")
        return None


def collect_art_names():
    names = set()
    for f in ART.rglob("*"):
        if f.is_file() and f.suffix.lower() in (".png", ".jpg", ".jpeg"):
            names.add(f.stem)
    return names


def check_image(image, owner, art_names):
    if image is None:
        return
    if image not in art_names:
        fail(f"{owner}: image '{image}' not found in Assets/Art (available: {sorted(art_names)[:8]}...)")


def validate_resources(resources):
    seen = set()
    for r in resources:
        rid = r.get("id")
        if not rid:
            fail("resources: entry missing id")
            continue
        if rid in seen:
            fail(f"resources: duplicate id '{rid}'")
        seen.add(rid)
        for field in ("nameFa", "nameEn", "max", "starting"):
            if field not in r:
                fail(f"resources: '{rid}' missing {field}")
        if not isinstance(r.get("max"), int) or r.get("max", 0) <= 0:
            fail(f"resources: '{rid}' has invalid max")
        if not isinstance(r.get("starting"), (int, float)) or r.get("starting", -1) < 0:
            fail(f"resources: '{rid}' has invalid starting")
        if r.get("starting", 0) > r.get("max", 0):
            fail(f"resources: '{rid}' starting amount > max")
    return seen


def validate_buildings(data, resource_ids, art_names):
    if data is None:
        return set()
    seen = set()
    for b in data.get("buildings", []):
        bid = b.get("id")
        if not bid:
            fail("buildings: entry missing id")
            continue
        if bid in seen:
            fail(f"buildings: duplicate id '{bid}'")
        seen.add(bid)

        for field in ("nameFa", "nameEn", "maxLevel", "levels"):
            if field not in b:
                fail(f"buildings: '{bid}' missing {field}")

        check_image(b.get("image"), f"buildings/'{bid}'", art_names)

        levels = b.get("levels", [])
        if len(levels) != b.get("maxLevel"):
            fail(f"buildings: '{bid}' has {len(levels)} levels but maxLevel={b.get('maxLevel')}")

        for lv in levels:
            if "cost" not in lv or not isinstance(lv["cost"], dict):
                fail(f"buildings/'{bid}' level {lv.get('level')}: missing cost")
                continue
            for res, qty in lv["cost"].items():
                if res not in resource_ids:
                    fail(f"buildings/'{bid}' level {lv.get('level')}: unknown resource '{res}'")
                if not isinstance(qty, (int, float)) or qty < 0:
                    fail(f"buildings/'{bid}' level {lv.get('level')}: negative cost {res}={qty}")
            if "health" not in lv or lv["health"] <= 0:
                fail(f"buildings/'{bid}' level {lv.get('level')}: invalid health")

        # production keys must be valid resources
        if "production" in b:
            for res in b["production"]:
                if res not in resource_ids:
                    fail(f"buildings/'{bid}': production uses unknown resource '{res}'")

        # per-level production (some levels define it inline)
        for lv in levels:
            prod = lv.get("production")
            if isinstance(prod, dict):
                for res in prod:
                    if res not in resource_ids:
                        fail(f"buildings/'{bid}' level {lv.get('level')}: production uses unknown resource '{res}'")

    return seen


def validate_units(data, resource_ids, art_names):
    if data is None:
        return set()
    seen = set()
    for u in data.get("units", []):
        uid = u.get("id")
        if not uid:
            fail("units: entry missing id")
            continue
        if uid in seen:
            fail(f"units: duplicate id '{uid}'")
        seen.add(uid)

        check_image(u.get("image"), f"units/'{uid}'", art_names)

        if "levels" not in u or not u["levels"]:
            fail(f"units: '{uid}' has no levels")
            continue

        for lv in u["levels"]:
            for field in ("health", "attack", "speed", "cost"):
                if field not in lv:
                    fail(f"units/'{uid}' level {lv.get('level')}: missing {field}")
            for res, qty in (lv.get("cost") or {}).items():
                if res not in resource_ids:
                    fail(f"units/'{uid}' level {lv.get('level')}: unknown resource '{res}'")
    return seen


def validate_heroes(data, resource_ids, art_names):
    if data is None:
        return set()
    seen = set()
    for h in data.get("heroes", []):
        hid = h.get("id")
        if not hid:
            fail("heroes: entry missing id")
            continue
        if hid in seen:
            fail(f"heroes: duplicate id '{hid}'")
        seen.add(hid)

        check_image(h.get("image"), f"heroes/'{hid}'", art_names)

        if "levels" not in h or not h["levels"]:
            fail(f"heroes: '{hid}' has no levels")
            continue
        for lv in h["levels"]:
            for field in ("health", "attack", "speed", "cost"):
                if field not in lv:
                    fail(f"heroes/'{hid}' level {lv.get('level')}: missing {field}")
            for res in (lv.get("cost") or {}):
                if res not in resource_ids:
                    fail(f"heroes/'{hid}' level {lv.get('level')}: unknown resource '{res}'")
    return seen


def validate_stages(data, unit_ids, resource_ids):
    if data is None:
        return
    seen = set()
    prev_diff = 0
    for s in data.get("stages", []):
        sid = s.get("id")
        if not sid:
            fail("stages: entry missing id")
            continue
        if sid in seen:
            fail(f"stages: duplicate id '{sid}'")
        seen.add(sid)

        diff = s.get("difficulty")
        if diff is None:
            fail(f"stages/'{sid}': missing difficulty")
        elif diff <= prev_diff:
            fail(f"stages/'{sid}': difficulty {diff} not increasing after {prev_diff}")
        else:
            prev_diff = diff

        for enemy in s.get("enemies", []):
            uid = enemy.get("unitId")
            if uid not in unit_ids:
                fail(f"stages/'{sid}': unknown enemy unit '{uid}'")
            if not isinstance(enemy.get("count"), int) or enemy.get("count", 0) < 1:
                fail(f"stages/'{sid}': enemy {uid} count must be >= 1")

        for res in s.get("rewards", {}):
            if res not in resource_ids:
                fail(f"stages/'{sid}': rewards use unknown resource '{res}'")



MISSION_KINDS = {"buildings_built", "kingdom_level", "units_trained", "heroes_recruited", "crystal_earned", "stages_won", "stone_and_wood_dense"}

def validate_objectives(data, kind_file, resource_ids, achievements=False):
    """Validate missions/achievements entries."""
    if data is None:
        return
    seen = set()
    for item in data.get("missions" if not achievements else "achievements", []):
        iid = item.get("id")
        if not iid:
            fail(f"{kind_file}: entry missing id")
            continue
        if iid in seen:
            fail(f"{kind_file}: duplicate id '{iid}'")
        seen.add(iid)

        kind = item.get("kind")
        if kind not in MISSION_KINDS:
            fail(f"{kind_file}/'{iid}': unknown kind '{kind}'")
        threshold = item.get("threshold")
        if not isinstance(threshold, int) or threshold <= 0:
            fail(f"{kind_file}/'{iid}': threshold must be a positive int")
        reward = item.get("reward")
        if not isinstance(reward, dict):
            fail(f"{kind_file}/'{iid}': missing reward dict")
            continue
        for res, qty in reward.items():
            if res not in resource_ids:
                fail(f"{kind_file}/'{iid}': reward uses unknown resource '{res}'")
            if not isinstance(qty, (int, float)) or qty < 0:
                fail(f"{kind_file}/'{iid}': negative reward {res}={qty}")
        if not isinstance(reward.get("gold", 0) + reward.get("wood", 0) + reward.get("stone", 0) + reward.get("crystal", 0), (int, float)) or (reward.get("gold", 0) + reward.get("wood", 0) + reward.get("stone", 0) + reward.get("crystal", 0)) <= 0:
            fail(f"{kind_file}/'{iid}': reward has no positive value")
        for field in ("nameFa", "nameEn"):
            if not item.get(field):
                fail(f"{kind_file}/'{iid}': missing {field}")

def validate_economy(data, resource_ids):
    if data is None:
        return
    economy = data.get("economy", {})

    caps = economy.get("storageCaps", {})
    starts = economy.get("startingResources", {})
    for rid in resource_ids:
        if rid not in caps:
            fail(f"economy: missing storage cap for '{rid}'")
        if rid not in starts:
            fail(f"economy: missing starting amount for '{rid}'")
    tick = economy.get("productionTickSec")
    if not isinstance(tick, int) or tick <= 0:
        fail("economy: invalid productionTickSec")
    max_off = economy.get("maxOfflineSec")
    if not isinstance(max_off, int) or max_off <= 0:
        fail("economy: invalid maxOfflineSec")


def main():
    art_names = collect_art_names()
    print(f"Art assets found: {len(art_names)}")

    resources_data = load_json("resources.json")
    resource_ids = validate_resources(resources_data.get("resources", []) if resources_data else [])
    print(f"Resources: {len(resource_ids)}")

    validate_buildings(load_json("buildings.json"), resource_ids, art_names)
    units_data = load_json("units.json")
    unit_ids = validate_units(units_data, resource_ids, art_names)
    heroes_data = load_json("heroes.json")
    hero_ids = validate_heroes(heroes_data, resource_ids, art_names)
    stages_data = load_json("stages.json")
    validate_stages(stages_data, unit_ids, resource_ids)
    economy_data = load_json("economy.json")
    validate_economy(economy_data, resource_ids)
    validate_objectives(load_json("missions.json"), "missions", resource_ids)
    validate_objectives(load_json("achievements.json"), "achievements", resource_ids, achievements=True)

    print(f"Buildings: {len(load_json('buildings.json').get('buildings', []))}")
    print(f"Units: {len(unit_ids)}")
    print(f"Heroes: {len(hero_ids)}")
    print(f"Stages: {len(stages_data.get('stages', []))}")

    if failures:
        print("\nFAIL")
        for f in failures:
            print(f"  - {f}")
        return 1

    print("\nPASS — game content validates.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
