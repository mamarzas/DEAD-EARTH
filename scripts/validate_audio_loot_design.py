#!/usr/bin/env python3
"""Validate the canonical audio manifest and loot authoring catalogue."""
from __future__ import annotations
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
AUDIO = ROOT / "Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json"
LOOT = ROOT / "Assets/Resources/Campaign/LootPlacementCatalog.json"
VALID_BUSES = {
    "MASTER", "DIALOGUE", "RADIO", "PLAYER_BODY", "PLAYER_FOLEY", "FOOTSTEPS",
    "WATER", "WEATHER", "NATURE", "ENEMY", "WEAPONS", "IMPACTS",
    "INTERACTION", "MACHINERY", "ECHO_TRACE", "MUSIC", "UI",
}

def require(condition: bool, message: str) -> None:
    if not condition:
        raise ValueError(message)

def load(path: Path):
    require(path.is_file(), f"Missing required file: {path.relative_to(ROOT)}")
    return json.loads(path.read_text(encoding="utf-8"))

def main() -> int:
    manifest = load(AUDIO)
    require(manifest.get("version") == 1, "Unsupported audio manifest version.")
    require(manifest.get("sampleRate") == 48000, "Audio delivery sample rate must be 48 kHz.")
    ids = set()
    for entry in manifest.get("entries", []):
        key = entry.get("id", "")
        require(key and key not in ids, f"Missing or duplicate audio ID: {key}")
        ids.add(key)
        require(entry.get("bus") in VALID_BUSES, f"Invalid audio bus for {key}.")
        require(bool(entry.get("resourcesPath")), f"Missing Resources path for {key}.")
        require(entry.get("minDistance", 0) >= 0, f"Negative min distance for {key}.")
        require(entry.get("maxDistance", 0) >= entry.get("minDistance", 0),
                f"Invalid distance range for {key}.")
        asset = ROOT / "Assets/Resources" / (entry["resourcesPath"] + ".ogg")
        require(asset.is_file(), f"Audio asset missing for {key}: {asset.relative_to(ROOT)}")
    require(len(ids) >= 50, "Audio manifest unexpectedly contains too few entries.")

    loot = load(LOOT)
    require(loot.get("schemaVersion") == 1, "Unsupported loot catalogue version.")
    archetypes = {x["itemId"]: x for x in loot.get("itemArchetypes", [])}
    require(len(archetypes) == len(loot.get("itemArchetypes", [])), "Duplicate loot archetype.")
    pickup_ids = set()
    mission_ids = set()
    for mission in loot.get("missions", []):
        mission_id = mission["missionId"]
        require(mission_id not in mission_ids, f"Duplicate loot mission: {mission_id}")
        mission_ids.add(mission_id)
        for pickup in mission.get("placements", []):
            pid = pickup["pickupId"]
            require(pid not in pickup_ids, f"Duplicate stable pickup ID: {pid}")
            pickup_ids.add(pid)
            require(pickup["itemId"] in archetypes, f"Unknown item archetype: {pickup['itemId']}")
            dims = pickup.get("containerDimensionsM", [])
            require(len(dims) == 3 and all(isinstance(v, (int, float)) and v > 0 for v in dims),
                    f"Invalid container dimensions: {pid}")
            require(all(isinstance(pickup.get(k), (int, float)) for k in ("x", "z", "yaw")),
                    f"Missing placement coordinates: {pid}")
            require(bool(pickup.get("animation")), f"Missing pickup animation family: {pid}")
    require(len(mission_ids) >= 2 and len(pickup_ids) >= 6,
            "Loot catalogue is incomplete for the authored Chapter 01 layouts.")
    print(f"Audio manifest: {len(ids)} unique IDs mapped to existing OGG assets.")
    print(f"Loot catalogue: {len(mission_ids)} missions, {len(pickup_ids)} stable placements, {len(archetypes)} archetypes.")
    return 0

if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (ValueError, KeyError, TypeError, json.JSONDecodeError) as exc:
        print(f"VALIDATION FAILED: {exc}", file=sys.stderr)
        raise SystemExit(1)
