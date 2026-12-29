#!/usr/bin/env python3
"""Enforce DEAD-EARTH's explicit Git LFS source/runtime boundary.

AssetStaging/** and top-level ArtSource/** are source-only roots outside the Unity
project. Exactly two documented Ajax GLBs under Assets/ArtSource/Characters/Ajax/
are also source-stage import candidates, not runtime prefabs. No other Assets/**
path may use LFS; unknown LFS roots fail closed.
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
    lfs_paths = set(paths)

    # Detect tracked binary assets whose .gitattributes rule says filter=lfs
    # even though their index entries are ordinary Git blobs. This is the
    # precise cause of false "modified" states for legacy binary assets.
    tracked_result = subprocess.run(
        ["git", "-C", str(root), "ls-files", "-z", "--", "*.glb", "*.bytes", "*.fbx", "*.tga"],
        check=False,
        capture_output=True,
    )
    if tracked_result.returncode != 0:
        print("ERROR: git ls-files for binary assets failed:", file=sys.stderr)
        return 2
    tracked_binary_paths = [
        item.decode("utf-8", errors="strict")
        for item in tracked_result.stdout.split(b"\\0")
        if item
    ]
    if tracked_binary_paths:
        attr_result = subprocess.run(
            ["git", "-C", str(root), "check-attr", "--stdin", "-z", "filter"],
            input=b"\\0".join(path.encode("utf-8") for path in tracked_binary_paths) + b"\\0",
            check=False,
            capture_output=True,
        )
        if attr_result.returncode != 0:
            print("ERROR: git check-attr for binary assets failed:", file=sys.stderr)
            return 2
        fields = attr_result.stdout.split(b"\\0")
        attribute_map = {}
        for index in range(0, len(fields) - 2, 3):
            path, attribute, value = fields[index:index + 3]
            if path and attribute == b"filter":
                attribute_map[path.decode("utf-8", errors="strict")] = value.decode("utf-8", errors="strict")
        invalid_lfs_rules = sorted(
            path for path in tracked_binary_paths
            if attribute_map.get(path) == "lfs" and path not in lfs_paths
        )
        missing_lfs_rules = sorted(
            path for path in tracked_binary_paths
            if path in lfs_paths and attribute_map.get(path) != "lfs"
        )
        if invalid_lfs_rules or missing_lfs_rules:
            print("ERROR: binary assets and Git LFS index/attribute state disagree:", file=sys.stderr)
            for path in invalid_lfs_rules:
                print(f"  filter=lfs but stored as ordinary Git blob: {path}", file=sys.stderr)
            for path in missing_lfs_rules:
                print(f"  LFS pointer without filter=lfs attribute: {path}", file=sys.stderr)
            return 1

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
    print(f"Tracked binary assets checked against filter attributes: {len(tracked_binary_paths)}")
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
