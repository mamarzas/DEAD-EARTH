#!/usr/bin/env python3
"""Fail-closed structural and binary-integrity validator for Red Bay CC0 sources."""
from __future__ import annotations

import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REGISTRY = ROOT / "Documentation/Production/REDBAY_CC0_CANDIDATES_2026-12-30.json"

def _sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()

def validate() -> list[str]:
    payload = json.loads(REGISTRY.read_text(encoding="utf-8"))
    if payload.get("schemaVersion") != 1:
        raise ValueError("Unsupported Red Bay CC0 registry schema.")
    assets = payload.get("assets")
    if not isinstance(assets, list) or len(assets) < 10:
        raise ValueError("Expected at least ten individually reviewed candidates.")
    ids = [asset.get("id") for asset in assets]
    if any(not value for value in ids) or len(set(ids)) != len(ids):
        raise ValueError("Candidate IDs must be present and unique.")
    downloaded = 0
    for asset in assets:
        name = asset.get("name", asset.get("id"))
        if asset.get("license", {}).get("spdx") != "CC0-1.0":
            raise ValueError(f"Candidate is not recorded as CC0-1.0: {name}")
        if not str(asset.get("sourcePage", "")).startswith("https://"):
            raise ValueError(f"Missing HTTPS source evidence URL: {name}")
        if not str(asset.get("license", {}).get("evidenceUrl", "")).startswith("https://"):
            raise ValueError(f"Missing HTTPS license evidence URL: {name}")
        status = asset.get("status")
        is_downloaded = status == "DOWNLOADED_SHA256_VERIFIED"
        if status not in {"DISCOVERED_NOT_DOWNLOADED", "DOWNLOADED_SHA256_VERIFIED"}:
            raise ValueError(f"Unreviewed source lifecycle state for {name}: {status}")
        if asset.get("downloaded") is not is_downloaded:
            raise ValueError(f"Download boolean and lifecycle state disagree: {name}")
        if asset.get("imported") is not False:
            raise ValueError(f"Registry cannot claim Unity import before Editor validation: {name}")
        if asset.get("runtimePromotionAllowed") is not False:
            raise ValueError(f"Candidate cannot be runtime-approved by source ingest: {name}")
        lods = asset.get("lods", [])
        if lods:
            levels = [int(lod["level"]) for lod in lods]
            triangles = [int(lod["triangles"]) for lod in lods]
            if levels != sorted(set(levels)) or any(count <= 0 for count in triangles):
                raise ValueError(f"Malformed LOD inventory: {name}")
        integrity = asset.get("sourceIntegrity")
        if asset.get("format") == "GLB" and not isinstance(integrity, dict):
            raise ValueError(f"GLB candidate has no pinned source-integrity manifest: {name}")
        if integrity is not None:
            files = integrity.get("downloadFiles", [])
            if len(files) != len(lods) or not files:
                raise ValueError(f"Source file/LOD count mismatch: {name}")
            for expected, item in zip(lods, files):
                if int(item.get("lod", -1)) != int(expected["level"]):
                    raise ValueError(f"Source file LOD order mismatch: {name}")
                expected_bytes = int(expected.get("bytes", -1))
                if expected_bytes <= 0 or int(item.get("bytes", -1)) != expected_bytes:
                    raise ValueError(f"Source byte count mismatch: {name}")
                digest = str(item.get("sha256", ""))
                if len(digest) != 64 or any(c not in "0123456789abcdef" for c in digest):
                    raise ValueError(f"Malformed source SHA-256: {name}")
                if digest != str(expected.get("sha256", "")):
                    raise ValueError(f"LOD record SHA-256 mismatch: {name}")
                url = str(item.get("url", ""))
                if not url.startswith("https://tevy.dev/"):
                    raise ValueError(f"Unexpected publisher host for pinned Tevy LOD: {name}")
                if is_downloaded:
                    target = str(asset.get("integrationTarget", ""))
                    relative = Path(target) / f"LOD{int(item['lod'])}.glb"
                    if not target.startswith("Assets/ArtSource/RedBay/CC0/"):
                        raise ValueError(f"Unsafe source import target: {name}")
                    source = ROOT / relative
                    if not source.is_file():
                        raise ValueError(f"Downloaded GLB missing: {relative}")
                    if source.stat().st_size != expected_bytes or _sha256(source) != digest:
                        raise ValueError(f"Downloaded source binary failed size/SHA-256: {relative}")
                    downloaded += 1
        if is_downloaded and asset.get("format") != "GLB":
            raise ValueError(f"Only pinned GLB payloads are currently ingestible: {name}")
    return [
        f"PASS: {len(assets)} CC0 candidates have unique IDs and license/source evidence.",
        f"PASS: {downloaded} downloaded GLB files are binary-verified; remaining candidates are still quarantined as undiscovered payloads.",
        "PASS: no source record claims Unity import or runtime promotion before Editor/device validation."
    ]

if __name__ == "__main__":
    for item in validate():
        print(item)
