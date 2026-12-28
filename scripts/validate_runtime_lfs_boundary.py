#!/usr/bin/env python3
"""Enforce DEAD-EARTH's Git LFS quarantine boundary.

Only AssetStaging/** may contain LFS pointers. That directory is intake/quarantine,
not runtime content. The canonical Unity project under Assets/** must be fully
materialized as ordinary Git blobs so CI and the Editor never depend on missing
or unreviewed source payloads.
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
    runtime = [path for path in paths if path.startswith("Assets/")]
    quarantined = [path for path in paths if path.startswith("AssetStaging/")]
    unexpected = [path for path in paths if path not in runtime and path not in quarantined]

    print(f"Tracked LFS objects: {len(paths)}")
    print(f"Quarantined AssetStaging LFS objects (not fetched by CI): {len(quarantined)}")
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

    print("PASS: canonical Assets/** contains no Git LFS dependencies; AssetStaging/** remains quarantined.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
