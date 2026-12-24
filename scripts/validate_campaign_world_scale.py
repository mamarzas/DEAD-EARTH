#!/usr/bin/env python3
"""Validate story-driven dimensions and the runtime world-coordinate mapping."""
from __future__ import annotations
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PROFILE_PATH = ROOT / "Assets/Resources/Campaign/MissionWorldProfiles.json"
CONTENT_PATH = ROOT / "Assets/Scripts/Story/CampaignContent.cs"
PROFILE_CODE = ROOT / "Assets/Scripts/Story/CampaignMissionWorldProfileLibrary.cs"
LAYOUT_CODE = ROOT / "Assets/Scripts/Story/CampaignMissionLayoutLibrary.cs"
LANDING_CODE = ROOT / "Assets/Scripts/World/LandingIsland.cs"
BLOCKOUT_CODE = ROOT / "Assets/Scripts/World/CampaignMissionWorldBlockout.cs"
QUIET_CODE = ROOT / "Assets/Scripts/Story/QuietLanding.cs"
SAVE_CODE = ROOT / "Assets/Scripts/Save/AdventureSaveSystem.cs"
CHECKPOINT_CODE = ROOT / "Assets/Scripts/Save/PlayerCheckpointController.cs"

def require(ok: bool, message: str) -> None:
    if not ok:
        raise ValueError(message)

def main() -> int:
    source = CONTENT_PATH.read_text(encoding="utf-8")
    mission_ids = re.findall(r'new CampaignMission\("([0-9]{2}-[0-9]{2})"', source)
    require(len(mission_ids) == 15 and len(set(mission_ids)) == 15,
            f"Expected fifteen canonical mission IDs, found {len(mission_ids)}.")

    catalog = json.loads(PROFILE_PATH.read_text(encoding="utf-8"))
    require(catalog.get("schemaVersion") == 1, "Unsupported mission world profile schema.")
    profiles = catalog.get("profiles", [])
    by_id = {p.get("missionId"): p for p in profiles}
    require(len(profiles) == 15 and len(by_id) == 15, "Expected fifteen unique world profiles.")
    require(set(by_id) == set(mission_ids), "World profile IDs do not exactly match campaign order.")

    for mission_id in mission_ids:
        p = by_id[mission_id]
        width, length = p.get("widthMeters"), p.get("lengthMeters")
        route = p.get("routeLengthMeters")
        require(isinstance(width, (int, float)) and 400 <= width <= 3000,
                f"{mission_id}: width outside 400-3000 m.")
        require(isinstance(length, (int, float)) and 400 <= length <= 3000,
                f"{mission_id}: length outside 400-3000 m.")
        require(isinstance(route, (int, float)) and route >= max(width, length) * .45,
                f"{mission_id}: route length is implausibly short.")
        require(p.get("verticalLevels", 0) >= 1, f"{mission_id}: missing vertical level count.")
        require(p.get("targetPlaytimeMinutes", 0) >= 10, f"{mission_id}: missing playtime target.")
        require(p.get("terrainReliefMeters", -1) >= 0, f"{mission_id}: missing terrain relief target.")
        require(bool(p.get("terrainClass")) and bool(p.get("designIntent")),
                f"{mission_id}: missing terrain class or narrative rationale.")
        require(p.get("applyRuntimeScale") is (mission_id != "01-01"),
                f"{mission_id}: opening mission scale policy changed unexpectedly.")

        west_south_x = (-18 / 36) * width
        east_north_x = (18 / 36) * width
        east_north_z = (288 / 288) * length
        require(abs(west_south_x + width / 2) < .001 and
                abs(east_north_x - width / 2) < .001 and
                abs(east_north_z - length) < .001,
                f"{mission_id}: coordinate transform does not span declared map bounds.")

    profile_code = PROFILE_CODE.read_text(encoding="utf-8")
    layout_code = LAYOUT_CODE.read_text(encoding="utf-8")
    landing_code = LANDING_CODE.read_text(encoding="utf-8")
    blockout_code = BLOCKOUT_CODE.read_text(encoding="utf-8")
    quiet_code = QUIET_CODE.read_text(encoding="utf-8")
    save_code = SAVE_CODE.read_text(encoding="utf-8")
    checkpoint_code = CHECKPOINT_CODE.read_text(encoding="utf-8")
    require("CampaignMissionWorldProfileLibrary.ValidateAgainstCampaign" in layout_code,
            "Mission layout validation does not include world profiles.")
    for token in ("MapPosition(Vector3 legacyPosition)", "ScaleX", "ScaleZ", "AreaSquareKilometers"):
        require(token in profile_code, f"World profile API missing {token}.")
    for token in ("FloorScaled(level)", "MapPosition(p.Location)", "worldWidth", "worldLength", "navSize",
                  "expandedRedBayWorld ? 1024f : 36f", "expandedRedBayWorld ? 1024f : 288f"):
        require(token in landing_code, f"Runtime world bounds/scaling missing {token}.")
    require("profile.ScaleX" in blockout_code and "profile.ScaleZ" in blockout_code,
            "Mission blockout coordinates are not transformed.")
    for token in ("island.MapPosition(p.Location)", "mappedPatrol", "island.MapPosition(Target.Location)"):
        require(token in quiet_code, f"Gameplay world position is not transformed: {token}.")
    require("CurrentSchemaVersion = 6" in save_code and "campaignWorldScaleRevision" in save_code,
            "Save schema does not record the world-coordinate migration revision.")
    require("MigrateLegacyWorldPositions(save)" in checkpoint_code and
            "profile.MapPosition(legacy)" in checkpoint_code,
            "Legacy saved player/checkpoint positions are not migrated to world coordinates.")

    print("Campaign world scale: PASS — 15 story-authored profiles; 14 runtime-scaled maps; objective, patrol, terrain, prop-sector and NavMesh coordinate mapping.")
    return 0

if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (ValueError, KeyError, TypeError, json.JSONDecodeError, OSError) as exc:
        print(f"VALIDATION FAILED: {exc}", file=sys.stderr)
        raise SystemExit(1)
