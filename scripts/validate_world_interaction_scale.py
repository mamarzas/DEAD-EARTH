#!/usr/bin/env python3
"""Static checks for physical world scale, prop envelopes and contextual placement."""
from __future__ import annotations
import json
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CATALOG = ROOT / "Assets/Resources/Campaign/LootPlacementCatalog.json"
STANDARD = ROOT / "Documentation/Production/REAL_SCALE_AND_INTERACTION_STANDARD_FA.md"

def require(ok: bool, message: str) -> None:
    if not ok:
        raise ValueError(message)

def main() -> int:
    data = json.loads(CATALOG.read_text(encoding="utf-8"))
    require(data.get("schemaVersion") == 1, "Unsupported loot catalogue schema.")
    props = {p["id"]: p for p in data.get("worldProps", [])}
    require(len(props) == len(data.get("worldProps", [])), "Duplicate world prop archetype ID.")
    expected = {
        "radio-tabletop": (0.28, 0.18, 0.16),
        "radio-handheld": (0.19, 0.08, 0.04),
        "tool-crate-small": (0.42, 0.24, 0.28),
        "supply-crate-medium": (0.60, 0.35, 0.40),
        "ammo-chest-heavy": (0.80, 0.45, 0.55),
    }
    for key, dims in expected.items():
        require(key in props, f"Missing physical archetype: {key}")
        actual = props[key]["dimensionsM"]
        require(len(actual) == 3 and all(isinstance(v, (int, float)) and 0 < v <= 2 for v in actual),
                f"Invalid metre dimensions for {key}: {actual}")
        require(all(abs(a-b) < 1e-6 for a, b in zip(actual, dims)),
                f"Unexpected dimensions for {key}: {actual}")
        require(bool(props[key].get("placementRules")), f"No contextual placement rules for {key}")
        require(bool(props[key].get("collider")), f"No collider envelope guidance for {key}")

    archetypes = {x["itemId"]: x for x in data.get("itemArchetypes", [])}
    require(len(archetypes) == len(data.get("itemArchetypes", [])), "Duplicate item archetype.")
    for item_id, item in archetypes.items():
        dims = item.get("dimensionsM", [])
        require(len(dims) == 3 and all(isinstance(v, (int, float)) and 0 < v <= 1.5 for v in dims),
                f"Invalid item dimensions in metres: {item_id}")
    ids = set()
    for mission in data.get("missions", []):
        local = []
        for pickup in mission.get("placements", []):
            pid = pickup["pickupId"]
            require(pid not in ids, f"Duplicate stable pickup ID: {pid}")
            ids.add(pid)
            require(pickup["itemId"] in archetypes, f"Unknown item archetype: {pickup['itemId']}")
            require(all(isinstance(pickup.get(k), (int, float)) for k in ("x", "z", "yaw")),
                    f"Missing coordinates: {pid}")
            dims = pickup.get("containerDimensionsM", [])
            require(len(dims) == 3 and all(isinstance(v, (int, float)) and 0 < v <= 1.5 for v in dims),
                    f"Invalid placement envelope: {pid}")
            local.append(pickup)
        for i, a in enumerate(local):
            for b in local[i+1:]:
                distance = math.hypot(a["x"]-b["x"], a["z"]-b["z"])
                require(distance >= data["placementRules"]["minLootSpacingM"],
                        f"Loot spacing below minimum: {a['pickupId']} / {b['pickupId']} ({distance:.2f}m)")
    require(STANDARD.is_file(), "Missing world scale / interaction production standard.")

    # Screen-space projection sanity check for a 1080x1920, 60-degree vertical FOV camera.
    focal_pixels = 1920 / (2 * math.tan(math.radians(60) / 2))
    projected = 0.34 * focal_pixels / 2
    require(282 <= projected <= 284, f"Projection reference regression: {projected:.2f}px")
    require(len(ids) >= 6, "Expected at least six stable authored loot placements.")
    print(f"World scale: {len(expected)} measured prop envelopes and {len(archetypes)} pickup archetypes validated.")
    print(f"Contextual loot: {len(ids)} stable placements; screen projection reference {projected:.1f}px at 2m.")
    return 0

if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (ValueError, KeyError, TypeError, json.JSONDecodeError) as exc:
        print(f"WORLD SCALE VALIDATION FAILED: {exc}", file=sys.stderr)
        raise SystemExit(1)
