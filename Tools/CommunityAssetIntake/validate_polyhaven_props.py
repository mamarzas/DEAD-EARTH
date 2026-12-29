#!/usr/bin/env python3
"""Verify pinned, self-contained Poly Haven CC0 GLB prop candidates.

This is a source-integrity and GLB-structure gate. It deliberately does not
approve scale, pivots, collision, visual style, draw calls, LODs, or Unity runtime.
"""
from __future__ import annotations

import base64
import hashlib
import io
import json
import struct
import sys
from pathlib import Path
from typing import Any

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
CATALOG = ROOT / "Tools" / "CommunityAssetIntake" / "polyhaven-props.v1.json"
STAGING_ROOT = Path("AssetStaging/Community/PolyHaven-CC0-Props")
MAX_TEXTURE_DIMENSION = 4096
MAX_SOURCE_TRIANGLES = 1_000_000


class IntakeError(RuntimeError):
    pass


def sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def git_blob_sha1(data: bytes) -> str:
    return hashlib.sha1(b"blob " + str(len(data)).encode("ascii") + b"\0" + data).hexdigest()


def parse_glb(path: Path) -> tuple[dict[str, Any], bytes]:
    raw = path.read_bytes()
    if len(raw) < 20 or raw[:4] != b"glTF":
        raise IntakeError(f"{path}: invalid GLB magic/header")
    version, total_length = struct.unpack_from("<II", raw, 4)
    if version != 2 or total_length != len(raw):
        raise IntakeError(f"{path}: invalid GLB 2.0 version or total length")
    offset = 12
    document: dict[str, Any] | None = None
    binary = b""
    chunk_types: list[int] = []
    while offset < len(raw):
        if offset + 8 > len(raw):
            raise IntakeError(f"{path}: truncated chunk header")
        length, chunk_type = struct.unpack_from("<II", raw, offset)
        offset += 8
        end = offset + length
        if end > len(raw):
            raise IntakeError(f"{path}: chunk extends beyond GLB buffer")
        chunk = raw[offset:end]
        chunk_types.append(chunk_type)
        if chunk_type == 0x4E4F534A:
            if document is not None:
                raise IntakeError(f"{path}: duplicate JSON chunk")
            document = json.loads(chunk.decode("utf-8").rstrip(" \t\r\n\x00"))
        elif chunk_type == 0x004E4942:
            if binary:
                raise IntakeError(f"{path}: multiple BIN chunks are not accepted")
            binary = chunk
        offset = end
    if not isinstance(document, dict) or 0x4E4F534A not in chunk_types:
        raise IntakeError(f"{path}: required JSON chunk missing")
    if len(document.get("buffers", [])) > 1:
        raise IntakeError(f"{path}: more than one buffer is not supported by this intake path")
    declared = document.get("buffers", [])
    if declared and int(declared[0].get("byteLength", -1)) > len(binary):
        raise IntakeError(f"{path}: embedded BIN chunk shorter than declared buffer")
    return document, binary


def verify_images(path: Path, document: dict[str, Any], binary: bytes) -> list[dict[str, Any]]:
    rows: list[dict[str, Any]] = []
    views = document.get("bufferViews", [])
    for idx, image in enumerate(document.get("images", [])):
        raw: bytes | None = None
        uri = image.get("uri")
        if isinstance(image.get("bufferView"), int):
            view_id = image["bufferView"]
            if not (0 <= view_id < len(views)):
                raise IntakeError(f"{path}: image {idx} references missing bufferView")
            view = views[view_id]
            start = int(view.get("byteOffset", 0))
            size = int(view.get("byteLength", 0))
            raw = binary[start:start + size]
            if len(raw) != size:
                raise IntakeError(f"{path}: image {idx} bufferView is truncated")
        elif isinstance(uri, str) and uri.startswith("data:") and "," in uri:
            header, payload = uri.split(",", 1)
            raw = base64.b64decode(payload)
            mime = header[5:].split(";", 1)[0]
        elif isinstance(uri, str):
            raise IntakeError(f"{path}: external image URI is not self-contained: {uri}")
        else:
            raise IntakeError(f"{path}: image {idx} has neither embedded bufferView nor data URI")
        try:
            with Image.open(io.BytesIO(raw)) as decoded:
                width, height = decoded.size
                image_format = decoded.format
                decoded.verify()
        except Exception as exc:
            raise IntakeError(f"{path}: image {idx} failed decode/verify: {exc}") from exc
        if image_format not in {"PNG", "JPEG", "WEBP"}:
            raise IntakeError(f"{path}: image {idx} has unexpected format {image_format}")
        rows.append({
            "index": idx,
            "width": width,
            "height": height,
            "format": image_format,
            "mimeType": image.get("mimeType") or (mime if "mime" in locals() else None),
            "bytes": len(raw),
            "mobileTextureStatus": "within_4k_source_limit" if max(width, height) <= MAX_TEXTURE_DIMENSION else "requires_resize_before_unity",
        })
    return rows


def inspect_geometry(document: dict[str, Any]) -> dict[str, Any]:
    accessors = document.get("accessors", [])
    mesh_count = len(document.get("meshes", []))
    primitive_count = 0
    triangle_count = 0
    non_triangle_modes: list[int] = []
    material_ids: set[int] = set()
    position_accessor_ids: set[int] = set()
    for mesh in document.get("meshes", []):
        for primitive in mesh.get("primitives", []):
            primitive_count += 1
            mode = int(primitive.get("mode", 4))
            if mode != 4:
                non_triangle_modes.append(mode)
            if isinstance(primitive.get("material"), int):
                material_ids.add(primitive["material"])
            position_id = primitive.get("attributes", {}).get("POSITION")
            if not isinstance(position_id, int) or not (0 <= position_id < len(accessors)):
                raise IntakeError("primitive has no valid POSITION accessor")
            position_accessor_ids.add(position_id)
            if isinstance(primitive.get("indices"), int):
                index_id = primitive["indices"]
                if not (0 <= index_id < len(accessors)):
                    raise IntakeError("primitive has invalid index accessor")
                count = int(accessors[index_id].get("count", 0))
            else:
                count = int(accessors[position_id].get("count", 0))
            if mode == 4:
                triangle_count += count // 3
    if not mesh_count or not primitive_count:
        raise IntakeError("GLB contains no drawable mesh primitives")
    bounds = []
    for idx in sorted(position_accessor_ids):
        accessor = accessors[idx]
        minimum, maximum = accessor.get("min"), accessor.get("max")
        if isinstance(minimum, list) and isinstance(maximum, list) and len(minimum) >= 3 and len(maximum) >= 3:
            bounds.append({
                "min": [float(x) for x in minimum[:3]],
                "max": [float(x) for x in maximum[:3]],
                "dimensions": [float(maximum[i]) - float(minimum[i]) for i in range(3)],
            })
    return {
        "meshCount": mesh_count,
        "primitiveCount": primitive_count,
        "triangleCount": triangle_count,
        "materialCount": len(document.get("materials", [])),
        "usedMaterialCount": len(material_ids),
        "imageCount": len(document.get("images", [])),
        "textureCount": len(document.get("textures", [])),
        "skinCount": len(document.get("skins", [])),
        "animationCount": len(document.get("animations", [])),
        "nodeCount": len(document.get("nodes", [])),
        "rawPositionAccessorBounds": bounds,
        "nonTrianglePrimitiveModes": non_triangle_modes,
    }


def validate_all(root: Path) -> dict[str, Any]:
    catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
    props = catalog.get("props", [])
    if len(props) != 18:
        raise IntakeError(f"expected exactly 18 pinned prop candidates, found {len(props)}")
    if len({row["id"] for row in props}) != len(props):
        raise IntakeError("duplicate prop IDs in catalog")
    rows = []
    for item in props:
        asset_id = item["id"]
        path = root / asset_id / "model.glb"
        if not path.is_file():
            raise IntakeError(f"missing candidate file: {path}")
        data = path.read_bytes()
        if len(data) != int(item["sourceBytes"]):
            raise IntakeError(f"{path}: source byte count mismatch")
        object_sha = git_blob_sha1(data)
        if object_sha != item["sourceBlobSha1"]:
            raise IntakeError(f"{path}: source Git blob SHA-1 mismatch")
        glb, binary = parse_glb(path)
        geometry = inspect_geometry(glb)
        if geometry["triangleCount"] <= 0 or geometry["triangleCount"] > MAX_SOURCE_TRIANGLES:
            raise IntakeError(f"{path}: unreasonable triangle count {geometry['triangleCount']}")
        images = verify_images(path, glb, binary)
        extensions = sorted(glb.get("extensionsUsed", []))
        blocked = [x for x in extensions if x in {"EXT_texture_webp", "KHR_draco_mesh_compression"}]
        rows.append({
            "id": asset_id,
            "sourceAssetId": item["sourceAssetId"],
            "path": path.relative_to(root).as_posix(),
            "sourceUrl": item["sourceUrl"],
            "purpose": item["purpose"],
            "intendedDEADEARTHUse": item["intendedDEADEARTHUse"],
            "license": item["license"],
            "sourceCommit": catalog["sourceCommit"],
            "sourceBlobSha1": object_sha,
            "bytes": len(data),
            "sha256": sha256(data),
            "extensionsUsed": extensions,
            "blockedExtensionsForCurrentImporter": blocked,
            "geometry": geometry,
            "images": images,
            "mobileBudgetReview": {
                "triangleTarget": catalog["mobileBudgets"]["triangleBudgetTarget"],
                "materialTarget": catalog["mobileBudgets"]["maxMaterialsTarget"],
                "triangleStatus": "within_target" if geometry["triangleCount"] <= catalog["mobileBudgets"]["triangleBudgetTarget"] else "needs_lod_or_simplification",
                "materialStatus": "within_target" if geometry["materialCount"] <= catalog["mobileBudgets"]["maxMaterialsTarget"] else "needs_material_atlas_or_section_merge",
                "textureStatus": "all_textures_within_4k" if all(x["mobileTextureStatus"] == "within_4k_source_limit" for x in images) else "requires_texture_resize",
            },
            "status": "source_candidate_not_unity_imported",
            "productionApproval": False,
        })
    result = {
        "schemaVersion": 1,
        "manifestId": catalog["id"],
        "project": "DEAD-EARTH",
        "sourceRepository": catalog["sourceRepository"],
        "sourceCommit": catalog["sourceCommit"],
        "sourceManifestPath": catalog["sourceManifestPath"],
        "sourceManifestBlobSha1": catalog["sourceManifestBlobSha1"],
        "license": "CC0-1.0",
        "licenseEvidence": catalog["sourceLicenseEvidence"],
        "candidateCount": len(rows),
        "runtimeApprovedCount": 0,
        "assets": rows,
        "globalWarnings": [
            "All 18 files are original pinned GLB payloads from the Zombonz manifest's Poly Haven per-asset CC0 entries.",
            "No Unity .meta files, GUIDs, Prefabs, Scenes, colliders, LODs or Runtime references are fabricated.",
            "Source geometry bounds are local accessor bounds only; Unity unit scale, axes, pivots and ground contact need Editor verification.",
            "All candidates remain source-only until glTFast 6.21.0 import, URP materials, LOD, collision, draw-call and Android memory profiling pass.",
            "Existing Red Bay barrel, crate, pipe and FieldRadio assets are deliberately excluded to avoid semantic duplication."
        ],
    }
    output = root / "POLYHAVEN-CC0-INTAKE-MANIFEST.v1.json"
    output.write_text(json.dumps(result, indent=2, ensure_ascii=False) + chr(10), encoding="utf-8")
    print(json.dumps({
        "candidateCount": len(rows),
        "runtimeApprovedCount": 0,
        "models": [{
            "id": x["id"],
            "triangles": x["geometry"]["triangleCount"],
            "materials": x["geometry"]["materialCount"],
            "images": x["geometry"]["imageCount"],
            "extensions": x["extensionsUsed"],
            "sha256": x["sha256"],
        } for x in rows],
        "manifest": str(output),
    }, indent=2))
    return result


def main() -> int:
    import argparse
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, required=True)
    args = parser.parse_args()
    root = args.root.resolve()
    try:
        validate_all(root)
    except (OSError, ValueError, KeyError, IntakeError, json.JSONDecodeError) as exc:
        print(f"POLYHAVEN CC0 INTAKE FAILED: {exc}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
