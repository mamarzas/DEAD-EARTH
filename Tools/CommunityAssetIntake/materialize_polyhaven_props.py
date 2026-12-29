#!/usr/bin/env python3
"""Materialize pinned Poly Haven CC0 GLBs into source-only staging.

The tool fails closed on changed upstream identity, hashes, sizes, paths, or
pre-existing conflicting files. It never writes under Assets/ or fabricates
Unity metadata.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import os
import struct
import sys
import tempfile
import time
from pathlib import Path, PurePosixPath
from typing import Any, Callable
from urllib.error import HTTPError, URLError
from urllib.request import Request, urlopen

EXPECTED_SOURCE_REPOSITORY = "je55pr/zombonz"
EXPECTED_SOURCE_COMMIT = "00ab4b23fd9770b6a9f4c7db069b5acd5fb1fb60"
EXPECTED_SOURCE_MANIFEST_BLOB = "8836d152669ab7e894e2d746bccd4e621e042e57"
EXPECTED_CATALOG_ID = "dead-earth-polyhaven-cc0-prop-intake-v1"
EXPECTED_LICENSE = "CC0-1.0"
EXPECTED_PROP_IDS = (
    "metal-jerrycan", "ammo-box", "generator", "crowbar", "wall-lamp",
    "hand-truck", "wheelchair", "crutches", "power-box", "utility-box",
    "dead-tree", "tree-stump", "hospital-bed", "steel-shelves", "office-desk",
    "bench-vice", "cement-bag", "caged-ceiling-light",
)
DEFAULT_CATALOG = Path(__file__).with_name("polyhaven-props.v1.json")
DEFAULT_DESTINATION = Path("AssetStaging/Community/PolyHaven-CC0-Props")
MAX_ASSET_BYTES = 64 * 1024 * 1024
FETCH_TIMEOUT_SECONDS = 45
FETCH_ATTEMPTS = 3


class MaterializationError(RuntimeError):
    """Raised when an upstream identity, integrity, path, or download check fails."""


def git_blob_sha1(data: bytes) -> str:
    header = b"blob " + str(len(data)).encode("ascii") + b"\0"
    return hashlib.sha1(header + data).hexdigest()


def sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def validate_glb_header(data: bytes, label: str) -> None:
    if len(data) < 20 or data[:4] != b"glTF":
        raise MaterializationError(f"{label}: invalid or truncated GLB header")
    version, declared_length = struct.unpack_from("<II", data, 4)
    if version != 2 or declared_length != len(data):
        raise MaterializationError(
            f"{label}: expected GLB v2 with declared length equal to downloaded bytes"
        )


def source_url(model_path: str) -> str:
    pure = PurePosixPath(model_path)
    if pure.is_absolute() or ".." in pure.parts or "\\" in model_path:
        raise MaterializationError(f"Unsafe source path: {model_path!r}")
    if len(pure.parts) != 5 or pure.parts[:3] != ("public", "assets", "props"):
        raise MaterializationError(f"Unexpected source path layout: {model_path!r}")
    if not pure.parts[3] or pure.parts[4] != "model.glb":
        raise MaterializationError(f"Unexpected Poly Haven model filename: {model_path!r}")
    return (
        f"https://raw.githubusercontent.com/{EXPECTED_SOURCE_REPOSITORY}/"
        f"{EXPECTED_SOURCE_COMMIT}/{pure.as_posix()}"
    )


def fetch_source_asset(url: str, expected_bytes: int) -> bytes:
    if not url.startswith("https://raw.githubusercontent.com/"):
        raise MaterializationError(f"Refusing non-pinned raw GitHub URL: {url}")
    if not (20 <= expected_bytes <= MAX_ASSET_BYTES):
        raise MaterializationError(f"Invalid or over-budget source size: {expected_bytes}")

    last_error: Exception | None = None
    for attempt in range(1, FETCH_ATTEMPTS + 1):
        request = Request(
            url,
            headers={
                "User-Agent": "DEAD-EARTH-PolyHaven-CC0-Asset-Intake/1.0",
                "Accept": "application/octet-stream",
            },
        )
        try:
            with urlopen(request, timeout=FETCH_TIMEOUT_SECONDS) as response:
                if getattr(response, "status", 200) != 200:
                    raise MaterializationError("Unexpected HTTP status for source download")
                data = response.read(expected_bytes + 1)
            if len(data) != expected_bytes:
                raise MaterializationError(
                    f"Downloaded {len(data)} bytes; pinned catalog requires {expected_bytes}"
                )
            return data
        except (HTTPError, URLError, TimeoutError, OSError) as exc:
            last_error = exc
            if attempt < FETCH_ATTEMPTS:
                time.sleep(float(attempt))
    raise MaterializationError(
        f"Could not download pinned source after {FETCH_ATTEMPTS} attempts: {last_error}"
    )


def _safe_destination(root: Path, relative: str, asset_id: str) -> Path:
    if not asset_id or any(ch not in "abcdefghijklmnopqrstuvwxyz0123456789-" for ch in asset_id):
        raise MaterializationError(f"Unsafe prop ID: {asset_id!r}")
    if relative != f"{asset_id}/model.glb":
        raise MaterializationError(f"Unexpected destination for {asset_id}: {relative!r}")
    pure = PurePosixPath(relative)
    if pure.is_absolute() or ".." in pure.parts or "\\" in relative:
        raise MaterializationError(f"Unsafe destination path: {relative!r}")
    root = root.resolve()
    target = (root / Path(*pure.parts)).resolve()
    if root not in target.parents:
        raise MaterializationError("Resolved asset destination escapes the staging directory")
    return target


def load_catalog(catalog_path: Path) -> dict[str, Any]:
    try:
        catalog = json.loads(catalog_path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        raise MaterializationError(f"Cannot read catalog {catalog_path}: {exc}") from exc

    required = {
        "id": EXPECTED_CATALOG_ID,
        "sourceRepository": EXPECTED_SOURCE_REPOSITORY,
        "sourceCommit": EXPECTED_SOURCE_COMMIT,
        "sourceManifestBlobSha1": EXPECTED_SOURCE_MANIFEST_BLOB,
        "sourceLicense": EXPECTED_LICENSE,
        "intakeRoot": DEFAULT_DESTINATION.as_posix(),
    }
    for key, expected in required.items():
        if catalog.get(key) != expected:
            raise MaterializationError(f"Catalog {key} does not match the reviewed pin")

    props = catalog.get("props")
    if not isinstance(props, list) or len(props) != len(EXPECTED_PROP_IDS):
        raise MaterializationError("The pinned intake catalog must contain exactly 18 selected props")
    ids = [row.get("id") for row in props if isinstance(row, dict)]
    if len(ids) != 18 or len(set(ids)) != 18 or set(ids) != set(EXPECTED_PROP_IDS):
        raise MaterializationError("Catalog IDs differ from the 18-item reviewed allowlist")
    return catalog


def materialize(
    catalog_path: Path,
    destination_root: Path,
    fetcher: Callable[[str, int], bytes] = fetch_source_asset,
) -> dict[str, Any]:
    catalog = load_catalog(catalog_path)
    destination_root = destination_root.resolve()
    destination_root.mkdir(parents=True, exist_ok=True)

    rows: list[dict[str, Any]] = []
    installed = 0
    already_current = 0

    for item in catalog["props"]:
        asset_id = str(item.get("id", ""))
        if item.get("license") != EXPECTED_LICENSE:
            raise MaterializationError(f"{asset_id}: catalog item is not CC0-1.0")

        model_path = str(item.get("modelPath", ""))
        expected_path = f"public/assets/props/{asset_id}/model.glb"
        expected_bytes = int(item.get("sourceBytes", -1))
        expected_blob = str(item.get("sourceBlobSha1", "")).lower()
        source_page = str(item.get("sourceUrl", ""))
        if model_path != expected_path:
            raise MaterializationError(f"{asset_id}: source path is not pinned to its prop ID")
        if not source_page.startswith("https://polyhaven.com/a/"):
            raise MaterializationError(f"{asset_id}: source page is not an official Poly Haven URL")
        if len(expected_blob) != 40 or any(ch not in "0123456789abcdef" for ch in expected_blob):
            raise MaterializationError(f"{asset_id}: malformed pinned Git blob SHA-1")
        if not (20 <= expected_bytes <= MAX_ASSET_BYTES):
            raise MaterializationError(f"{asset_id}: source size outside the allowed bound")

        target = _safe_destination(destination_root, str(item.get("destination", "")), asset_id)
        target.parent.mkdir(parents=True, exist_ok=True)

        if target.exists():
            data = target.read_bytes()
            if len(data) != expected_bytes or git_blob_sha1(data) != expected_blob:
                raise MaterializationError(
                    f"{target}: existing bytes differ from the pinned source; refusing overwrite"
                )
            validate_glb_header(data, asset_id)
            status = "already_current"
            already_current += 1
        else:
            data = fetcher(source_url(model_path), expected_bytes)
            if len(data) != expected_bytes:
                raise MaterializationError(f"{asset_id}: downloaded byte count changed")
            actual_blob = git_blob_sha1(data)
            if actual_blob != expected_blob:
                raise MaterializationError(
                    f"{asset_id}: Git blob SHA-1 mismatch; expected {expected_blob}, got {actual_blob}"
                )
            validate_glb_header(data, asset_id)
            fd, temp_name = tempfile.mkstemp(
                prefix=f".{asset_id}-", suffix=".glb.tmp", dir=target.parent
            )
            try:
                with os.fdopen(fd, "wb") as stream:
                    stream.write(data)
                    stream.flush()
                    os.fsync(stream.fileno())
                os.replace(temp_name, target)
            except Exception:
                try:
                    os.unlink(temp_name)
                except FileNotFoundError:
                    pass
                raise
            status = "materialized_source_only"
            installed += 1

        rows.append({
            "id": asset_id,
            "destination": target.relative_to(destination_root).as_posix(),
            "status": status,
            "bytes": len(data),
            "gitBlobSha1": git_blob_sha1(data),
            "sha256": sha256(data),
            "sourceUrl": source_page,
            "license": EXPECTED_LICENSE,
        })

    return {
        "schemaVersion": 1,
        "project": "DEAD-EARTH",
        "sourceRepository": EXPECTED_SOURCE_REPOSITORY,
        "sourceCommit": EXPECTED_SOURCE_COMMIT,
        "sourceManifestBlobSha1": EXPECTED_SOURCE_MANIFEST_BLOB,
        "license": EXPECTED_LICENSE,
        "candidateCount": len(rows),
        "installed": installed,
        "alreadyCurrent": already_current,
        "unityImported": 0,
        "runtimeApproved": 0,
        "assets": rows,
        "warnings": [
            "Payloads are materialized in AssetStaging only; they are not Unity-imported or runtime-enabled.",
            "Unity .meta GUIDs must be generated by Unity 6000.7.1f1 after an explicit promotion decision.",
            "Source GLB validation does not certify scale, axes, pivots, UV quality, PBR response, LODs, collision, visual style, or Android performance.",
        ],
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--catalog", type=Path, default=DEFAULT_CATALOG)
    parser.add_argument("--destination", type=Path, default=DEFAULT_DESTINATION)
    parser.add_argument("--report", type=Path, default=None)
    args = parser.parse_args()
    try:
        if args.destination.as_posix() != DEFAULT_DESTINATION.as_posix():
            raise MaterializationError(
                "Destination is locked to the source-only staging path; Unity Assets promotion is separate"
            )
        report = materialize(args.catalog, args.destination)
        report_path = args.report or (args.destination / "MATERIALIZATION-REPORT.v1.json")
        report_path.parent.mkdir(parents=True, exist_ok=True)
        temporary = report_path.with_suffix(report_path.suffix + ".tmp")
        temporary.write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
        temporary.replace(report_path)
        print(json.dumps({
            "candidateCount": report["candidateCount"],
            "installed": report["installed"],
            "alreadyCurrent": report["alreadyCurrent"],
            "unityImported": report["unityImported"],
            "runtimeApproved": report["runtimeApproved"],
            "report": str(report_path),
        }, indent=2))
    except (OSError, ValueError, MaterializationError, json.JSONDecodeError) as exc:
        print(f"POLYHAVEN MATERIALIZATION FAILED: {exc}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
