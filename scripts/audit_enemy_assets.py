#!/usr/bin/env python3
"""Audit the canonical DEAD-EARTH Unity enemy-model inventory.

This is a static repository audit. It does not import models into Unity, inspect
rigs, validate animation clips, or claim that a model is production-ready.
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

MODEL_EXTENSIONS = {".fbx", ".obj", ".glb", ".gltf", ".dae", ".blend", ".3ds"}
ENEMY_TOKENS = ("enemy", "zombie", "infected", "hostile", "undead", "sentry", "warden")
MOBILE_SUFFIXES = ("mobile", "_mobile", "-mobile")
EXCLUDED_PATH_PARTS = {"weapon", "weapons"}


def _is_enemy_asset(path: Path) -> bool:
    parts = [part.casefold() for part in path.parts]
    stem = path.stem.casefold()
    return (
        any(part in {"enemy", "enemies", "zombie", "zombies", "infected"} for part in parts)
        or any(token in stem for token in ENEMY_TOKENS)
    )


def _without_mobile_suffix(name: str) -> str:
    value = name
    folded = value.casefold()
    for suffix in MOBILE_SUFFIXES:
        if folded.endswith(suffix):
            return value[: -len(suffix)]
    return value


def _root_license_files(root: Path) -> list[str]:
    names = {"license", "licence", "copying"}
    matches = []
    for child in root.iterdir():
        if child.is_file():
            stem = child.name.casefold().split(".", 1)[0]
            if stem in names:
                matches.append(child.name)
    return sorted(matches)


def build_report(root: Path, target: int = 5, archetype_target: int = 20) -> dict:
    root = Path(root).resolve()
    assets = root / "Assets"
    if not assets.is_dir():
        raise ValueError(f"Not a Unity project root: missing {assets}")

    model_files: list[Path] = []
    enemy_model_files: list[Path] = []
    for path in assets.rglob("*"):
        if not path.is_file() or path.name.endswith(".meta"):
            continue
        relative = path.relative_to(assets)
        if any(part.casefold() in EXCLUDED_PATH_PARTS for part in relative.parts):
            continue
        is_custom_payload = (
            path.suffix.casefold() == ".bytes"
            and path.parent == assets / "Resources" / "Models"
        )
        if path.suffix.casefold() in MODEL_EXTENSIONS or is_custom_payload:
            model_files.append(path)
            if _is_enemy_asset(relative):
                enemy_model_files.append(path)

    prefab_files = sorted(
        path for path in assets.rglob("*.prefab")
        if any(part.casefold() in {"enemy", "enemies"} for part in path.relative_to(assets).parts[:-1])
    )

    landing_path = assets / "Resources" / "Landing.json"
    if not landing_path.is_file():
        raise ValueError("Missing Assets/Resources/Landing.json")
    landing = json.loads(landing_path.read_text(encoding="utf-8"))
    landing_spawns = landing.get("enemies", [])
    if not isinstance(landing_spawns, list):
        raise ValueError("Landing.json 'enemies' must be a list")

    mission_counts = {"01-01": len(landing_spawns)}
    all_spawns = list(landing_spawns)
    layouts_path = assets / "Resources" / "Campaign" / "MissionLayouts.json"
    layouts_available = layouts_path.is_file()
    if layouts_available:
        layouts = json.loads(layouts_path.read_text(encoding="utf-8"))
        layout_entries = layouts.get("layouts", [])
        if not isinstance(layout_entries, list):
            raise ValueError("MissionLayouts.json 'layouts' must be a list")
        for layout in layout_entries:
            if not isinstance(layout, dict):
                continue
            mission_id = str(layout.get("missionId", ""))
            if mission_id not in {"01-02", "01-03"}:
                continue
            data = layout.get("data", {})
            enemies = data.get("enemies", []) if isinstance(data, dict) else []
            if not isinstance(enemies, list):
                raise ValueError(f"Mission {mission_id} enemy list must be a list")
            mission_counts[mission_id] = len(enemies)
            all_spawns.extend(enemies)

    runtime_keys = sorted({
        str(entry.get("model", "")).strip()
        for entry in all_spawns
        if isinstance(entry, dict) and str(entry.get("model", "")).strip()
    })

    models_dir = assets / "Resources" / "Models"
    missing_runtime_keys = []
    for key in runtime_keys:
        payload = models_dir / f"{key}.bytes"
        matching_assets = [path for path in model_files if path.stem.casefold() == key.casefold()]
        if not payload.is_file() and not matching_assets:
            missing_runtime_keys.append(key)

    spawn_ids = [
        str(entry.get("id", "")).strip()
        for entry in all_spawns if isinstance(entry, dict)
    ]
    profile_path = assets / "Resources" / "EnemyProfiles" / "Chapter01.json"
    profiles_available = profile_path.is_file()
    profiles = []
    missing_profile_ids: list[str] = []
    orphan_profile_ids: list[str] = []
    profile_metadata_complete = False
    if profiles_available:
        profile_book = json.loads(profile_path.read_text(encoding="utf-8"))
        profiles = profile_book.get("profiles", [])
        if not isinstance(profiles, list):
            raise ValueError("Chapter01 enemy profile book 'profiles' must be a list")
        profile_ids = [
            str(profile.get("id", "")).strip()
            for profile in profiles if isinstance(profile, dict)
        ]
        spawn_id_set = set(spawn_ids)
        profile_id_set = set(profile_ids)
        missing_profile_ids = sorted(spawn_id_set - profile_id_set)
        orphan_profile_ids = sorted(profile_id_set - spawn_id_set)
        profile_metadata_complete = (
            len(profile_ids) == len(profiles)
            and len({str(profile.get("callSign", "")).strip() for profile in profiles if isinstance(profile, dict)}) == len(profiles)
            and len({str(profile.get("displayNameEn", "")).strip() for profile in profiles if isinstance(profile, dict)}) == len(profiles)
            and all(
                isinstance(profile, dict)
                and all(str(profile.get(field, "")).strip() for field in
                        ("id", "callSign", "displayNameEn", "displayNameFa", "archetypeId",
                         "squadId", "commandGroupId", "knowledgeTier", "biographyEn",
                         "biographyFa", "taskEn", "taskFa", "routineStyle",
                         "vigilanceScale", "patienceScale", "memoryScale", "listeningScale",
                         "communicationBias", "riskTolerance", "teamTrust",
                         "routinePauseMin", "routinePauseMax"))
                and isinstance(profile.get("isCommander"), bool)
                for profile in profiles
            )
        )

    archetype_path = assets / "Resources" / "CharacterArchetypes" / "Expansion20.json"
    archetypes_available = archetype_path.is_file()
    faction_counts: dict[str, int] = {}
    blacktide_archetype_count = 0
    archetype_ids: set[str] = set()
    archetype_total = 0
    if archetypes_available:
        archetype_book = json.loads(archetype_path.read_text(encoding="utf-8"))
        entries = archetype_book.get("entries", [])
        if not isinstance(entries, list):
            raise ValueError("Expansion20 archetype catalog 'entries' must be a list")
        archetype_total = len(entries)
        for entry in entries:
            if isinstance(entry, dict):
                archetype_id = str(entry.get("id", "")).strip()
                if archetype_id:
                    archetype_ids.add(archetype_id)
                faction = str(entry.get("faction", ""))
                faction_counts[faction] = faction_counts.get(faction, 0) + 1
        blacktide_archetype_count = faction_counts.get("BLACKTIDE", 0)

    profile_archetype_refs_valid = (
        profiles_available and archetypes_available
        and all(isinstance(profile, dict)
                and str(profile.get("archetypeId", "")).strip() in archetype_ids
                for profile in profiles)
    )
    squad_counts: dict[str, int] = {}
    if profiles_available:
        for profile in profiles:
            if isinstance(profile, dict):
                squad_id = str(profile.get("squadId", "")).strip()
                squad_counts[squad_id] = squad_counts.get(squad_id, 0) + 1
    expected_squad_counts = {
        "coast-observation-a": 4, "coast-observation-b": 2,
        "forest-trackers-a": 7, "deep-recon-a": 6,
        "perimeter-security-a": 8, "blacksite-garrison-a": 9,
        "rapid-response-a": 7, "river-interdiction-a": 7,
    }
    squad_distribution_valid = not profiles_available or squad_counts == expected_squad_counts

    enemy_payload_names = sorted(path.relative_to(root).as_posix() for path in enemy_model_files)
    enemy_families_from_files = sorted({_without_mobile_suffix(path.stem) for path in enemy_model_files})
    runtime_families = sorted({_without_mobile_suffix(key) for key in runtime_keys})
    verified_runtime_families = [key for key in runtime_families if key not in missing_runtime_keys]

    formats: dict[str, int] = {}
    for path in model_files:
        suffix = path.suffix.casefold()
        label = "Unity .bytes payload" if suffix == ".bytes" else suffix.lstrip(".").upper()
        formats[label] = formats.get(label, 0) + 1

    license_files = _root_license_files(root)
    third_party_license_docs = []
    third_party_dir = root / "Documentation" / "ThirdPartyLicenses"
    if third_party_dir.is_dir():
        third_party_license_docs.extend(
            path.relative_to(root).as_posix()
            for path in sorted(third_party_dir.rglob("*")) if path.is_file() and not path.name.endswith(".meta")
        )
    shooter_readme = assets / "GameArt" / "CC0ShooterLibrary" / "README.md"
    if shooter_readme.is_file():
        third_party_license_docs.append(shooter_readme.relative_to(root).as_posix())

    staged_source_dir = assets / "ThirdParty" / "EnemyLibrary" / "Source"
    staged_source_models = 0
    if staged_source_dir.is_dir():
        staged_source_models = sum(
            1 for path in staged_source_dir.rglob("*")
            if path.is_file() and path.suffix.casefold() in MODEL_EXTENSIONS
        )

    unique_runtime_count = len(verified_runtime_families)
    gap = max(0, target - unique_runtime_count)
    blacktide_gap = max(0, archetype_target - blacktide_archetype_count)
    roster_available = layouts_available and profiles_available and archetypes_available
    expected_mission_counts = {"01-01": 17, "01-02": 17, "01-03": 16}
    roster_valid = None
    if roster_available:
        roster_valid = (
            mission_counts == expected_mission_counts
            and len(all_spawns) == 50
            and len(spawn_ids) == len(set(spawn_ids))
            and len(profiles) == 50
            and not missing_profile_ids
            and not orphan_profile_ids
            and profile_metadata_complete
            and profile_archetype_refs_valid
            and squad_distribution_valid
            and archetype_total == 34
            and faction_counts.get("BLACKTIDE", 0) == archetype_target
            and faction_counts.get("SURVIVORS", 0) == 7
            and faction_counts.get("INFECTED", 0) == 7
        )

    warnings = []
    if gap:
        warnings.append(
            f"Target is {target} shared runtime enemy model families; only {unique_runtime_count} are currently referenced by Chapter 01."
        )
    if blacktide_gap:
        warnings.append(
            f"Target is {archetype_target} BLACKTIDE role archetypes; only {blacktide_archetype_count} are present in the authored catalog."
        )
    if not staged_source_dir.is_dir():
        warnings.append("The documented enemy source intake is not staged under Assets/ThirdParty/EnemyLibrary/Source.")
    if not license_files:
        warnings.append("No root LICENSE/LICENCE/COPYING file exists; the repository has no detected repo-wide open-source license.")
    if missing_runtime_keys:
        warnings.append("Some Chapter 01 enemy model references have no matching model payload: " + ", ".join(missing_runtime_keys))
    if roster_available and not roster_valid:
        warnings.append("Chapter 01 50-presence/profile/archetype integration audit failed; inspect mission counts, profile IDs and metadata.")

    return {
        "project": "DEAD-EARTH",
        "canonical_scope": "repository-root/Assets only; excludes FieldPlayer, IMPORT_EXTRACTED, nested project copies and archive files",
        "target_unique_enemy_models": target,
        "target_blacktide_archetypes": archetype_target,
        "runtime_enemy_spawn_entries": len(landing_spawns),
        "chapter01_enemy_spawn_entries": len(all_spawns),
        "chapter01_mission_enemy_spawn_counts": mission_counts,
        "runtime_enemy_model_keys": runtime_keys,
        "unique_runtime_enemy_model_families": verified_runtime_families,
        "unique_runtime_enemy_model_count": unique_runtime_count,
        "enemy_prefabs": [path.relative_to(root).as_posix() for path in prefab_files],
        "enemy_prefab_count": len(prefab_files),
        "enemy_model_payload_files": enemy_payload_names,
        "enemy_model_payload_file_count": len(enemy_payload_names),
        "unique_enemy_families_detected_from_files": enemy_families_from_files,
        "model_files_by_format_in_scanned_asset_paths": dict(sorted(formats.items())),
        "staged_third_party_enemy_source_model_count": staged_source_models,
        "missing_runtime_model_keys": missing_runtime_keys,
        "target_gap": gap,
        "target_met": gap == 0 and not missing_runtime_keys,
        "chapter01_enemy_profile_count": len(profiles) if profiles_available else None,
        "chapter01_missing_profile_ids": missing_profile_ids,
        "chapter01_orphan_profile_ids": orphan_profile_ids,
        "chapter01_profile_metadata_complete": profile_metadata_complete if profiles_available else None,
        "chapter01_profile_archetype_refs_valid": profile_archetype_refs_valid if roster_available else None,
        "chapter01_squad_distribution": squad_counts,
        "chapter01_squad_distribution_valid": squad_distribution_valid if profiles_available else None,
        "archetype_catalog_entry_count": archetype_total if archetypes_available else None,
        "blacktide_archetype_count": blacktide_archetype_count if archetypes_available else None,
        "blacktide_archetype_gap": blacktide_gap if archetypes_available else None,
        "archetype_faction_counts": faction_counts,
        "chapter01_roster_audit_available": roster_available,
        "chapter01_roster_valid": roster_valid,
        "root_license_files": license_files,
        "third_party_license_documents": sorted(set(third_party_license_docs)),
        "warnings": warnings,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1],
                        help="Unity project root (defaults to this repository root)")
    parser.add_argument("--target", type=int, default=5, help="Target number of shared runtime enemy model families")
    parser.add_argument("--archetype-target", type=int, default=20, help="Target number of BLACKTIDE role archetypes")
    parser.add_argument("--json-out", type=Path, help="Optional path to write the machine-readable report")
    parser.add_argument("--fail-below-target", action="store_true",
                        help="Return exit code 2 when fewer than --target unique enemy models are integrated")
    args = parser.parse_args()

    if args.target < 1 or args.archetype_target < 1:
        parser.error("--target and --archetype-target must be at least 1")
    try:
        report = build_report(args.root, args.target, args.archetype_target)
    except (OSError, UnicodeError, json.JSONDecodeError, ValueError) as exc:
        print(f"ERROR: {exc}", file=sys.stderr)
        return 1

    rendered = json.dumps(report, indent=2, ensure_ascii=False)
    print(rendered)
    if args.json_out:
        args.json_out.parent.mkdir(parents=True, exist_ok=True)
        args.json_out.write_text(rendered + "\n", encoding="utf-8")
    return 2 if args.fail_below_target and not report["target_met"] else 0


if __name__ == "__main__":
    raise SystemExit(main())
