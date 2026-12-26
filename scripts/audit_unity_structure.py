#!/usr/bin/env python3
"""Structural integrity audit for the canonical repository-root Unity project.

This is a repository/YAML audit, not a Unity importer or C# compiler. It fails on
broken core metadata and build-scene contracts, and reports importable payloads
without metadata as warnings so that GUIDs are never invented by this script.
"""
from __future__ import annotations

import argparse
import json
import re
from collections import defaultdict
from pathlib import Path
from typing import Any

GUID_RE = re.compile(r"^\s*guid:\s*([0-9a-fA-F]{32})\s*$", re.MULTILINE)
SCENE_RE = re.compile(
    r"-\s*enabled:\s*[01]\s*\n\s*path:\s*([^\r\n]+)\s*\n\s*guid:\s*([0-9a-fA-F]{32})",
    re.MULTILINE,
)
SCRIPT_REF_RE = re.compile(
    r"m_Script:\s*\{[^\r\n]*?guid:\s*([0-9a-fA-F]{32})", re.MULTILINE
)
CORE_META_SUFFIXES = {
    ".cs", ".unity", ".prefab", ".asset", ".mat", ".shader", ".asmdef",
    ".controller", ".anim", ".overridecontroller",
}
IMPORTABLE_SUFFIXES = {
    ".cs", ".unity", ".prefab", ".asset", ".mat", ".shader", ".asmdef",
    ".controller", ".anim", ".overridecontroller", ".fbx", ".glb", ".obj",
    ".png", ".jpg", ".jpeg", ".tga", ".psd", ".ogg", ".wav", ".mp3",
    ".json", ".bytes", ".ttf", ".otf", ".physicmaterial", ".rendertexture",
}
YAML_SUFFIXES = {".unity", ".prefab", ".asset", ".mat", ".controller", ".anim"}


def _read(path: Path) -> str:
    try:
        return path.read_text(encoding="utf-8")
    except (OSError, UnicodeError):
        return ""


def audit_project(root: Path) -> dict[str, Any]:
    """Return deterministic errors, warnings and counts for a Unity project root."""
    root = root.resolve()
    assets = root / "Assets"
    errors: list[str] = []
    warnings: list[str] = []
    meta_index: dict[str, list[str]] = defaultdict(list)

    if not assets.is_dir():
        return {
            "errors": ["Canonical Assets/ directory is missing."],
            "warnings": [],
            "stats": {},
        }

    meta_files = sorted(assets.rglob("*.meta"))
    for meta in meta_files:
        content = _read(meta)
        match = GUID_RE.search(content)
        relative = meta.relative_to(root).as_posix()
        if not match:
            errors.append(f"Metadata has no valid 32-character GUID: {relative}")
            continue
        meta_index[match.group(1).lower()].append(relative)

    duplicates = {
        guid: paths for guid, paths in meta_index.items() if len(paths) > 1
    }
    for guid, paths in sorted(duplicates.items()):
        errors.append(f"Duplicate Unity GUID {guid}: " + ", ".join(paths))

    missing_core_meta: list[str] = []
    missing_payload_meta: list[str] = []
    for path in sorted(assets.rglob("*")):
        if not path.is_file() or path.name.endswith(".meta"):
            continue
        suffix = path.suffix.lower()
        if suffix not in IMPORTABLE_SUFFIXES:
            continue
        if Path(str(path) + ".meta").is_file():
            continue
        relative = path.relative_to(root).as_posix()
        if suffix in CORE_META_SUFFIXES:
            missing_core_meta.append(relative)
        else:
            missing_payload_meta.append(relative)

    for relative in missing_core_meta:
        errors.append(f"Core Unity asset lacks stable .meta: {relative}")
    if missing_payload_meta:
        preview = ", ".join(missing_payload_meta[:12])
        remainder = len(missing_payload_meta) - min(12, len(missing_payload_meta))
        suffix = f" (+{remainder} more)" if remainder else ""
        warnings.append(
            f"{len(missing_payload_meta)} imported payload(s) lack .meta; "
            f"let the pinned Unity Editor generate metadata, review it, then commit: "
            f"{preview}{suffix}"
        )

    build_settings_path = root / "ProjectSettings" / "EditorBuildSettings.asset"
    scene_entries: list[tuple[str, str]] = []
    if not build_settings_path.is_file():
        errors.append("ProjectSettings/EditorBuildSettings.asset is missing.")
    else:
        build_settings = _read(build_settings_path)
        scene_entries = [
            (scene_path.strip(), guid.lower())
            for scene_path, guid in SCENE_RE.findall(build_settings)
        ]
        if not scene_entries:
            errors.append("EditorBuildSettings.asset contains no parseable scene entries.")
        for scene_path, expected_guid in scene_entries:
            scene = root / scene_path
            meta = Path(str(scene) + ".meta")
            if not scene.is_file():
                errors.append(f"Build scene does not exist: {scene_path}")
                continue
            if not meta.is_file():
                errors.append(f"Build scene has no stable metadata: {scene_path}.meta")
                continue
            match = GUID_RE.search(_read(meta))
            if not match or match.group(1).lower() != expected_guid:
                actual = match.group(1).lower() if match else "missing/invalid"
                errors.append(
                    f"Build scene GUID mismatch for {scene_path}: "
                    f"build settings={expected_guid}, meta={actual}"
                )

    unresolved_script_refs: dict[str, set[str]] = defaultdict(set)
    known_guids = set(meta_index)
    for path in sorted(assets.rglob("*")):
        if not path.is_file() or path.suffix.lower() not in YAML_SUFFIXES:
            continue
        content = _read(path)
        for guid in SCRIPT_REF_RE.findall(content):
            normalized = guid.lower()
            if normalized != "0" * 32 and normalized not in known_guids:
                unresolved_script_refs[normalized].add(path.relative_to(root).as_posix())

    # Unknown script GUIDs can belong to packages; report them for Editor verification
    # rather than making an unsafe assumption that every unresolved GUID is broken.
    for guid, paths in sorted(unresolved_script_refs.items()):
        warnings.append(
            f"Script GUID {guid} is not owned by Assets/; verify package/script resolution in Unity: "
            + ", ".join(sorted(paths)[:8])
        )

    for child in root.iterdir():
        if ":" in child.name or "\n" in child.name or "\r" in child.name:
            errors.append(f"Suspicious root entry name (likely misplaced workflow/content): {child.name!r}")

    for retired in ("DEAD-EARTH", "IMPORT_EXTRACTED", "SourceIntake"):
        if (root / retired).exists():
            errors.append(
                f"Retired duplicate-project or bulk-intake tree must not be tracked: {retired}/"
            )
    retired_weapon_quarantine = root / "ArtSource" / "Quarantine" / "LowPolyWeaponCandidates"
    if retired_weapon_quarantine.exists():
        errors.append(
            "Retired low-poly weapon quarantine must not be tracked: "
            "ArtSource/Quarantine/LowPolyWeaponCandidates/"
        )

    if not (root / "Packages" / "packages-lock.json").is_file():
        warnings.append(
            "Packages/packages-lock.json is absent; generate it with Unity 6000.7.1f1 "
            "Package Manager, never hand-author it."
        )
    if not (root / "ProjectSettings" / "ProjectSettings.asset").is_file():
        warnings.append(
            "ProjectSettings/ProjectSettings.asset is absent; generate/review it in Unity "
            "6000.7.1f1, never fabricate it."
        )

    stats = {
        "meta_files": len(meta_files),
        "unique_meta_guids": len(meta_index),
        "duplicate_guid_count": len(duplicates),
        "missing_core_meta_count": len(missing_core_meta),
        "missing_payload_meta_count": len(missing_payload_meta),
        "build_scene_count": len(scene_entries),
        "unresolved_script_guid_count": len(unresolved_script_refs),
    }
    return {"errors": errors, "warnings": warnings, "stats": stats}


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--json", action="store_true", help="Print machine-readable JSON.")
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1])
    args = parser.parse_args()

    result = audit_project(args.root)
    if args.json:
        print(json.dumps(result, indent=2, ensure_ascii=False))
    else:
        print("DEAD-EARTH Unity structure audit")
        for key, value in result["stats"].items():
            print(f"  {key}: {value}")
        for warning in result["warnings"]:
            print(f"WARNING: {warning}")
        for error in result["errors"]:
            print(f"ERROR: {error}")
        print(
            "RESULT: " + ("FAILED" if result["errors"] else "PASSED (repository structure only)")
        )
        print("This audit does not replace Unity import, C# compilation, tests or device QA.")

    return 1 if result["errors"] else 0


if __name__ == "__main__":
    raise SystemExit(main())
