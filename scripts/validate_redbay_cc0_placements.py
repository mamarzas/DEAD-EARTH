#!/usr/bin/env python3
"""Fail-closed provenance, geometry and hydrated-payload validator for Red Bay CC0 assets.

The registry intentionally contains nine downloaded GLB model families plus two
undownloaded PBR texture candidates. Only the nine GLB families participate in
the current prefab/placement pipeline. This tool validates source metadata,
map constraints and (in CI command mode) the actual 27 hydrated LFS payloads.
It does not replace Unity Editor, PlayMode, visual or device validation.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
import re
import sys
from pathlib import Path
from typing import Any

ROOT = Path(__file__).resolve().parents[1]
REGISTRY = ROOT / "Documentation/Production/REDBAY_CC0_CANDIDATES_2026-12-30.json"
PLACEMENTS = ROOT / "Documentation/Production/REDBAY_CC0_PLACEMENTS_V1.json"

EXPECTED_SCHEMA = 1
EXPECTED_REGISTRY_CANDIDATES = 11
EXPECTED_MODEL_FAMILIES = 9
EXPECTED_UNDOWNLOADED_TEXTURES = 2
EXPECTED_PLACEMENTS = 35
EXPECTED_SOURCE_FILES = 27
EXPECTED_SOURCE_BYTES = 19_582_972
EXPECTED_MAP_EXTENT_M = 1_024.0
EXPECTED_LOD_LEVELS = {0, 1, 2}
EXPECTED_POLICY = {
    "sourceLicense": "CC0-1.0",
    "sourcePayloadMustBeSHA256Verified": True,
    "visualOnly": True,
    "addColliders": False,
    "modifyMissionAnchors": False,
    "modifySaveIds": False,
    "modifyNavMesh": False,
    "doNotReplaceCanonicalHyrcanianSpecies": True,
}
SHA256_RE = re.compile(r"^[0-9a-f]{64}$")
SAFE_ID_RE = re.compile(r"^[a-z0-9]+(?:-[a-z0-9]+)*$")
SAFE_SEGMENT_RE = re.compile(r"^[A-Za-z0-9_-]+$")


class ValidationError(ValueError):
    """Raised when source or placement data violates its production contract."""


def _finite_number(value: Any, label: str) -> float:
    if isinstance(value, bool) or not isinstance(value, (int, float)):
        raise ValidationError(f"{label} must be a finite JSON number.")
    number = float(value)
    if not math.isfinite(number):
        raise ValidationError(f"{label} must be finite; NaN/Infinity is forbidden.")
    return number


def _positive_int(value: Any, label: str) -> int:
    if isinstance(value, bool) or not isinstance(value, int) or value <= 0:
        raise ValidationError(f"{label} must be a positive integer.")
    return value


def _safe_asset_path(value: Any, label: str) -> str:
    if not isinstance(value, str) or not value.startswith("Assets/ArtSource/RedBay/CC0/") or not value.endswith("/"):
        raise ValidationError(f"{label} must remain under Assets/ArtSource/RedBay/CC0/ and end with '/'.")
    if "\\" in value or ":" in value:
        raise ValidationError(f"{label} contains a forbidden path separator or drive marker.")
    parts = value.rstrip("/").split("/")
    if any(not part or part in {".", ".."} or not SAFE_SEGMENT_RE.fullmatch(part) for part in parts):
        raise ValidationError(f"{label} contains an unsafe path segment.")
    return value


def _sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        while chunk := stream.read(1024 * 1024):
            digest.update(chunk)
    return digest.hexdigest()


def verify_payload_file(root: Path, relative_path: str, expected_bytes: int, expected_sha256: str) -> None:
    root = root.resolve()
    candidate = root / relative_path
    cursor = root
    for part in Path(relative_path).parts:
        cursor = cursor / part
        if cursor.is_symlink():
            raise ValidationError(f"Source payload path contains a symlink: {relative_path}")
    resolved = candidate.resolve(strict=True)
    try:
        resolved.relative_to(root)
    except ValueError as exc:
        raise ValidationError(f"Source payload escaped repository root: {relative_path}") from exc
    if not resolved.is_file():
        raise ValidationError(f"Source payload is not a regular file: {relative_path}")
    with resolved.open("rb") as stream:
        header = stream.read(160)
    if header.startswith(b"version https://git-lfs.github.com/spec/v1"):
        raise ValidationError(f"Git LFS pointer was not hydrated: {relative_path}")
    actual_bytes = resolved.stat().st_size
    if actual_bytes != expected_bytes:
        raise ValidationError(
            f"Source byte length mismatch for {relative_path}: {actual_bytes} != {expected_bytes}"
        )
    actual_sha = _sha256_file(resolved)
    if actual_sha != expected_sha256:
        raise ValidationError(
            f"Source SHA-256 mismatch for {relative_path}: {actual_sha} != {expected_sha256}"
        )


def _point_segment_distance(point: dict[str, float], a: dict[str, float], b: dict[str, float]) -> float:
    dx = b["x"] - a["x"]
    dz = b["z"] - a["z"]
    denominator = dx * dx + dz * dz
    if denominator <= 1e-8:
        raise ValidationError("Degenerate zero-length segment found in a route exclusion.")
    t = max(0.0, min(1.0, ((point["x"] - a["x"]) * dx + (point["z"] - a["z"]) * dz) / denominator))
    return math.hypot(point["x"] - (a["x"] + t * dx), point["z"] - (a["z"] + t * dz))


def _obb_has_clearance(
    asset_a: dict[str, Any], placement_a: dict[str, float],
    asset_b: dict[str, Any], placement_b: dict[str, float],
    required_clearance: float = 0.25,
) -> bool:
    """Return whether two rotated source footprints have a separating axis with clearance."""
    dimensions_a = asset_a["dimensionsMeters"]
    dimensions_b = asset_b["dimensionsMeters"]
    angle_a = math.radians(placement_a["yaw"])
    angle_b = math.radians(placement_b["yaw"])
    axes_a = ((math.cos(angle_a), math.sin(angle_a)),
              (-math.sin(angle_a), math.cos(angle_a)))
    axes_b = ((math.cos(angle_b), math.sin(angle_b)),
              (-math.sin(angle_b), math.cos(angle_b)))
    half_a = (dimensions_a["x"] * placement_a["scale"] * 0.5,
              dimensions_a["z"] * placement_a["scale"] * 0.5)
    half_b = (dimensions_b["x"] * placement_b["scale"] * 0.5,
              dimensions_b["z"] * placement_b["scale"] * 0.5)
    center_delta = (placement_b["x"] - placement_a["x"],
                    placement_b["z"] - placement_a["z"])

    def dot(first: tuple[float, float], second: tuple[float, float]) -> float:
        return first[0] * second[0] + first[1] * second[1]

    for axis in (*axes_a, *axes_b):
        center_projection = abs(dot(center_delta, axis))
        radius_a = half_a[0] * abs(dot(axis, axes_a[0])) + half_a[1] * abs(dot(axis, axes_a[1]))
        radius_b = half_b[0] * abs(dot(axis, axes_b[0])) + half_b[1] * abs(dot(axis, axes_b[1]))
        if center_projection - radius_a - radius_b >= required_clearance:
            return True
    return False


def _validate_candidate_registry(
    registry: dict[str, Any],
) -> tuple[dict[str, dict[str, Any]], set[str], int, int]:
    if not isinstance(registry, dict) or registry.get("schemaVersion") != EXPECTED_SCHEMA:
        raise ValidationError(f"Candidate registry schemaVersion must be {EXPECTED_SCHEMA}.")
    assets = registry.get("assets")
    if not isinstance(assets, list) or len(assets) != EXPECTED_REGISTRY_CANDIDATES:
        raise ValidationError(
            f"Expected {EXPECTED_REGISTRY_CANDIDATES} catalog records: nine GLB families and two undownloaded texture candidates."
        )

    known: dict[str, dict[str, Any]] = {}
    model_ids: set[str] = set()
    texture_ids: set[str] = set()
    integration_targets: set[str] = set()
    total_files = 0
    total_bytes = 0

    for index, asset in enumerate(assets):
        label = f"assets[{index}]"
        if not isinstance(asset, dict):
            raise ValidationError(f"{label} must be an object.")
        asset_id = asset.get("id")
        if not isinstance(asset_id, str) or not SAFE_ID_RE.fullmatch(asset_id):
            raise ValidationError(f"{label}.id is not a safe canonical slug.")
        if asset_id in known:
            raise ValidationError(f"Duplicate candidate ID: {asset_id}")
        known[asset_id] = asset

        if not isinstance(asset.get("name"), str) or not asset["name"].strip():
            raise ValidationError(f"{asset_id}: display name is missing.")
        if asset.get("license", {}).get("spdx") != "CC0-1.0":
            raise ValidationError(f"{asset_id}: source is not explicitly recorded as CC0-1.0.")
        source_page = asset.get("sourcePage")
        license_url = asset.get("license", {}).get("evidenceUrl")
        if not isinstance(source_page, str) or not source_page.startswith("https://"):
            raise ValidationError(f"{asset_id}: publisher source page is missing.")
        if not isinstance(license_url, str) or not license_url.startswith("https://"):
            raise ValidationError(f"{asset_id}: license evidence URL is missing.")

        target = _safe_asset_path(asset.get("integrationTarget"), f"{asset_id}.integrationTarget")
        if target in integration_targets:
            raise ValidationError(f"{asset_id}: duplicate source integration target.")
        integration_targets.add(target)

        # The two PBR texture sets are catalog entries only; they have not been
        # acquired, hashed or authorized for import and must remain outside the GLB path.
        if asset.get("format") == "PBR texture set":
            texture_ids.add(asset_id)
            if (asset.get("status") != "DISCOVERED_NOT_DOWNLOADED" or
                    asset.get("downloaded") is not False or
                    asset.get("imported") is not False or
                    asset.get("runtimePromotionAllowed") is not False or
                    any(key in asset for key in ("lods", "sourceIntegrity", "downloadedFiles"))):
                raise ValidationError(
                    f"{asset_id}: undownloaded PBR texture candidates must remain catalog-only."
                )
            continue

        if asset.get("format") != "GLB":
            raise ValidationError(f"{asset_id}: unsupported source format {asset.get('format')!r}.")
        dimensions = asset.get("dimensionsMeters")
        if not isinstance(dimensions, dict):
            raise ValidationError(f"{asset_id}: physical source dimensions are missing.")
        for axis in ("x", "y", "z"):
            if _finite_number(dimensions.get(axis), f"{asset_id}.dimensionsMeters.{axis}") <= 0:
                raise ValidationError(f"{asset_id}: physical source dimensions must be positive.")
        model_ids.add(asset_id)
        if (asset.get("status") != "DOWNLOADED_SHA256_VERIFIED" or
                asset.get("downloaded") is not True or
                asset.get("imported") is not False or
                asset.get("runtimePromotionAllowed") is not False):
            raise ValidationError(f"{asset_id}: GLB lifecycle must remain downloaded/verified but not imported/promoted.")

        lods = asset.get("lods")
        integrity = asset.get("sourceIntegrity")
        downloads = integrity.get("downloadFiles") if isinstance(integrity, dict) else None
        if not isinstance(lods, list) or len(lods) != 3 or not isinstance(downloads, list) or len(downloads) != 3:
            raise ValidationError(f"{asset_id}: exactly three LOD metadata and download records are required.")
        if integrity.get("version") != "v1" or not str(integrity.get("manifestSource", "")).startswith("https://"):
            raise ValidationError(f"{asset_id}: pinned publisher manifest provenance is incomplete.")

        lod_by_level: dict[int, dict[str, Any]] = {}
        for lod_index, lod in enumerate(lods):
            if not isinstance(lod, dict):
                raise ValidationError(f"{asset_id}.lods[{lod_index}] must be an object.")
            level = lod.get("level")
            if isinstance(level, bool) or not isinstance(level, int) or level not in EXPECTED_LOD_LEVELS or level in lod_by_level:
                raise ValidationError(f"{asset_id}: duplicate or unsupported LOD level {level!r}.")
            size = _positive_int(lod.get("bytes"), f"{asset_id}.lod{level}.bytes")
            _positive_int(lod.get("triangles"), f"{asset_id}.lod{level}.triangles")
            digest = lod.get("sha256")
            if not isinstance(digest, str) or not SHA256_RE.fullmatch(digest):
                raise ValidationError(f"{asset_id}.lod{level}: malformed lowercase SHA-256.")
            lod_by_level[level] = lod
            total_files += 1
            total_bytes += size

        download_by_level: dict[int, dict[str, Any]] = {}
        urls: set[str] = set()
        for source_index, source in enumerate(downloads):
            if not isinstance(source, dict):
                raise ValidationError(f"{asset_id}.sourceIntegrity.downloadFiles[{source_index}] must be an object.")
            level = source.get("lod")
            if isinstance(level, bool) or not isinstance(level, int) or level not in EXPECTED_LOD_LEVELS or level in download_by_level:
                raise ValidationError(f"{asset_id}: duplicate or unsupported source LOD {level!r}.")
            size = _positive_int(source.get("bytes"), f"{asset_id}.download.lod{level}.bytes")
            digest = source.get("sha256")
            url = source.get("url")
            if not isinstance(digest, str) or not SHA256_RE.fullmatch(digest):
                raise ValidationError(f"{asset_id}.download.lod{level}: malformed SHA-256.")
            if not isinstance(url, str) or not url.startswith("https://") or url in urls:
                raise ValidationError(f"{asset_id}.download.lod{level}: invalid or duplicate HTTPS source URL.")
            urls.add(url)
            lod = lod_by_level.get(level)
            if lod is None or lod.get("bytes") != size or lod.get("sha256") != digest:
                raise ValidationError(f"{asset_id}: LOD{level} source record disagrees with LOD metadata.")
            download_by_level[level] = source

        if set(lod_by_level) != EXPECTED_LOD_LEVELS or set(download_by_level) != EXPECTED_LOD_LEVELS:
            raise ValidationError(f"{asset_id}: LOD0, LOD1 and LOD2 must each appear exactly once.")
        lod0, lod1, lod2 = (lod_by_level[level] for level in (0, 1, 2))
        if not (lod0["triangles"] > lod1["triangles"] > lod2["triangles"]):
            raise ValidationError(f"{asset_id}: source LOD triangle budgets must decrease monotonically.")
        if not (lod0["bytes"] > lod1["bytes"] > lod2["bytes"]):
            raise ValidationError(f"{asset_id}: source LOD payload bytes must decrease monotonically.")

        downloaded_files = asset.get("downloadedFiles")
        if not isinstance(downloaded_files, list) or len(downloaded_files) != 3:
            raise ValidationError(f"{asset_id}: three committed payload path records are required.")
        seen_paths: set[str] = set()
        for file_record in downloaded_files:
            if not isinstance(file_record, dict):
                raise ValidationError(f"{asset_id}: malformed downloadedFiles record.")
            path = file_record.get("path")
            if not isinstance(path, str) or not path.startswith(target):
                raise ValidationError(f"{asset_id}: downloadedFiles path escapes its declared source target.")
            match = re.fullmatch(re.escape(target) + r"LOD([0-2])\.glb", path)
            if not match:
                raise ValidationError(f"{asset_id}: downloadedFiles path must identify LOD0/1/2.")
            level = int(match.group(1))
            if path in seen_paths:
                raise ValidationError(f"{asset_id}: duplicate downloadedFiles path {path}.")
            seen_paths.add(path)
            source = download_by_level[level]
            expected_path = target + f"LOD{level}.glb"
            if (path != expected_path or
                    file_record.get("bytes") != source["bytes"] or
                    file_record.get("sha256") != source["sha256"] or
                    file_record.get("state") != "DOWNLOADED_VERIFIED"):
                raise ValidationError(f"{asset_id}: downloadedFiles record does not match pinned LOD{level}.")

    if len(model_ids) != EXPECTED_MODEL_FAMILIES or len(texture_ids) != EXPECTED_UNDOWNLOADED_TEXTURES:
        raise ValidationError("Catalog must contain exactly nine verified GLB models and two undistributed PBR texture candidates.")
    if model_ids & texture_ids or len(known) != len(model_ids) + len(texture_ids):
        raise ValidationError("Candidate format classification is inconsistent.")
    if total_files != EXPECTED_SOURCE_FILES or total_bytes != EXPECTED_SOURCE_BYTES:
        raise ValidationError(
            f"Expected {EXPECTED_SOURCE_FILES} model GLBs / {EXPECTED_SOURCE_BYTES} bytes; "
            f"registry contains {total_files} / {total_bytes}."
        )
    return known, model_ids, total_files, total_bytes


def validate_documents(registry: dict[str, Any], spec: dict[str, Any]) -> list[str]:
    """Validate metadata-only contracts; deterministic and safe for mutation tests."""
    known, model_ids, total_files, total_bytes = _validate_candidate_registry(registry)

    if not isinstance(spec, dict) or spec.get("schemaVersion") != EXPECTED_SCHEMA:
        raise ValidationError(f"Placement schemaVersion must be {EXPECTED_SCHEMA}.")
    policy = spec.get("policy")
    if not isinstance(policy, dict):
        raise ValidationError("Placement policy object is missing.")
    for key, expected_value in EXPECTED_POLICY.items():
        if policy.get(key) != expected_value:
            raise ValidationError(f"Placement policy {key!r} must remain {expected_value!r}.")

    constraints = spec.get("constraints")
    if not isinstance(constraints, dict):
        raise ValidationError("Placement constraints object is missing.")
    bounds = constraints.get("bounds")
    if not isinstance(bounds, dict):
        raise ValidationError("World bounds object is missing.")
    min_x = _finite_number(bounds.get("minX"), "bounds.minX")
    max_x = _finite_number(bounds.get("maxX"), "bounds.maxX")
    min_z = _finite_number(bounds.get("minZ"), "bounds.minZ")
    max_z = _finite_number(bounds.get("maxZ"), "bounds.maxZ")
    if min_x >= max_x or min_z >= max_z:
        raise ValidationError("World bounds must have positive X/Z extents.")
    if (not math.isclose(max_x - min_x, EXPECTED_MAP_EXTENT_M, abs_tol=0.01) or
            not math.isclose(max_z - min_z, EXPECTED_MAP_EXTENT_M, abs_tol=0.01)):
        raise ValidationError("Map extents must remain 1,024 m x 1,024 m.")

    routes = constraints.get("routes")
    pois = constraints.get("pointsOfInterest")
    if not isinstance(routes, list) or not routes or not isinstance(pois, list) or not pois:
        raise ValidationError("At least one route exclusion and POI exclusion are required.")

    route_ids: set[str] = set()
    for route_index, route in enumerate(routes):
        if not isinstance(route, dict):
            raise ValidationError(f"routes[{route_index}] must be an object.")
        route_id = route.get("id")
        if not isinstance(route_id, str) or not route_id or route_id in route_ids:
            raise ValidationError(f"routes[{route_index}] has a missing or duplicate ID.")
        route_ids.add(route_id)
        clearance = _finite_number(route.get("clearanceM"), f"route {route_id}.clearanceM")
        if clearance < 0:
            raise ValidationError(f"route {route_id} clearance cannot be negative.")
        points = route.get("points")
        if not isinstance(points, list) or len(points) < 2:
            raise ValidationError(f"route {route_id} needs at least two points.")
        for point_index, point in enumerate(points):
            if not isinstance(point, dict):
                raise ValidationError(f"route {route_id} point {point_index} must be an object.")
            _finite_number(point.get("x"), f"route {route_id} point {point_index}.x")
            _finite_number(point.get("z"), f"route {route_id} point {point_index}.z")
        for a, b in zip(points, points[1:]):
            if math.hypot(b["x"] - a["x"], b["z"] - a["z"]) <= 1e-4:
                raise ValidationError(f"route {route_id} contains a degenerate segment.")

    poi_ids: set[str] = set()
    for poi_index, poi in enumerate(pois):
        if not isinstance(poi, dict):
            raise ValidationError(f"pointsOfInterest[{poi_index}] must be an object.")
        poi_id = poi.get("id")
        if not isinstance(poi_id, str) or not poi_id or poi_id in poi_ids:
            raise ValidationError(f"pointsOfInterest[{poi_index}] has a missing or duplicate ID.")
        poi_ids.add(poi_id)
        _finite_number(poi.get("x"), f"POI {poi_id}.x")
        _finite_number(poi.get("z"), f"POI {poi_id}.z")
        radius = _finite_number(poi.get("radiusM"), f"POI {poi_id}.radiusM")
        if radius < 0:
            raise ValidationError(f"POI {poi_id} radius cannot be negative.")

    groups = spec.get("placementSets")
    review_only = spec.get("reviewOnly")
    if not isinstance(groups, list) or not isinstance(review_only, list):
        raise ValidationError("placementSets and reviewOnly must both be arrays.")
    if len(groups) != 6 or len(review_only) != 3:
        raise ValidationError("Current Red Bay slice requires six placement families and three review-only families.")

    used: set[str] = set()
    placed_points: list[tuple[str, float, float, float, float, str]] = []
    actual_total = 0

    for group_index, group in enumerate(groups):
        if not isinstance(group, dict):
            raise ValidationError(f"placementSets[{group_index}] must be an object.")
        asset_id = group.get("assetId")
        if not isinstance(asset_id, str) or asset_id not in model_ids:
            raise ValidationError(f"Placement must reference a downloaded GLB family, not {asset_id!r}.")
        if asset_id in used:
            raise ValidationError(f"Duplicate placement set: {asset_id}")
        used.add(asset_id)

        asset = known[asset_id]
        if asset["runtimePromotionAllowed"] is not False or asset["imported"] is not False:
            raise ValidationError(f"Source candidate {asset_id} may not self-approve runtime promotion.")

        role = group.get("role")
        if not isinstance(role, str) or not role.strip():
            raise ValidationError(f"{asset_id}: placement role is missing.")
        min_river = _finite_number(group.get("minRiverDistanceM"), f"{asset_id}.minRiverDistanceM")
        min_tree = _finite_number(group.get("minExistingTreeClearanceM"), f"{asset_id}.minExistingTreeClearanceM")
        min_poi = _finite_number(group.get("minPoiClearanceM"), f"{asset_id}.minPoiClearanceM")
        if min(min_river, min_tree, min_poi) < 0:
            raise ValidationError(f"{asset_id}: clearance constraints cannot be negative.")

        placements = group.get("placements")
        if not isinstance(placements, list):
            raise ValidationError(f"{asset_id}: placements must be an array.")
        declared_count = group.get("count")
        if isinstance(declared_count, bool) or declared_count != len(placements):
            raise ValidationError(f"{asset_id}: declared count does not equal actual placement count.")
        actual_total += len(placements)

        for placement_index, placement in enumerate(placements):
            tag = f"{asset_id}[{placement_index}]"
            if not isinstance(placement, dict):
                raise ValidationError(f"{tag}: placement must be an object.")
            x = _finite_number(placement.get("x"), f"{tag}.x")
            z = _finite_number(placement.get("z"), f"{tag}.z")
            yaw = _finite_number(placement.get("yaw"), f"{tag}.yaw")
            scale = _finite_number(placement.get("scale"), f"{tag}.scale")
            if not (min_x <= x <= max_x and min_z <= z <= max_z):
                raise ValidationError(f"{tag}: placement is outside canonical world bounds.")
            if not 0.5 <= scale <= 1.5:
                raise ValidationError(f"{tag}: scale must stay within [0.5, 1.5].")
            if not 0.0 <= yaw < 360.0:
                raise ValidationError(f"{tag}: yaw must be normalized to [0, 360).")

            point = {"x": x, "z": z}
            for route in routes:
                distance = min(
                    _point_segment_distance(point, a, b)
                    for a, b in zip(route["points"], route["points"][1:])
                )
                if distance + 1e-6 < float(route["clearanceM"]):
                    raise ValidationError(
                        f"{tag}: route clearance {distance:.2f}m < {route['clearanceM']:.2f}m at {route['id']}."
                    )

            for poi in pois:
                clearance = math.hypot(x - float(poi["x"]), z - float(poi["z"])) - float(poi["radiusM"])
                if clearance + 1e-6 < min_poi:
                    raise ValidationError(
                        f"{tag}: POI clearance {clearance:.2f}m < {min_poi:.2f}m at {poi['id']}."
                    )

            river_distance = abs(x - (118.0 + math.sin(z * 0.008) * 55.0 + math.sin(z * 0.021) * 13.0))
            if river_distance + 1e-6 < min_river:
                raise ValidationError(
                    f"{tag}: active-channel clearance {river_distance:.2f}m < {min_river:.2f}m."
                )

            placed_points.append((asset_id, x, z, yaw, scale, tag))

    review_ids: set[str] = set()
    for index, review in enumerate(review_only):
        if not isinstance(review, dict):
            raise ValidationError(f"reviewOnly[{index}] must be an object.")
        asset_id = review.get("assetId")
        if not isinstance(asset_id, str) or asset_id not in model_ids:
            raise ValidationError(f"reviewOnly[{index}] must reference an unplaced GLB family.")
        if asset_id in used or asset_id in review_ids:
            raise ValidationError(f"{asset_id}: candidate is duplicated or both placed and review-only.")
        if not isinstance(review.get("reason"), str) or not review["reason"].strip():
            raise ValidationError(f"{asset_id}: review-only reason is required.")
        review_ids.add(asset_id)

    if used | review_ids != model_ids:
        missing = sorted(model_ids - used - review_ids)
        extra = sorted((used | review_ids) - model_ids)
        raise ValidationError(f"All nine GLB families need exactly one map/review disposition; missing={missing}, extra={extra}.")
    if actual_total != EXPECTED_PLACEMENTS or spec.get("expectedWorldInstances") != EXPECTED_PLACEMENTS:
        raise ValidationError(f"Expected {EXPECTED_PLACEMENTS} world placements, found {actual_total}.")

    minimum_spacing = _finite_number(
        spec.get("minimumSupplementalInstanceSpacingM"), "minimumSupplementalInstanceSpacingM"
    )
    if minimum_spacing <= 0:
        raise ValidationError("minimumSupplementalInstanceSpacingM must be positive.")
    for index, first in enumerate(placed_points):
        for second in placed_points[index + 1:]:
            distance = math.hypot(first[1] - second[1], first[2] - second[2])
            if distance + 1e-6 < minimum_spacing:
                raise ValidationError(
                    f"Supplemental instances violate {minimum_spacing:.2f}m peer spacing: "
                    f"{first[5]} / {second[5]} ({distance:.2f}m)."
                )
            placement_a = {"x": first[1], "z": first[2], "yaw": first[3], "scale": first[4]}
            placement_b = {"x": second[1], "z": second[2], "yaw": second[3], "scale": second[4]}
            if not _obb_has_clearance(
                known[first[0]], placement_a, known[second[0]], placement_b, required_clearance=0.25
            ):
                raise ValidationError(
                    f"Supplemental footprints overlap or violate 0.25m clearance: "
                    f"{first[5]} / {second[5]}."
                )

    return [
        f"PASS: nine verified CC0 GLB model families plus two undownloaded PBR texture candidates.",
        f"PASS: {total_files} pinned GLB LODs and {total_bytes:,} source bytes; path/hash/byte records agree.",
        f"PASS: {actual_total} deterministic placements across {len(used)} map families; {len(review_ids)} model families remain review-only.",
        f"PASS: 1,024m x 1,024m world bounds, all route corridors, POI buffers, active-channel clearance, {minimum_spacing:.1f}m peer spacing and 0.25m yaw-aware OBB footprint clearance.",
        "PASS: no candidate self-authorizes runtime promotion; undistributed textures and review-only models remain outside map placement.",
        "LIMIT: Terrain slope, existing Terrain tree overlap, renderer bounds/contact, Unity importer output and visual quality require Unity Editor execution.",
    ]


def validate_payloads(registry: dict[str, Any], project_root: Path = ROOT) -> list[str]:
    verified = 0
    for asset in registry["assets"]:
        if asset.get("format") != "GLB":
            continue
        target = asset["integrationTarget"]
        for source in asset["sourceIntegrity"]["downloadFiles"]:
            relative = target + f"LOD{source['lod']}.glb"
            verify_payload_file(project_root, relative, source["bytes"], source["sha256"])
            verified += 1
    if verified != EXPECTED_SOURCE_FILES:
        raise ValidationError(f"Expected to hash {EXPECTED_SOURCE_FILES} source GLBs, verified {verified}.")
    return [f"PASS: all {verified} hydrated Git LFS GLB payloads match byte lengths and SHA-256."]


def _load_documents() -> tuple[dict[str, Any], dict[str, Any]]:
    return (
        json.loads(REGISTRY.read_text(encoding="utf-8")),
        json.loads(PLACEMENTS.read_text(encoding="utf-8")),
    )


def validate() -> list[str]:
    """Compatibility entry point used by the existing map placement regression suite."""
    registry, spec = _load_documents()
    messages = validate_documents(registry, spec)
    messages.extend(validate_payloads(registry, ROOT))
    return messages


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--metadata-only", action="store_true",
                        help="Validate registry and placement contracts without reading Git LFS payload bytes.")
    args = parser.parse_args()
    try:
        registry, spec = _load_documents()
        messages = validate_documents(registry, spec)
        if not args.metadata_only:
            messages.extend(validate_payloads(registry, ROOT))
        for message in messages:
            print(message)
        return 0
    except (OSError, json.JSONDecodeError, KeyError, TypeError, ValidationError) as exc:
        print(f"RED BAY CC0 VALIDATION FAIL: {exc}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
