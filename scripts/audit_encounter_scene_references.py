#!/usr/bin/env python3
"""Verify GUID references in Unity-generated Quarantine Docks scene/NavMesh outputs.

Only directly referenced .meta sidecars may be staged. Existing runtime assets must
already be Git-tracked. The eight explicitly generated preview materials are the
only permitted new referenced material assets. Unity PackageCache references are
resolved only through the generated packages-lock.json and are never staged.
"""
from __future__ import annotations

import argparse
import json
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PACKAGE_CACHE = ROOT / "Library/PackageCache"
PACKAGE_LOCK = ROOT / "Packages/packages-lock.json"
GENERATED = (
    ROOT / "Assets/Scenes/Chapter02_QuarantineDocks_Blockout.unity",
    ROOT / "Assets/Scenes/Chapter02_QuarantineDocks_EncounterLab.unity",
    ROOT / "Assets/Scenes/QuarantineDocks_EncounterLab_NavMesh.asset",
)
GENERATED_ASSETS = {
    f"Assets/GameArt/CC0ShooterLibrary/MapPreviewMaterials/{name}.mat"
    for name in (
        "Blockout_Ground", "Blockout_Asphalt", "Blockout_Concrete", "Blockout_Cargo",
        "Blockout_Water", "Blockout_Insertion", "Blockout_Objective", "Blockout_Extraction"
    )
}
GUID_PATTERN = re.compile(r"\bguid:\s*([0-9a-fA-F]{32})\b")
META_GUID = re.compile(r"^guid:\s*([0-9a-fA-F]{32})\s*$", re.MULTILINE)
BUILTIN_GUIDS = {
    "0" * 32,  # Unity null object reference
    "0000000000000000e000000000000000",
    "0000000000000000f000000000000000",
}


class ReferenceAuditError(RuntimeError):
    pass


def tracked(path: Path) -> bool:
    relative = path.relative_to(ROOT).as_posix()
    result = subprocess.run(
        ["git", "ls-files", "--error-unmatch", "--", relative],
        cwd=ROOT, text=True, stdout=subprocess.DEVNULL,
        stderr=subprocess.DEVNULL, check=False,
    )
    return result.returncode == 0


def load_package_lock() -> dict:
    if not PACKAGE_LOCK.is_file():
        raise ReferenceAuditError(
            "Packages/packages-lock.json is missing. Allow Unity 6000.7.1f1 Package Manager to generate it."
        )
    try:
        lock = json.loads(PACKAGE_LOCK.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        raise ReferenceAuditError(f"Package lock is invalid: {exc}") from exc
    dependencies = lock.get("dependencies")
    if not isinstance(dependencies, dict):
        raise ReferenceAuditError("Package lock has no dependency map.")
    return dependencies


def package_cache_identity(meta: Path, dependencies: dict) -> bool:
    try:
        relative = meta.relative_to(PACKAGE_CACHE)
    except ValueError:
        return False
    if not relative.parts or "@" not in relative.parts[0]:
        return False
    package_name, package_version = relative.parts[0].rsplit("@", 1)
    dependency = dependencies.get(package_name)
    return (
        isinstance(dependency, dict)
        and bool(dependency.get("version"))
        and str(dependency["version"]) == package_version
    )


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--stage-referenced-metas", action="store_true")
    args = parser.parse_args()

    for path in GENERATED:
        if not path.is_file():
            raise ReferenceAuditError(f"generated scene dependency file is missing: {path.relative_to(ROOT)}")

    package_dependencies = load_package_lock()
    references: set[str] = set()
    for path in GENERATED:
        references.update(GUID_PATTERN.findall(path.read_text(encoding="utf-8", errors="strict")))

    guid_to_metas: dict[str, list[Path]] = {}
    search_roots = [ROOT / "Assets", ROOT / "Packages", PACKAGE_CACHE]
    for search_root in search_roots:
        if not search_root.exists():
            continue
        for meta in search_root.rglob("*.meta"):
            match = META_GUID.search(meta.read_text(encoding="utf-8", errors="replace"))
            if not match:
                continue
            guid = match.group(1).lower()
            guid_to_metas.setdefault(guid, []).append(meta)

    referenced_non_builtin = {
        guid.lower() for guid in references if guid.lower() not in BUILTIN_GUIDS
    }
    duplicates = {
        guid: [path.relative_to(ROOT).as_posix() for path in metas]
        for guid, metas in guid_to_metas.items()
        if guid in referenced_non_builtin and len(metas) > 1
    }
    if duplicates:
        raise ReferenceAuditError(
            "Referenced Unity GUIDs are duplicated: " + json.dumps(duplicates, sort_keys=True)
        )
    guid_to_meta = {
        guid: metas[0] for guid, metas in guid_to_metas.items() if len(metas) == 1
    }

    unresolved = sorted(
        guid for guid in references
        if guid.lower() not in BUILTIN_GUIDS and guid.lower() not in guid_to_meta
    )
    if unresolved:
        raise ReferenceAuditError("generated scene references unresolved Unity GUIDs: " + ", ".join(unresolved))

    missing_assets: list[str] = []
    dependency_metas: list[Path] = []
    package_cache_reference_count = 0
    for guid in sorted(references):
        normalized = guid.lower()
        if normalized in BUILTIN_GUIDS:
            continue
        meta = guid_to_meta[normalized]
        asset = Path(str(meta)[:-5])
        if not asset.exists():
            missing_assets.append(asset.relative_to(ROOT).as_posix())
            continue

        if meta.is_relative_to(PACKAGE_CACHE):
            if not package_cache_identity(meta, package_dependencies):
                missing_assets.append(
                    meta.relative_to(ROOT).as_posix() + " (package not present at locked version)"
                )
                continue
            package_cache_reference_count += 1
            continue

        relative_asset = asset.relative_to(ROOT).as_posix()
        if not tracked(asset) and relative_asset not in GENERATED_ASSETS:
            missing_assets.append(relative_asset + " (not tracked by Git or explicitly generated)")
            continue
        if not tracked(meta):
            if meta.is_relative_to(ROOT / "AssetStaging"):
                missing_assets.append(meta.relative_to(ROOT).as_posix() + " (quarantined dependency)")
            else:
                dependency_metas.append(meta)

    if missing_assets:
        raise ReferenceAuditError(
            "generated scene references missing/untracked asset dependencies: "
            + ", ".join(sorted(missing_assets))
        )

    if args.stage_referenced_metas:
        for meta in dependency_metas:
            subprocess.run(
                ["git", "add", "--", meta.relative_to(ROOT).as_posix()],
                cwd=ROOT, check=True,
            )

    report = {
        "sceneFiles": [path.relative_to(ROOT).as_posix() for path in GENERATED],
        "referencedGuidCount": len(references),
        "resolvedGuidCount": len(references - BUILTIN_GUIDS),
        "packageCacheReferenceCount": package_cache_reference_count,
        "untrackedDependencyMetaCount": len(dependency_metas),
        "stagedDependencyMetas": [
            path.relative_to(ROOT).as_posix() for path in dependency_metas
        ] if args.stage_referenced_metas else [],
        "duplicateGuidCount": 0,
        "unresolvedGuidCount": 0,
        "status": "PASS",
    }
    output_dir = ROOT / "Library/DEAD-EARTH/Reports"
    output_dir.mkdir(parents=True, exist_ok=True)
    (output_dir / "QuarantineDocksEncounterLabSceneReferences.json").write_text(
        json.dumps(report, indent=2) + "\n", encoding="utf-8",
    )
    print(json.dumps(report, indent=2))
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, ValueError, ReferenceAuditError, subprocess.CalledProcessError) as exc:
        print(f"Encounter Lab reference audit failed: {exc}", file=sys.stderr)
        raise SystemExit(2)
