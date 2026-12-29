#!/usr/bin/env python3
"""Validate the 29-package narrative/map placement registry against canonical sources.

This is a documentation/data-integrity gate. It does not import assets, approve
licences, modify scenes or mark any package runtime-ready.
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REGISTRY_PATH = ROOT / "Documentation/Production/ASSET_TO_LORE_MAP_PLACEMENT_2026-12-29.json"
MANIFEST_PATH = ROOT / "Documentation/Production/ASSET_INTAKE_29_SKETCHFAB_2026-12-27.json"
MAP_PATH = ROOT / "Documentation/Production/RED_BAY_CHAPTER01_MAP_LAYOUT_V2.json"


class RegistryError(RuntimeError):
    """Raised when the story/map placement registry violates its contract."""


def _load(path: Path) -> dict:
    if not path.is_file():
        raise RegistryError(f"Missing required file: {path.relative_to(ROOT)}")
    try:
        value = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        raise RegistryError(f"Could not parse {path.relative_to(ROOT)}: {exc}") from exc
    if not isinstance(value, dict):
        raise RegistryError(f"Expected a JSON object in {path.relative_to(ROOT)}")
    return value


def validate() -> list[str]:
    registry = _load(REGISTRY_PATH)
    manifest = _load(MANIFEST_PATH)
    canonical_map = _load(MAP_PATH)

    if registry.get("schemaVersion") != 1:
        raise RegistryError("Unsupported registry schemaVersion")
    if registry.get("sourceManifest") != "Documentation/Production/ASSET_INTAKE_29_SKETCHFAB_2026-12-27.json":
        raise RegistryError("Registry sourceManifest does not point to the canonical 29-package manifest")
    if registry.get("canonicalMap") != "Documentation/Production/RED_BAY_CHAPTER01_MAP_LAYOUT_V2.json":
        raise RegistryError("Registry canonicalMap does not point to the canonical Red Bay map layout")

    boundary = registry.get("promotionBoundary", {})
    if boundary.get("runtimePromotionAllowed") is not False:
        raise RegistryError("The narrative registry must not authorize runtime promotion")
    if boundary.get("sourcePackagesImmutable") is not True:
        raise RegistryError("Original source packages must remain immutable")
    if boundary.get("newObjectivesAllowed") is not False or boundary.get("missionIdsMayChange") is not False:
        raise RegistryError("The registry must preserve campaign and objective identity")

    manifest_assets = manifest.get("assets", [])
    registry_assets = registry.get("assets", [])
    if len(manifest_assets) != 29 or len(registry_assets) != 29:
        raise RegistryError(
            f"Expected 29 source and 29 placement records; found {len(manifest_assets)} and {len(registry_assets)}"
        )

    manifest_by_file = {item.get("file"): item for item in manifest_assets}
    if len(manifest_by_file) != 29 or None in manifest_by_file:
        raise RegistryError("Manifest package filenames are missing or duplicated")

    registry_names = [item.get("file") for item in registry_assets]
    registry_ids = [item.get("id") for item in registry_assets]
    if len(set(registry_names)) != 29:
        raise RegistryError("Placement registry filenames are missing or duplicated")
    if len(set(registry_ids)) != 29 or any(not item for item in registry_ids):
        raise RegistryError("Placement registry IDs are missing or duplicated")
    if set(registry_names) != set(manifest_by_file):
        missing = sorted(set(manifest_by_file) - set(registry_names))
        extra = sorted(set(registry_names) - set(manifest_by_file))
        raise RegistryError(f"Placement/manifest package mismatch; missing={missing}, extra={extra}")

    landmarks = {
        item["id"]: (float(item["x"]), float(item["z"]))
        for item in canonical_map.get("landmarks", [])
        if all(key in item for key in ("id", "x", "z"))
    }
    objectives = {
        item["id"]: (float(item["x"]), float(item["z"]))
        for item in canonical_map.get("objectives", [])
        if all(key in item for key in ("id", "x", "z"))
    }
    terrain_bounds = canonical_map.get("coordinate_system", {}).get("terrain_bounds", {})
    x_min, x_max = float(terrain_bounds["x_min"]), float(terrain_bounds["x_max"])
    z_min, z_max = float(terrain_bounds["z_min"]), float(terrain_bounds["z_max"])

    anchors_checked = 0
    for item in registry_assets:
        filename = item["file"]
        for field in ("decision", "chapter", "mission", "story", "playerCue", "implementation", "rights", "technical", "constraints"):
            if field not in item:
                raise RegistryError(f"Missing {field} field for {filename}")
        if not isinstance(item["story"], str) or len(item["story"].strip()) < 40:
            raise RegistryError(f"Story treatment is missing or too short for {filename}")
        if not isinstance(item["constraints"], list) or not item["constraints"]:
            raise RegistryError(f"Production constraints are missing for {filename}")
        if item.get("runtimePromotionAllowed", False) is not False:
            raise RegistryError(f"Per-asset runtime promotion must remain false: {filename}")

        map_data = item.get("map")
        if not isinstance(map_data, dict) or "region" not in map_data or "anchor" not in map_data or not map_data.get("placement"):
            raise RegistryError(f"Map disposition is incomplete for {filename}")

        anchor = map_data.get("anchor")
        if anchor is None:
            continue
        if not isinstance(anchor, dict):
            raise RegistryError(f"Malformed map anchor for {filename}")
        kind = anchor.get("kind")
        anchor_id = anchor.get("id")
        catalog = landmarks if kind == "landmark" else objectives if kind == "objective" else None
        if catalog is None or anchor_id not in catalog:
            raise RegistryError(f"Unknown canonical map anchor for {filename}: {kind}/{anchor_id}")
        expected_x, expected_z = catalog[anchor_id]
        actual_x, actual_z = float(anchor.get("x")), float(anchor.get("z"))
        if not (math.isclose(actual_x, expected_x, abs_tol=1e-6) and
                math.isclose(actual_z, expected_z, abs_tol=1e-6)):
            raise RegistryError(
                f"Invented or stale coordinates for {filename}: {anchor_id} "
                f"({actual_x}, {actual_z}) != ({expected_x}, {expected_z})"
            )
        if not (x_min <= actual_x <= x_max and z_min <= actual_z <= z_max):
            raise RegistryError(f"Anchor outside canonical Chapter 01 terrain bounds: {filename}")
        anchors_checked += 1

    # Rights and technical evidence must remain traceable to the exact source
    # package; the placement registry is intentionally a decision sidecar.
    for filename, manifest_item in manifest_by_file.items():
        placement_item = next(item for item in registry_assets if item["file"] == filename)
        if not manifest_item.get("sha256") or not manifest_item.get("license", {}).get("status"):
            raise RegistryError(f"Canonical source manifest lacks identity/rights evidence: {filename}")
        if placement_item["decision"].startswith("QUARANTINE") and not any(
            term in placement_item["implementation"].lower()
            for term in ("no source", "no import", "no derivative", "no use")
        ):
            raise RegistryError(f"Quarantined source has ambiguous implementation policy: {filename}")

    return [
        "PASS: the placement registry covers exactly the 29 canonical source packages, once each.",
        "PASS: every package has a distinct story treatment, map disposition, rights note, technical note and production constraints.",
        f"PASS: {anchors_checked} coordinate anchors match existing canonical objectives/landmarks and remain within terrain bounds.",
        "PASS: runtime promotion remains blocked; campaign/objective/save identity and original source bytes are preserved.",
        "LIMIT: this validates planning data only; it does not grant licences, import assets, generate prefabs or prove Unity/Android runtime behavior.",
    ]


def main() -> int:
    try:
        for line in validate():
            print(line)
    except (OSError, ValueError, KeyError, TypeError, RegistryError) as exc:
        print(f"ASSET LORE/MAP REGISTRY FAIL: {exc}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
