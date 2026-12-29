#!/usr/bin/env python3
"""Enforce DEAD-EARTH's Git LFS source/runtime boundary.

Top-level AssetStaging/** and ArtSource/** are source-only repositories outside
the canonical Unity project. They may retain LFS pointers. No path under Assets/**
may depend on LFS: Unity runtime/editor assets must be ordinary Git blobs, and
CI must never fetch quarantined or source-only packages into the project.
"""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path


def main() -> int:
    root = Path(__file__).resolve().parents[1]
    result = subprocess.run(
        ["git", "-C", str(root), "lfs", "ls-files", "--name-only"],
        check=False,
        capture_output=True,
        text=True,
    )
    if result.returncode != 0:
        print("ERROR: git lfs ls-files failed:", result.stderr.strip(), file=sys.stderr)
        return 2

    paths = sorted({line.strip().replace("\\", "/") for line in result.stdout.splitlines() if line.strip()})
    approved_asset_source = {
        "Assets/ArtSource/Characters/Ajax/AjaxReference.glb",
        "Assets/ArtSource/Characters/Ajax/AjaxRigged.glb",
    }
    runtime = [
        path for path in paths
        if path.startswith("Assets/") and path not in approved_asset_source
    ]
    source_only = [path for path in paths if path.startswith(("AssetStaging/", "ArtSource/"))]
    staging = [path for path in source_only if path.startswith("AssetStaging/")]
    art_source = [path for path in source_only if path.startswith("ArtSource/")]
    approved_staged = [path for path in paths if path in approved_asset_source]
    unexpected = [
        path for path in paths
        if path not in runtime and path not in source_only and path not in approved_asset_source
    ]

    print(f"Tracked LFS objects: {len(paths)}")
    print(f"Quarantined AssetStaging LFS objects (not fetched by CI): {len(staging)}")
    print(f"Top-level ArtSource LFS objects (source-only, outside Unity project): {len(art_source)}")
    print(f"Explicit Ajax source-stage GLBs under Assets/** (not runtime prefabs): {len(approved_staged)}")
    if unexpected:
        print("ERROR: LFS paths outside the approved quarantine and Runtime boundary:", file=sys.stderr)
        for path in unexpected:
            print(f"  {path}", file=sys.stderr)
        return 1
    if runtime:
        print("ERROR: Runtime Assets must not depend on unmaterialized LFS pointers:", file=sys.stderr)
        for path in runtime:
            print(f"  {path}", file=sys.stderr)
        return 1

    print("PASS: no unapproved Runtime Assets/** use LFS; only the two pinned Ajax source-stage GLBs are exempt.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
