#!/usr/bin/env python3
"""Fail-closed structural validator for the Red Bay CC0 source shortlist."""
from __future__ import annotations

import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REGISTRY = ROOT / "Documentation/Production/REDBAY_CC0_CANDIDATES_2026-12-30.json"

def validate() -> list[str]:
    payload = json.loads(REGISTRY.read_text(encoding="utf-8"))
    if payload.get("schemaVersion") != 1:
        raise ValueError("Unsupported Red Bay CC0 registry schema.")
    assets = payload.get("assets")
    if not isinstance(assets, list) or len(assets) < 5:
        raise ValueError("Expected at least five individually reviewed candidates.")
    ids = [asset.get("id") for asset in assets]
    if any(not value for value in ids) or len(set(ids)) != len(ids):
        raise ValueError("Candidate IDs must be present and unique.")
    for asset in assets:
        name = asset.get("name", asset.get("id"))
        if asset.get("license", {}).get("spdx") != "CC0-1.0":
            raise ValueError(f"Candidate is not recorded as CC0-1.0: {name}")
        if not str(asset.get("sourcePage", "")).startswith("https://"):
            raise ValueError(f"Missing HTTPS source evidence URL: {name}")
        if not str(asset.get("license", {}).get("evidenceUrl", "")).startswith("https://"):
            raise ValueError(f"Missing HTTPS license evidence URL: {name}")
        if asset.get("status") != "DISCOVERED_NOT_DOWNLOADED":
            raise ValueError(f"Unreviewed source lifecycle state for {name}")
        if asset.get("downloaded") is not False or asset.get("imported") is not False:
            raise ValueError(f"Shortlist must not overstate source download/import state: {name}")
        if asset.get("runtimePromotionAllowed") is not False:
            raise ValueError(f"Candidate cannot be runtime-approved by the shortlist: {name}")
        lods = asset.get("lods", [])
        if lods:
            levels = [int(lod["level"]) for lod in lods]
            triangles = [int(lod["triangles"]) for lod in lods]
            if levels != sorted(set(levels)) or any(count <= 0 for count in triangles):
                raise ValueError(f"Malformed LOD inventory: {name}")
    return [
        f"PASS: {len(assets)} CC0 candidates have unique IDs and source/license evidence.",
        "PASS: all candidates remain not-downloaded, not-imported and blocked from runtime promotion.",
        "LIMIT: this validates provenance records only; it does not verify binary checksums or import assets.",
    ]

if __name__ == "__main__":
    for item in validate():
        print(item)
