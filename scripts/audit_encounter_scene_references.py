#!/usr/bin/env python3
"""Verify Unity GUID references in the generated Encounter Lab scene and NavMesh.

Only metadata sidecars directly referenced by those generated files are eligible
for staging. Every referenced asset itself must already be tracked in the canonical
repository; quarantined or newly imported binaries are never promoted by this tool.
"""
from __future__ import annotations

import argparse
import json
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
GENERATED = (
    ROOT / "Assets/Scenes/Chapter02_QuarantineDocks_EncounterLab.unity",
    ROOT / "Assets/Scenes/QuarantineDocks_EncounterLab_NavMesh.asset",
)
GUID_PATTERN = re.compile(r"\bguid:\s*([0-9a-fA-F]{32})\b")
BUILTIN_GUIDS = {
    "0000000000000000e000000000000000",
    "0000000000000000f000000000000000",
}


class ReferenceAuditError(RuntimeError):
    pass


def tracked(path: Path) -> bool:
    relative = path.relative_to(ROOT).as_posix()
    result = subprocess.run(
        ["git", "ls-files", "--error-unmatch", "--", relative],
        cwd=ROOT,
        text=True,
        stdout=subprocess.DEVNULL,
        stderr=subprocess.DEVNULL,
        check=False,
    )
    return result.returncode == 0


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--stage-referenced-metas", action="store_true")
    args = parser.parse_args()

    for path in GENERATED:
        if not path.is_file():
            raise ReferenceAuditError(f"generated scene dependency file is missing: {path.relative_to(ROOT)}")

    references: set[str] = set()
    for path in GENERATED:
        references.update(GUID_PATTERN.findall(path.read_text(encoding="utf-8", errors="strict")))

    guid_to_meta: dict[str, Path] = {}
    duplicates: dict[str, list[str]] = {}
    search_roots = [ROOT / "Assets", ROOT / "Packages"]
    for search_root in search_roots:
        if not search_root.exists():
            continue
        for meta in search_root.rglob("*.meta"):
            text = meta.read_text(encoding="utf-8", errors="replace")
            match = re.search(r"^guid:\s*([0-9a-fA-F]{32})\s*$", text, re.MULTILINE)
            if not match:
                continue
            guid = match.group(1).lower()
            if guid in guid_to_meta:
                duplicates.setdefault(guid, [guid_to_meta[guid].relative_to(ROOT).as_posix()]).append(
                    meta.relative_to(ROOT).as_posix()
                )
            else:
                guid_to_meta[guid] = meta

    if duplicates:
        raise ReferenceAuditError("duplicate Unity GUIDs detected: " + json.dumps(duplicates, sort_keys=True))

    unresolved = sorted(
        guid for guid in references
        if guid.lower() not in BUILTIN_GUIDS and guid.lower() not in guid_to_meta
    )
    if unresolved:
        raise ReferenceAuditError("generated scene references unresolved Unity GUIDs: " + ", ".join(unresolved))

    missing_assets: list[str] = []
    dependency_metas: list[Path] = []
    for guid in sorted(references):
        normalized = guid.lower()
        if normalized in BUILTIN_GUIDS:
            continue
        meta = guid_to_meta[normalized]
        asset = Path(str(meta)[:-5])
        if not asset.exists():
            missing_assets.append(asset.relative_to(ROOT).as_posix())
            continue
        if not tracked(asset):
            missing_assets.append(asset.relative_to(ROOT).as_posix() + " (not tracked by Git)")
            continue
        if not tracked(meta):
            if meta.is_relative_to(ROOT / "AssetStaging"):
                missing_assets.append(meta.relative_to(ROOT).as_posix() + " (quarantined dependency)")
                continue
            dependency_metas.append(meta)

    if missing_assets:
        raise ReferenceAuditError(
            "generated scene references missing/untracked asset dependencies: " +
            ", ".join(sorted(missing_assets))
        )

    if args.stage_referenced_metas:
        for meta in dependency_metas:
            subprocess.run(
                ["git", "add", "--", meta.relative_to(ROOT).as_posix()],
                cwd=ROOT,
                check=True,
            )

    report = {
        "sceneFiles": [path.relative_to(ROOT).as_posix() for path in GENERATED],
        "referencedGuidCount": len(references),
        "resolvedGuidCount": len(references - BUILTIN_GUIDS),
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
        json.dumps(report, indent=2) + "\n",
        encoding="utf-8",
    )
    print(json.dumps(report, indent=2))
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, ValueError, ReferenceAuditError, subprocess.CalledProcessError) as exc:
        print(f"Encounter Lab reference audit failed: {exc}", file=sys.stderr)
        raise SystemExit(2)
