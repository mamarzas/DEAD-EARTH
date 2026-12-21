#!/usr/bin/env python3
"""Cross-check authored Chapter 01 data before Unity import.

This is a deterministic content-data audit, not a Unity import, visual review,
or runtime validation. It intentionally validates relationships between the
source JSON files rather than guessing what a playable scene contains.
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path
from typing import Any


def _unique_object(pairs: list[tuple[str, Any]]) -> dict[str, Any]:
    result: dict[str, Any] = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"duplicate JSON key: {key}")
        result[key] = value
    return result


def _reject_constant(value: str) -> None:
    raise ValueError(f"non-standard numeric constant: {value}")


def _load_json(path: Path, errors: list[str]) -> Any:
    if not path.is_file():
        errors.append(f"missing content file: {path.as_posix()}")
        return None
    try:
        return json.loads(
            path.read_text(encoding="utf-8"),
            object_pairs_hook=_unique_object,
            parse_constant=_reject_constant,
        )
    except (OSError, UnicodeError, json.JSONDecodeError, ValueError) as exc:
        errors.append(f"invalid JSON in {path.as_posix()}: {exc}")
        return None


def _list(data: Any, key: str, label: str, errors: list[str]) -> list[dict[str, Any]]:
    value = data.get(key) if isinstance(data, dict) else None
    if not isinstance(value, list):
        errors.append(f"{label}.{key} must be an array")
        return []
    result = []
    for index, item in enumerate(value):
        if not isinstance(item, dict):
            errors.append(f"{label}.{key}[{index}] must be an object")
        else:
            result.append(item)
    return result


def _unique_ids(items: list[dict[str, Any]], label: str, errors: list[str]) -> set[str]:
    seen: set[str] = set()
    for index, item in enumerate(items):
        value = item.get("id")
        if not isinstance(value, str) or not value.strip():
            errors.append(f"{label}[{index}] has no non-empty string id")
            continue
        if value in seen:
            errors.append(f"{label} contains duplicate id: {value}")
        seen.add(value)
    return seen


def _required_text(item: dict[str, Any], fields: tuple[str, ...], label: str,
                   errors: list[str]) -> None:
    for field in fields:
        value = item.get(field)
        if not isinstance(value, str) or not value.strip():
            errors.append(f"{label}.{field} must be a non-empty string")


def _finite_number(item: dict[str, Any], field: str, label: str,
                   errors: list[str], *, positive: bool = False) -> None:
    value = item.get(field)
    if isinstance(value, bool) or not isinstance(value, (int, float)) or not math.isfinite(value):
        errors.append(f"{label}.{field} must be a finite number")
    elif positive and value <= 0:
        errors.append(f"{label}.{field} must be greater than zero")


def build_report(root: Path) -> dict[str, Any]:
    root = Path(root).resolve()
    resources = root / "Assets" / "Resources"
    errors: list[str] = []
    landing = _load_json(resources / "Landing.json", errors)
    profiles_data = _load_json(resources / "EnemyProfiles" / "Chapter01.json", errors)
    comms_data = _load_json(resources / "Comms.json", errors)

    targets = _list(landing, "targets", "Landing", errors)
    enemies = _list(landing, "enemies", "Landing", errors)
    props = _list(landing, "props", "Landing", errors)
    missions = _list(landing, "missions", "Landing", errors)
    choices = _list(landing, "choices", "Landing", errors)
    profiles = _list(profiles_data, "profiles", "EnemyProfiles.Chapter01", errors)
    comms = _list(comms_data, "lines", "Comms", errors)

    target_ids = _unique_ids(targets, "Landing.targets", errors)
    enemy_ids = _unique_ids(enemies, "Landing.enemies", errors)
    mission_ids = _unique_ids(missions, "Landing.missions", errors)
    choice_ids = _unique_ids(choices, "Landing.choices", errors)
    profile_ids = _unique_ids(profiles, "EnemyProfiles.Chapter01.profiles", errors)
    comms_ids = _unique_ids(comms, "Comms.lines", errors)

    for index, item in enumerate(targets):
        label = f"Landing.targets[{index}]"
        _required_text(item, ("model", "en", "fa", "action", "command"), label, errors)

    for index, enemy in enumerate(enemies):
        label = f"Landing.enemies[{index}]"
        _required_text(enemy, ("model",), label, errors)
        if "id" in enemy and isinstance(enemy.get("id"), str) and enemy["id"] not in profile_ids:
            errors.append(f"{label}.id has no matching enemy profile: {enemy['id']}")

    for index, profile in enumerate(profiles):
        label = f"EnemyProfiles.Chapter01.profiles[{index}]"
        _required_text(
            profile,
            ("callSign", "displayNameEn", "displayNameFa", "biographyEn",
             "biographyFa", "taskEn", "taskFa", "portraitResource",
             "suspiciousEn", "suspiciousFa", "contactEn", "contactFa",
             "woundedEn", "woundedFa", "lostEn", "lostFa"),
            label,
            errors,
        )
        for field in ("healthScale", "damageScale", "speedScale", "sightScale",
                      "hearingScale", "attackIntervalScale", "spreadScale"):
            _finite_number(profile, field, label, errors, positive=True)
        for field in ("coverBias", "flankBias", "advanceBias", "retreatBias"):
            _finite_number(profile, field, label, errors)

    if enemy_ids != profile_ids:
        missing = sorted(enemy_ids - profile_ids)
        orphaned = sorted(profile_ids - enemy_ids)
        if missing:
            errors.append("enemy spawns missing profiles: " + ", ".join(missing))
        if orphaned:
            errors.append("orphan enemy profiles not used by Landing.json: " + ", ".join(orphaned))

    for index, line in enumerate(comms):
        label = f"Comms.lines[{index}]"
        _required_text(line, ("mission", "speaker", "name", "en", "fa"), label, errors)
        _finite_number(line, "seconds", label, errors, positive=True)

    all_objective_ids: set[str] = set()
    for index, mission in enumerate(missions):
        label = f"Landing.missions[{index}]"
        _required_text(mission, ("en", "fa", "premise", "location"), label, errors)
        chapter = mission.get("chapter")
        if isinstance(chapter, bool) or not isinstance(chapter, int) or chapter < 1:
            errors.append(f"{label}.chapter must be a positive integer")
        elif isinstance(mission.get("id"), str) and not mission["id"].startswith(f"{chapter:02d}-"):
            errors.append(f"{label}.id does not match chapter {chapter:02d}")
        objective_ids = mission.get("ids")
        if not isinstance(objective_ids, list) or not all(
            isinstance(value, str) and value.strip() for value in objective_ids
        ):
            errors.append(f"{label}.ids must be an array of non-empty strings")
        else:
            if len(objective_ids) != len(set(objective_ids)):
                errors.append(f"{label}.ids contains duplicate objective ids")
            overlap = all_objective_ids.intersection(objective_ids)
            if overlap:
                errors.append(f"{label}.ids repeats objective ids from another mission: " + ", ".join(sorted(overlap)))
            all_objective_ids.update(objective_ids)

    # The first three missions are the only Chapter 01 objectives currently
    # represented by the shipped Landing target table.
    chapter_one = [m for m in missions if m.get("chapter") == 1]
    chapter_one_objectives = {
        objective for mission in chapter_one
        for objective in mission.get("ids", [])
        if isinstance(objective, str)
    }
    if chapter_one_objectives != target_ids:
        missing_targets = sorted(chapter_one_objectives - target_ids)
        unreferenced_targets = sorted(target_ids - chapter_one_objectives)
        if missing_targets:
            errors.append("Chapter 01 mission objectives missing world targets: " + ", ".join(missing_targets))
        if unreferenced_targets:
            errors.append("world targets not referenced by Chapter 01 missions: " + ", ".join(unreferenced_targets))

    for index, choice in enumerate(choices):
        label = f"Landing.choices[{index}]"
        _required_text(choice, ("question", "a", "b"), label, errors)

    for index, prop in enumerate(props):
        label = f"Landing.props[{index}]"
        _required_text(prop, ("kind",), label, errors)
        for field in ("x", "y", "z", "a", "r", "h"):
            _finite_number(prop, field, label, errors)
        _finite_number(prop, "s", label, errors, positive=True)

    model_names = {
        str(item.get("model", "")).strip()
        for item in targets + enemies
        if str(item.get("model", "")).strip()
    }
    model_names.update(
        str(item.get("kind", "")).strip()
        for item in props
        if str(item.get("kind", "")).strip()
    )
    model_names.update(
        str(item.get("portraitResource", "")).strip()
        for item in profiles
        if str(item.get("portraitResource", "")).strip()
    )
    missing_models = sorted(
        name for name in model_names
        if not (resources / "Models" / f"{name}.bytes").is_file()
        or not (resources / "Models" / f"{name}.bytes.meta").is_file()
    )
    if missing_models:
        errors.append("content references missing model payload/meta: " + ", ".join(missing_models))

    return {
        "project": "DEAD-EARTH",
        "target_count": len(targets),
        "enemy_spawn_count": len(enemies),
        "enemy_profile_count": len(profiles),
        "prop_count": len(props),
        "mission_count": len(missions),
        "choice_count": len(choices),
        "comms_line_count": len(comms),
        "unique_enemy_profile_ids": len(profile_ids),
        "missing_models": missing_models,
        "errors": errors,
        "passed": not errors,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1])
    args = parser.parse_args()
    report = build_report(args.root)
    print(json.dumps(report, ensure_ascii=False, indent=2))
    if report["errors"]:
        print("DEAD-EARTH content validation FAILED:")
        for error in report["errors"]:
            print(f" - {error}")
        return 1
    print("DEAD-EARTH authored content validation PASSED (static checks only).")
    return 0


if __name__ == "__main__":
    sys.exit(main())
