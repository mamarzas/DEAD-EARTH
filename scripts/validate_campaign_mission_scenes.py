#!/usr/bin/env python3
"""Static contract validation for the fifteen authored DEAD-EARTH mission scenes."""
from __future__ import annotations
import json
import re
import sys
from pathlib import Path
from typing import Any

MISSION_LINE = re.compile(r'new CampaignMission\("(?P<id>\d{2}-\d{2})".*?new\[\]\s*\{(?P<objectives>[^}]*)\}')
OBJECTIVE_ID = re.compile(r'"([^"]+)"')
SCENE_GUID = re.compile(r"^guid: ([0-9a-f]{32})$", re.MULTILINE)
QUIET_LANDING_GUID = "aa7c77e7322753c08f4322eff003cd19"


def repository_root() -> Path:
    return Path(__file__).resolve().parents[1]


def canonical_missions(root: Path) -> list[dict[str, Any]]:
    source = (root / "Assets/Scripts/Story/CampaignContent.cs").read_text(encoding="utf-8")
    missions = []
    for line in source.splitlines():
        match = MISSION_LINE.search(line)
        if match:
            missions.append({
                "id": match.group("id"),
                "objectives": OBJECTIVE_ID.findall(match.group("objectives")),
            })
    return missions


def scene_name(mission_id: str) -> str:
    return "Chapter01" if mission_id == "01-01" else "Mission" + mission_id.replace("-", "")


def validate(root: Path) -> list[str]:
    errors: list[str] = []
    missions = canonical_missions(root)
    ids = [mission["id"] for mission in missions]
    if len(missions) != 15 or len(set(ids)) != 15:
        return [f"Expected 15 unique canonical missions, found {len(missions)}."]

    settings_path = root / "ProjectSettings/EditorBuildSettings.asset"
    if not settings_path.exists():
        return ["ProjectSettings/EditorBuildSettings.asset is missing."]
    settings = settings_path.read_text(encoding="utf-8")
    entries = re.findall(r"- enabled: (\d)\s+path: ([^\n]+)\s+guid: ([0-9a-f]{32})", settings)
    by_path = {path: (enabled, guid) for enabled, path, guid in entries}
    seen_guids: dict[str, str] = {}
    expected_scenes = set()

    for mission in missions:
        mission_id = mission["id"]
        scene_file = "Assets/Scenes/" + scene_name(mission_id) + ".unity"
        expected_scenes.add(scene_file)
        scene_path = root / scene_file
        meta_path = root / (scene_file + ".meta")
        if not scene_path.exists() or not meta_path.exists():
            errors.append(f"{mission_id}: scene or scene .meta is missing ({scene_file}).")
            continue

        meta_match = SCENE_GUID.search(meta_path.read_text(encoding="utf-8"))
        if not meta_match:
            errors.append(f"{mission_id}: scene .meta has no valid GUID.")
            continue
        guid = meta_match.group(1)
        if guid in seen_guids:
            errors.append(f"Duplicate scene GUID {guid}: {scene_file} and {seen_guids[guid]}.")
        seen_guids[guid] = scene_file

        build_entry = by_path.get(scene_file)
        if not build_entry or build_entry[0] != "1":
            errors.append(f"{mission_id}: scene is not enabled in Editor Build Settings.")
        elif build_entry[1] != guid:
            errors.append(f"{mission_id}: Build Settings GUID does not match scene .meta.")

        scene_text = scene_path.read_text(encoding="utf-8")
        if QUIET_LANDING_GUID not in scene_text:
            errors.append(f"{mission_id}: scene is missing the QuietLanding bootstrap.")
        if mission_id != "01-01" and f"MISSION {mission_id}" not in scene_text:
            errors.append(f"{mission_id}: scene root is not labelled with the canonical mission ID.")

    actual_missions = {path for path in by_path if path.startswith("Assets/Scenes/Mission") and path.endswith(".unity")}
    expected_missions = expected_scenes - {"Assets/Scenes/Chapter01.unity"}
    if actual_missions != expected_missions:
        errors.append("Build Settings mission scene set does not match the canonical catalog.")

    world_builder_path = root / "Assets/Scripts/World/CampaignMissionWorldBlockout.cs"
    if not world_builder_path.exists():
        errors.append("CampaignMissionWorldBlockout.cs is missing.")
    else:
        world_builder = world_builder_path.read_text(encoding="utf-8")
        for mission in missions[1:]:
            if f'case "{mission["id"]}"' not in world_builder:
                errors.append(f"{mission['id']}: mission-specific world blockout is missing.")

    layouts_path = root / "Assets/Resources/Campaign/MissionLayouts.json"
    if not layouts_path.exists():
        return errors + ["Campaign/MissionLayouts.json is missing."]
    try:
        catalog = json.loads(layouts_path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        return errors + [f"Mission layout JSON could not be parsed: {exc}"]

    layouts = catalog.get("layouts", [])
    layout_by_id = {item.get("missionId"): item for item in layouts if isinstance(item, dict)}
    expected_layout_ids = set(ids) - {"01-01"}
    if catalog.get("schemaVersion") != 1 or len(layouts) != 14 or set(layout_by_id) != expected_layout_ids:
        errors.append("Mission layout catalog must contain exactly the fourteen later mission IDs.")

    patrol_ids: set[str] = set()
    for mission in missions[1:]:
        mission_id = mission["id"]
        entry = layout_by_id.get(mission_id)
        if not entry:
            errors.append(f"{mission_id}: dedicated mission layout is missing.")
            continue
        data = entry.get("data") or {}
        targets = data.get("targets") or []
        props = data.get("props") or []
        enemies = data.get("enemies") or []
        target_ids = [item.get("id") for item in targets if isinstance(item, dict)]
        if target_ids != mission["objectives"]:
            errors.append(f"{mission_id}: objective IDs/order do not match CampaignContent.")
        if len(props) < 8:
            errors.append(f"{mission_id}: expected at least eight landmark props.")
        if len(enemies) < 2:
            errors.append(f"{mission_id}: expected at least two patrol routes.")

        for target in targets:
            if not isinstance(target, dict):
                errors.append(f"{mission_id}: malformed objective target.")
                continue
            x, z = target.get("x"), target.get("z")
            if not isinstance(x, (int, float)) or not isinstance(z, (int, float)) or not (-18 <= x <= 18 and 0 <= z <= 283):
                errors.append(f"{mission_id}: objective coordinate is outside the playable corridor.")
            for key in ("id", "model", "en", "fa"):
                if not target.get(key):
                    errors.append(f"{mission_id}: objective target is missing {key}.")

        for patrol in enemies:
            if not isinstance(patrol, dict):
                errors.append(f"{mission_id}: malformed patrol record.")
                continue
            patrol_id = patrol.get("id")
            if not patrol_id or patrol_id in patrol_ids:
                errors.append(f"{mission_id}: patrol ID is missing or duplicated: {patrol_id!r}.")
            patrol_ids.add(patrol_id)
            if patrol.get("model") not in {"Sentry", "Warden"}:
                errors.append(f"{mission_id}: patrol uses an unsupported actor model.")
            for key, low, high in (("x", -18, 18), ("x2", -18, 18), ("z", 0, 283), ("z2", 0, 283)):
                value = patrol.get(key)
                if not isinstance(value, (int, float)) or not low <= value <= high:
                    errors.append(f"{mission_id}: patrol coordinate {key} is invalid.")

    return errors


def main() -> int:
    errors = validate(repository_root())
    if errors:
        print("Campaign mission scene validation FAILED:")
        for error in errors:
            print(" - " + error)
        return 1
    print("Campaign mission scenes: PASS — 15 build scenes, 14 authored layouts, canonical objectives, landmarks, patrols and unique scene GUIDs.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
