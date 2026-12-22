#!/usr/bin/env python3
"""Validate the campaign director manifest against Unity mission and dialogue IDs.

This is a repository-level content contract. It does not claim that a scene,
animation, voice recording, or Android build has been validated.
"""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path
from typing import Any


def _load_json(path: Path) -> Any:
    try:
        return json.loads(path.read_text(encoding="utf-8"))
    except (OSError, UnicodeError, json.JSONDecodeError) as exc:
        raise ValueError(f"{path.as_posix()}: {exc}") from exc


def build_report(root: Path) -> dict[str, Any]:
    root = Path(root).resolve()
    manifest_path = root / "Assets/Resources/Campaign/DirectorScripts.json"
    comms_path = root / "Assets/Resources/Comms.json"
    campaign_path = root / "Assets/Scripts/Story/CampaignContent.cs"

    manifest = _load_json(manifest_path)
    comms = _load_json(comms_path)
    campaign_source = campaign_path.read_text(encoding="utf-8")

    errors: list[str] = []
    if not isinstance(manifest, dict) or manifest.get("schemaVersion") != 1:
        errors.append("DirectorScripts.json must use schemaVersion 1")
    if not isinstance(comms, dict) or not isinstance(comms.get("lines"), list):
        errors.append("Comms.json must contain a lines array")

    mission_pattern = re.compile(
        r'new CampaignMission\("([^"]+)",\s*(\d+),.*?new\[\]\{([^}]*)\}',
        re.DOTALL,
    )
    mission_matches = mission_pattern.findall(campaign_source)
    canonical_missions: dict[str, dict[str, Any]] = {}
    all_objectives: set[str] = set()
    for mission_id, chapter_text, objective_text in mission_matches:
        if mission_id in canonical_missions:
            errors.append(f"duplicate CampaignContent mission ID: {mission_id}")
            continue
        objectives = re.findall(r'"([^"]+)"', objective_text)
        for objective_id in objectives:
            if objective_id in all_objectives:
                errors.append(f"duplicate canonical objective ID: {objective_id}")
            all_objectives.add(objective_id)
        canonical_missions[mission_id] = {
            "chapter": int(chapter_text),
            "objectives": objectives,
        }

    dialogue_pattern = re.compile(r'new CampaignDialogueBeat\("([^"]+)",\s*"([^"]+)"')
    canonical_dialogues: dict[str, str] = {}
    for dialogue_id, mission_id in dialogue_pattern.findall(campaign_source):
        if dialogue_id in canonical_dialogues:
            errors.append(f"duplicate CampaignContent dialogue ID: {dialogue_id}")
        canonical_dialogues[dialogue_id] = mission_id

    comms_by_id: dict[str, dict[str, Any]] = {}
    for item in comms.get("lines", []) if isinstance(comms, dict) else []:
        if not isinstance(item, dict):
            errors.append("Comms.lines contains a non-object entry")
            continue
        line_id = item.get("id")
        if not isinstance(line_id, str) or not line_id:
            errors.append("Comms line has no stable ID")
            continue
        if line_id in comms_by_id:
            errors.append(f"duplicate Comms ID: {line_id}")
        comms_by_id[line_id] = item

    scripts = manifest.get("missions", []) if isinstance(manifest, dict) else []
    script_by_id: dict[str, dict[str, Any]] = {}
    objective_cue_count = 0
    for script in scripts:
        if not isinstance(script, dict):
            errors.append("DirectorScripts.missions contains a non-object")
            continue
        mission_id = script.get("missionId")
        if not isinstance(mission_id, str) or not mission_id:
            errors.append("mission script has no missionId")
            continue
        if mission_id in script_by_id:
            errors.append(f"duplicate director mission script: {mission_id}")
        script_by_id[mission_id] = script

        canonical = canonical_missions.get(mission_id)
        if canonical is None:
            errors.append(f"director script references unknown mission: {mission_id}")
            continue
        if script.get("chapter") != canonical["chapter"]:
            errors.append(f"chapter mismatch for {mission_id}")
        if not script.get("debriefEn") or not script.get("debriefFa"):
            errors.append(f"bilingual debrief missing for {mission_id}")

        seen_objectives: set[str] = set()
        for cue in script.get("objectiveBeats", []) or []:
            if not isinstance(cue, dict):
                errors.append(f"{mission_id} has a malformed objective cue")
                continue
            objective_id = cue.get("objectiveId")
            if objective_id not in canonical["objectives"]:
                errors.append(f"{mission_id} cue references unknown objective {objective_id}")
            if objective_id in seen_objectives:
                errors.append(f"{mission_id} has duplicate cue for {objective_id}")
            seen_objectives.add(objective_id)
            objective_cue_count += 1
            ids = cue.get("dialogueBeatIds", [])
            if not isinstance(ids, list) or not ids:
                errors.append(f"{mission_id}/{objective_id} has no dialogue IDs")
                continue
            for dialogue_id in ids:
                if canonical_dialogues.get(dialogue_id) != mission_id:
                    errors.append(f"{mission_id}/{objective_id} references missing/mismatched dialogue {dialogue_id}")

        if canonical["chapter"] > 1:
            missing = set(canonical["objectives"]) - seen_objectives
            extra = seen_objectives - set(canonical["objectives"])
            if missing:
                errors.append(f"{mission_id} has objectives without narrative cues: {sorted(missing)}")
            if extra:
                errors.append(f"{mission_id} has cues for unknown objectives: {sorted(extra)}")

    if set(script_by_id) != set(canonical_missions):
        errors.append("director mission set does not exactly match the canonical 15-mission catalog")

    ending_ids = {item.get("endingId"): item for item in manifest.get("endings", []) if isinstance(item, dict)}
    expected_endings = {"ending.truth", "ending.sacrifice", "ending.escape"}
    if set(ending_ids) != expected_endings:
        errors.append("director manifest must contain exactly the three canonical endings")
    for ending_id, ending in ending_ids.items():
        if not ending.get("titleEn") or not ending.get("titleFa") or not ending.get("epilogueEn") or not ending.get("epilogueFa"):
            errors.append(f"ending {ending_id} is missing bilingual title/epilogue")
        for dialogue_id in ending.get("dialogueBeatIds", []) or []:
            if canonical_dialogues.get(dialogue_id) != "05-03":
                errors.append(f"ending {ending_id} references missing/mismatched dialogue {dialogue_id}")

    catalog = manifest.get("dialogueCatalog", []) if isinstance(manifest, dict) else []
    catalog_ids: set[str] = set()
    caption_only_count = 0
    for cue in catalog:
        if not isinstance(cue, dict):
            errors.append("dialogueCatalog contains a non-object")
            continue
        dialogue_id = cue.get("id")
        mission_id = cue.get("missionId")
        if not isinstance(dialogue_id, str) or not dialogue_id:
            errors.append("dialogueCatalog entry has no ID")
            continue
        if dialogue_id in catalog_ids:
            errors.append(f"duplicate dialogueCatalog ID: {dialogue_id}")
        catalog_ids.add(dialogue_id)
        if canonical_dialogues.get(dialogue_id) != mission_id:
            errors.append(f"dialogueCatalog has no matching CampaignContent entry: {dialogue_id}")
        line = comms_by_id.get(dialogue_id)
        if line is None:
            errors.append(f"dialogue missing from Comms.json: {dialogue_id}")
            continue
        if line.get("mission") != mission_id:
            errors.append(f"Comms mission mismatch for {dialogue_id}")
        if not line.get("en") or not line.get("fa"):
            errors.append(f"bilingual Comms text missing for {dialogue_id}")
        if not isinstance(line.get("seconds"), (int, float)) or line["seconds"] <= 0:
            errors.append(f"invalid subtitle duration for {dialogue_id}")
        if cue.get("captionOnly") is True:
            caption_only_count += 1
            if line.get("captionOnly") is not True:
                errors.append(f"caption-only flag missing in Comms.json: {dialogue_id}")

    if len(catalog_ids) != 42:
        errors.append(f"expected 42 director dialogue registrations, found {len(catalog_ids)}")

    return {
        "passed": not errors,
        "errors": errors,
        "mission_count": len(canonical_missions),
        "objective_count": len(all_objectives),
        "objective_cue_count": objective_cue_count,
        "dialogue_count": len(catalog_ids),
        "caption_only_count": caption_only_count,
        "ending_count": len(ending_ids),
    }


def main() -> int:
    root = Path(__file__).resolve().parents[1]
    report = build_report(root)
    if report["passed"]:
        print(
            "Campaign director scripts: PASS — "
            f"{report['mission_count']} missions, {report['objective_count']} objectives, "
            f"{report['objective_cue_count']} later-chapter objective cues, "
            f"{report['dialogue_count']} bilingual/caption dialogue entries, "
            f"{report['ending_count']} endings."
        )
        return 0
    for error in report["errors"]:
        print("ERROR:", error, file=sys.stderr)
    return 1


if __name__ == "__main__":
    raise SystemExit(main())
