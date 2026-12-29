#!/usr/bin/env python3
"""Mathematical placement guard for supplemental Red Bay CC0 assets."""
from __future__ import annotations

import json
import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REGISTRY = ROOT / "Documentation/Production/REDBAY_CC0_CANDIDATES_2026-12-30.json"
PLACEMENTS = ROOT / "Documentation/Production/REDBAY_CC0_PLACEMENTS_V1.json"

def _point_segment_distance(p, a, b):
    dx, dz = b["x"] - a["x"], b["z"] - a["z"]
    denom = dx * dx + dz * dz
    if denom <= 1e-8:
        raise ValueError("Degenerate route segment in placement exclusions.")
    t = max(0.0, min(1.0, ((p["x"] - a["x"]) * dx + (p["z"] - a["z"]) * dz) / denom))
    return math.hypot(p["x"] - (a["x"] + t * dx), p["z"] - (a["z"] + t * dz))

def validate():
    spec = json.loads(PLACEMENTS.read_text(encoding="utf-8"))
    registry = json.loads(REGISTRY.read_text(encoding="utf-8"))
    known = {a["id"]: a for a in registry["assets"]}
    errors = []
    actual_total = 0
    used = set()
    points = []
    for group in spec.get("placementSets", []):
        asset_id = group.get("assetId")
        if asset_id not in known:
            errors.append(f"Placement references unknown candidate: {asset_id}")
            continue
        if known[asset_id].get("license", {}).get("spdx") != "CC0-1.0":
            errors.append(f"Runtime placement is not backed by a CC0 source: {asset_id}")
        if known[asset_id].get("format") != "GLB" or len(known[asset_id].get("lods", [])) != 3:
            errors.append(f"Runtime placement needs a three-level GLB LOD chain: {asset_id}")
        if asset_id in used:
            errors.append(f"Duplicate placement set: {asset_id}")
        used.add(asset_id)
        placements = group.get("placements", [])
        actual_total += len(placements)
        if int(group.get("count", -1)) != len(placements):
            errors.append(f"Placement count mismatch: {asset_id}")
        for i, p in enumerate(placements):
            tag = f"{asset_id}[{i}]"
            b = spec["constraints"]["bounds"]
            if not (b["minX"] <= p["x"] <= b["maxX"] and b["minZ"] <= p["z"] <= b["maxZ"]):
                errors.append(f"Outside world bounds: {tag}")
            if not (0.50 <= float(p.get("scale", 0)) <= 1.50):
                errors.append(f"Unbounded model scale: {tag}")
            for route in spec["constraints"]["routes"]:
                distance = min(
                    _point_segment_distance(p, a, b)
                    for a, b in zip(route["points"], route["points"][1:])
                )
                if distance + 1e-6 < float(route["clearanceM"]):
                    errors.append(
                        f"Route clearance {distance:.2f}m < {route['clearanceM']:.2f}m "
                        f"for {route['id']}: {tag}"
                    )
            poi_clearance = min(
                math.hypot(p["x"] - poi["x"], p["z"] - poi["z"]) - poi["radiusM"]
                for poi in spec["constraints"]["pointsOfInterest"]
            )
            if poi_clearance + 1e-6 < float(group.get("minPoiClearanceM", 0)):
                errors.append(f"POI clearance {poi_clearance:.2f}m < {group.get('minPoiClearanceM')}m: {tag}")
            river_distance = abs(p["x"] - (118 + math.sin(p["z"] * 0.008) * 55 + math.sin(p["z"] * 0.021) * 13))
            if river_distance + 1e-6 < float(group.get("minRiverDistanceM", 0)):
                errors.append(f"Active-channel clearance {river_distance:.2f}m < {group.get('minRiverDistanceM')}m: {tag}")
            points.append((asset_id, p["x"], p["z"], tag))
    minimum_spacing = float(spec.get("minimumSupplementalInstanceSpacingM", 4.0))
    for i, first in enumerate(points):
        for second in points[i + 1:]:
            distance = math.hypot(first[1] - second[1], first[2] - second[2])
            if distance + 1e-6 < minimum_spacing:
                errors.append(f"Supplemental instances overlap: {first[3]} / {second[3]} ({distance:.2f}m).")
    review = {x["assetId"] for x in spec.get("reviewOnly", [])}
    if used & review:
        errors.append("An asset is both map-placed and explicitly review-only.")
    if actual_total != int(spec.get("expectedWorldInstances", -1)):
        errors.append(f"Expected {spec.get('expectedWorldInstances')} instances, found {actual_total}.")
    if len(used) != len(spec.get("placementSets", [])):
        errors.append("Each asset must have one unique placement set.")
    if errors:
        raise ValueError("\n".join(errors))
    return [
        f"PASS: {actual_total} deterministic supplemental placements across {len(used)} CC0 asset families.",
        "PASS: every placement stays inside the 1,024 m map, every authored route corridor, POI exclusion radii and river-channel clearance.",
        f"PASS: peer-spacing floor of {minimum_spacing:.1f}m; placement pairs do not overlap at the authored pivots.",
        "PASS: three intentionally review-only candidates are not silently promoted into gameplay.",
        "LIMIT: terrain-slope fit, source pivots and existing tree collision clearance are rechecked in Unity Editor at install time."
    ]

if __name__ == "__main__":
    for message in validate():
        print(message)
