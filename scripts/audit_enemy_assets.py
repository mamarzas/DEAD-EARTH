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


def build_report(root: Path, target: int = 20) -> dict:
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
    spawn_entries = landing.get("enemies", [])
    if not isinstance(spawn_entries, list):
        raise ValueError("Landing.json 'enemies' must be a list")

    runtime_keys = sorted({
        str(entry.get("model", "")).strip()
        for entry in spawn_entries
        if isinstance(entry, dict) and str(entry.get("model", "")).strip()
    })

    models_dir = assets / "Resources" / "Models"
    missing_runtime_keys = []
    for key in runtime_keys:
        payload = models_dir / f"{key}.bytes"
        matching_assets = [path for path in model_files if path.stem.casefold() == key.casefold()]
        if not payload.is_file() and not matching_assets:
            missing_runtime_keys.append(key)

    enemy_payload_names = sorted(path.relative_to(root).as_posix() for path in enemy_model_files)
    enemy_families_from_files = sorted({
        _without_mobile_suffix(path.stem) for path in enemy_model_files
    })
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
    warnings = []
    if gap:
        warnings.append(
            f"Target is {target} unique enemy models; only {unique_runtime_count} are currently referenced by Chapter 01."
        )
    if not staged_source_dir.is_dir():
        warnings.append("The documented 20-model source intake is not staged under Assets/ThirdParty/EnemyLibrary/Source.")
    if not license_files:
        warnings.append("No root LICENSE/LICENCE/COPYING file exists; the repository has no detected repo-wide open-source license.")
    if missing_runtime_keys:
        warnings.append("Some Chapter 01 enemy model references have no matching model payload: " + ", ".join(missing_runtime_keys))

    return {
        "project": "DEAD-EARTH",
        "canonical_scope": "repository-root/Assets only; excludes FieldPlayer, IMPORT_EXTRACTED, nested project copies and archive files",
        "target_unique_enemy_models": target,
        "runtime_enemy_spawn_entries": len(spawn_entries),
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
        "root_license_files": license_files,
        "third_party_license_documents": sorted(set(third_party_license_docs)),
        "warnings": warnings,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1],
                        help="Unity project root (defaults to this repository root)")
    parser.add_argument("--target", type=int, default=20, help="Target number of unique runtime enemy models")
    parser.add_argument("--json-out", type=Path, help="Optional path to write the machine-readable report")
    parser.add_argument("--fail-below-target", action="store_true",
                        help="Return exit code 2 when fewer than --target unique enemy models are integrated")
    args = parser.parse_args()

    if args.target < 1:
        parser.error("--target must be at least 1")
    try:
        report = build_report(args.root, args.target)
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
