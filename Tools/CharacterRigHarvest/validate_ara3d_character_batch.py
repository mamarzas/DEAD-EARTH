#!/usr/bin/env python3
"""Validate a generated Ara 3D Gen character batch before Git LFS intake.

Static acceptance only: this does not certify Unity Humanoid deformation,
visual quality, animation semantics, prefab integration, or Android runtime.
"""
from __future__ import annotations

import argparse
import hashlib
import io
import json
import struct
import sys
from pathlib import Path
from typing import Any

from PIL import Image

from validate_rig_source_catalog import inspect_glb

EXPECTED = {
    "bt-01-scout": {"model": "BT_Scout", "faction": "BLACKTIDE", "role": "Scout", "preset": "The Soldier"},
    "bt-02-rifleman": {"model": "BT_Rifleman", "faction": "BLACKTIDE", "role": "Rifleman", "preset": "The Soldier"},
    "bt-03-lookout": {"model": "BT_Lookout", "faction": "BLACKTIDE", "role": "Lookout", "preset": "The Soldier"},
    "sv-07-radio-amateur": {"model": "SV_RadioAmateur", "faction": "SURVIVORS", "role": "Radio Amateur", "preset": "The Wasteland Survivor"},
}
MAX_BONES = 90
MOBILE_TARGET_TRIANGLES = 45000
MOBILE_HARD_LIMIT_TRIANGLES = 60000
MAX_SOURCE_INTAKE_TRIANGLES = 90000
MAX_MATERIALS = 32
MOBILE_TARGET_MATERIALS = 4
MOBILE_HARD_LIMIT_MATERIALS = 8
MAX_TEXTURE_DIMENSION = 2048
MAX_HIGH_SOURCE_TEXTURE_DIMENSION = 8192
MAX_HIGH_SOURCE_TRIANGLES = 250000
MAX_HIGH_SOURCE_MATERIALS = 32


class BatchValidationError(RuntimeError):
    pass


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def read_glb_chunks(path: Path) -> tuple[dict[str, Any], bytes]:
    data = path.read_bytes()
    if len(data) < 20 or data[:4] != b"glTF":
        raise BatchValidationError(f"{path}: invalid GLB header")
    version, declared_length = struct.unpack_from("<II", data, 4)
    if version != 2 or declared_length != len(data):
        raise BatchValidationError(f"{path}: invalid GLB v2 length/version")
    offset = 12
    document = None
    binary = b""
    while offset + 8 <= len(data):
        length, chunk_type = struct.unpack_from("<II", data, offset)
        offset += 8
        end = offset + length
        if end > len(data):
            raise BatchValidationError(f"{path}: truncated GLB chunk")
        chunk = data[offset:end]
        if chunk_type == 0x4E4F534A:
            document = json.loads(chunk.decode("utf-8").rstrip(" \t\r\n\x00"))
        elif chunk_type == 0x004E4942:
            binary = chunk
        offset = end
    if not isinstance(document, dict):
        raise BatchValidationError(f"{path}: missing JSON chunk")
    return document, binary


def image_dimensions(path: Path, document: dict[str, Any], binary: bytes, max_dimension: int = MAX_TEXTURE_DIMENSION) -> list[dict[str, Any]]:
    rows: list[dict[str, Any]] = []
    views = document.get("bufferViews", [])
    for index, image in enumerate(document.get("images", [])):
        raw: bytes | None = None
        mime = image.get("mimeType", "")
        if isinstance(image.get("bufferView"), int):
            view_index = image["bufferView"]
            if view_index < 0 or view_index >= len(views):
                raise BatchValidationError(f"{path}: image {index} references missing bufferView")
            view = views[view_index]
            start = int(view.get("byteOffset", 0))
            size = int(view.get("byteLength", 0))
            raw = binary[start:start + size]
            if len(raw) != size:
                raise BatchValidationError(f"{path}: image {index} bufferView is truncated")
        elif isinstance(image.get("uri"), str):
            uri = image["uri"]
            if uri.startswith("data:") and "," in uri:
                import base64
                header, payload = uri.split(",", 1)
                mime = header[5:].split(";", 1)[0]
                raw = base64.b64decode(payload)
            else:
                external = (path.parent / uri).resolve()
                if not external.is_file():
                    raise BatchValidationError(f"{path}: external image is missing: {uri}")
                raw = external.read_bytes()
        if raw is None:
            raise BatchValidationError(f"{path}: image {index} has no readable source")
        try:
            with Image.open(io.BytesIO(raw)) as decoded:
                width, height = decoded.size
                actual_format = decoded.format
        except Exception as exc:
            raise BatchValidationError(f"{path}: image {index} cannot be decoded: {exc}") from exc
        if max(width, height) > max_dimension:
            raise BatchValidationError(
                f"{path}: image {index} is {width}x{height}; limit is {max_dimension}px"
            )
        if actual_format not in {"PNG", "JPEG"}:
            raise BatchValidationError(f"{path}: image {index} format {actual_format} is not Android-safe PNG/JPEG")
        rows.append({"index": index, "width": width, "height": height, "format": actual_format, "mimeType": mime})
    if not rows:
        raise BatchValidationError(f"{path}: no embedded texture images were found")
    return rows


def validate_one(root: Path, archetype_id: str) -> dict[str, Any]:
    expected = EXPECTED[archetype_id]
    folder = root / archetype_id
    glb = folder / f"{expected['model']}.glb"
    fbx = folder / f"{expected['model']}.fbx"
    high_glb = folder / "HighSource" / f"{expected['model']}.glb"
    high_fbx = folder / "HighSource" / f"{expected['model']}.fbx"
    recipe = folder / "recipe.ara-character.json"
    medium_metadata = folder / "ARA3D-MEDIUM-METADATA.json"
    high_metadata = folder / "ARA3D-HIGH-METADATA.json"
    for path in (glb, fbx, high_glb, high_fbx, recipe, medium_metadata, high_metadata):
        if not path.is_file():
            raise BatchValidationError(f"{archetype_id}: required output is missing: {path}")
    if glb.stat().st_size < 100_000:
        raise BatchValidationError(f"{glb}: implausibly small GLB payload")
    for path in (fbx, high_glb, high_fbx):
        if path.stat().st_size < 100_000:
            raise BatchValidationError(f"{path}: implausibly small character payload")
    for path in (fbx, high_fbx):
        if not path.read_bytes().startswith(bytes.fromhex("4b617964617261204642582042696e6172792020001a00")):
            raise BatchValidationError(f"{path}: binary FBX signature is invalid")
    recipe_doc = json.loads(recipe.read_text(encoding="utf-8"))
    medium_meta_doc = json.loads(medium_metadata.read_text(encoding="utf-8"))
    high_meta_doc = json.loads(high_metadata.read_text(encoding="utf-8"))
    expected_face_seed = recipe_doc.get("newFace")
    for metadata_doc, detail in ((medium_meta_doc, "medium"), (high_meta_doc, "high")):
        if metadata_doc.get("name") != expected["model"] or metadata_doc.get("detail") != detail:
            raise BatchValidationError(f"{archetype_id}: {detail} export metadata identity/detail mismatch")
        if metadata_doc.get("faceSeed") != expected_face_seed:
            raise BatchValidationError(f"{archetype_id}: {detail} export metadata face seed mismatch")
        if metadata_doc.get("rigType") != "game" or metadata_doc.get("restPose") != "T":
            raise BatchValidationError(f"{archetype_id}: {detail} export did not preserve the game T-pose rig")
        if not isinstance(metadata_doc.get("faceModifierSha256"), str) or len(metadata_doc["faceModifierSha256"]) != 64:
            raise BatchValidationError(f"{archetype_id}: {detail} face morphology hash is missing")
        if metadata_doc.get("clipCount", 0) < 30 or len(metadata_doc.get("clips", [])) != metadata_doc.get("clipCount"):
            raise BatchValidationError(f"{archetype_id}: {detail} curated animation set is incomplete")
        if metadata_doc.get("weaponEmbedded") is not False:
            raise BatchValidationError(f"{archetype_id}: third-party weapon geometry must not be embedded")
    if medium_meta_doc["faceModifierSha256"] != high_meta_doc["faceModifierSha256"]:
        raise BatchValidationError(f"{archetype_id}: high/medium exports do not share the same deterministic face")
    for metadata_doc, paths in (
        (medium_meta_doc, {"glb": glb, "fbx": fbx}),
        (high_meta_doc, {"glb": high_glb, "fbx": high_fbx}),
    ):
        outputs = {Path(row["path"]).suffix.lstrip("."): row for row in metadata_doc.get("files", [])}
        for suffix, path in paths.items():
            row = outputs.get(suffix)
            if not row or row.get("bytes") != path.stat().st_size or row.get("sha256") != sha256(path):
                raise BatchValidationError(f"{archetype_id}: {metadata_doc['detail']} {suffix} export metadata hash/size mismatch")
    if recipe_doc.get("kind") != "ara-character" or recipe_doc.get("preset") != expected["preset"]:
        raise BatchValidationError(f"{recipe}: preset/schema differs from catalogued recipe")
    if recipe_doc.get("params", {}).get("name") != expected["model"]:
        raise BatchValidationError(f"{recipe}: model name does not match canonical baseModelKey")
    if recipe_doc.get("params", {}).get("rig") != "game":
        raise BatchValidationError(f"{recipe}: game rig profile is required")
    if recipe_doc.get("params", {}).get("restPose") != "T":
        raise BatchValidationError(f"{recipe}: T-pose export is required")
    if recipe_doc.get("params", {}).get("faceBones") is not True:
        raise BatchValidationError(f"{recipe}: facial jaw/eye bones are required")
    metrics = inspect_glb(glb, max_bones=MAX_BONES, max_triangles=MAX_SOURCE_INTAKE_TRIANGLES, max_materials=MAX_MATERIALS)
    if not metrics.get("meetsStaticRigGate"):
        raise BatchValidationError(f"{glb}: structural rig gate failed: {metrics.get('structuralErrors')}")
    if metrics.get("maxSkinJointCount", 0) <= 0 or metrics.get("maxSkinJointCount", 0) > MAX_BONES:
        raise BatchValidationError(f"{glb}: skin joint count outside approved static budget")
    if metrics.get("triangleCount", 0) > MAX_SOURCE_INTAKE_TRIANGLES:
        raise BatchValidationError(
            f"{glb}: {metrics.get('triangleCount')} triangles exceeds source-intake cap {MAX_SOURCE_INTAKE_TRIANGLES}"
        )
    if metrics.get("materialCount", 0) > MAX_MATERIALS:
        raise BatchValidationError(f"{glb}: {metrics.get('materialCount')} material slots exceeds {MAX_MATERIALS}")
    if metrics.get("animationCount", 0) < 8:
        raise BatchValidationError(f"{glb}: shooter/locomotion animation set appears incomplete")
    document, binary = read_glb_chunks(glb)
    textures = image_dimensions(glb, document, binary)
    material_names = [
        str(material.get("name", f"Material_{index}"))
        for index, material in enumerate(document.get("materials", []))
    ]
    high_metrics = inspect_glb(high_glb, max_bones=MAX_BONES, max_triangles=MAX_HIGH_SOURCE_TRIANGLES, max_materials=MAX_HIGH_SOURCE_MATERIALS)
    if not high_metrics.get("meetsStaticRigGate"):
        raise BatchValidationError(f"{high_glb}: high-source rig structure failed: {high_metrics.get('structuralErrors')}")
    if high_metrics.get("triangleCount", 0) > MAX_HIGH_SOURCE_TRIANGLES:
        raise BatchValidationError(f"{high_glb}: high-source triangle budget exceeded")
    if high_metrics.get("animationCount", 0) < 8:
        raise BatchValidationError(f"{high_glb}: high-source animation set appears incomplete")
    high_document, high_binary = read_glb_chunks(high_glb)
    high_textures = image_dimensions(high_glb, high_document, high_binary, MAX_HIGH_SOURCE_TEXTURE_DIMENSION)
    high_material_names = [
        str(material.get("name", f"Material_{index}"))
        for index, material in enumerate(high_document.get("materials", []))
    ]
    return {
        "archetypeId": archetype_id,
        "faction": expected["faction"],
        "role": expected["role"],
        "baseModelKey": expected["model"],
        "preset": expected["preset"],
        "sourceRecipe": recipe.name,
        "medium": {
            "metadata": {
                "path": medium_metadata.relative_to(root).as_posix(),
                "sha256": sha256(medium_metadata),
                "heightMetres": medium_meta_doc["heightMetres"],
                "faceSeed": medium_meta_doc["faceSeed"],
                "faceModifierSha256": medium_meta_doc["faceModifierSha256"],
                "clipCount": medium_meta_doc["clipCount"],
            },
        },
        "glb": {
            "path": glb.relative_to(root).as_posix(),
            "bytes": glb.stat().st_size,
            "sha256": sha256(glb),
            "metrics": metrics,
            "materialNames": material_names,
            "textures": textures,
        },
        "fbx": {
            "path": fbx.relative_to(root).as_posix(),
            "bytes": fbx.stat().st_size,
            "sha256": sha256(fbx),
            "binarySignature": "PASS",
        },
        "highSource": {
            "metadata": {
                "path": high_metadata.relative_to(root).as_posix(),
                "sha256": sha256(high_metadata),
                "heightMetres": high_meta_doc["heightMetres"],
                "faceSeed": high_meta_doc["faceSeed"],
                "faceModifierSha256": high_meta_doc["faceModifierSha256"],
                "clipCount": high_meta_doc["clipCount"],
            },
            "status": "reference_and_bake_source_only_not_mobile_runtime",
            "glb": {
                "path": high_glb.relative_to(root).as_posix(),
                "bytes": high_glb.stat().st_size,
                "sha256": sha256(high_glb),
                "metrics": high_metrics,
                "materialNames": high_material_names,
                "textures": high_textures,
            },
            "fbx": {
                "path": high_fbx.relative_to(root).as_posix(),
                "bytes": high_fbx.stat().st_size,
                "sha256": sha256(high_fbx),
                "binarySignature": "PASS",
            },
        },
        "mobileBudgetReview": {
            "targetTriangles": MOBILE_TARGET_TRIANGLES,
            "runtimeHardLimitTriangles": MOBILE_HARD_LIMIT_TRIANGLES,
            "sourceIntakeHardLimitTriangles": MAX_SOURCE_INTAKE_TRIANGLES,
            "measuredTriangles": metrics.get("triangleCount", 0),
            "targetMaterials": MOBILE_TARGET_MATERIALS,
            "runtimeHardLimitMaterials": MOBILE_HARD_LIMIT_MATERIALS,
            "sourceIntakeHardLimitMaterials": MAX_MATERIALS,
            "measuredMaterials": metrics.get("materialCount", 0),
            "triangleStatus": (
                "within_mobile_target"
                if metrics.get("triangleCount", 0) <= MOBILE_TARGET_TRIANGLES
                else "within_runtime_hard_limit_but_requires_lod_device_profile"
                if metrics.get("triangleCount", 0) <= MOBILE_HARD_LIMIT_TRIANGLES
                else "source_only_requires_retopology_before_runtime"
            ),
            "materialStatus": (
                "within_mobile_target"
                if metrics.get("materialCount", 0) <= MOBILE_TARGET_MATERIALS
                else "within_runtime_hard_limit_but_requires_draw_call_profile"
                if metrics.get("materialCount", 0) <= MOBILE_HARD_LIMIT_MATERIALS
                else "source_only_requires_material_atlas_or_section_merge_before_runtime"
            ),
            "requiresRetopology": metrics.get("triangleCount", 0) > MOBILE_HARD_LIMIT_TRIANGLES,
            "requiresMaterialAtlas": metrics.get("materialCount", 0) > MOBILE_HARD_LIMIT_MATERIALS,
        },
        "status": "quarantined_candidate_not_unity_imported",
        "productionApproval": False,
    }


def validate_batch(root: Path, archetypes: list[str]) -> dict[str, Any]:
    if len(archetypes) != len(set(archetypes)):
        raise BatchValidationError("duplicate archetype IDs were requested")
    if not archetypes:
        raise BatchValidationError("no character archetypes were requested")
    rows = [validate_one(root, key) for key in archetypes]
    manifest = {
        "schemaVersion": 1,
        "manifestId": "dead-earth-ara3d-human-candidate-batch-v1",
        "generator": {
            "name": "Ara 3D Gen deterministic exporter",
            "npmPackage": "ara3d",
            "version": "0.34.0",
            "codeLicense": "MIT",
            "characterDataLicense": "CC0-1.0 MakeHuman-derived data",
            "sourceRepository": "https://github.com/olatunde85/3d-gen",
            "sourceCommit": "82fbaaa689d6b94fea5c05fda8edea6372c523be",
            "rig": "game / 65-bone Mixamo-compatible / Unity Humanoid",
            "animationClipCount": 41,
            "animationGroups": ["locomotion", "rifle combat", "cover", "reactions", "interactions"],
            "rootMotion": False,
        },
        "project": "DEAD-EARTH",
        "targetPipeline": "Unity 6000.7.1f1 / URP 17.7.0 / Android",
        "acceptedStaticBudgets": {
            "maxBones": MAX_BONES,
            "targetTrianglesPerLod0": MOBILE_TARGET_TRIANGLES,
            "runtimeHardLimitTriangles": MOBILE_HARD_LIMIT_TRIANGLES,
            "sourceIntakeHardLimitTriangles": MAX_SOURCE_INTAKE_TRIANGLES,
            "maxHighSourceTriangles": MAX_HIGH_SOURCE_TRIANGLES,
            "targetMaterialSlotsForRuntime": MOBILE_TARGET_MATERIALS,
            "hardLimitMaterialSlotsForRuntime": MOBILE_HARD_LIMIT_MATERIALS,
            "maxMaterialSlotsForSourceIntake": MAX_MATERIALS,
            "maxTextureDimension": MAX_TEXTURE_DIMENSION,
            "maxHighSourceTextureDimension": MAX_HIGH_SOURCE_TEXTURE_DIMENSION,
        },
        "candidateCount": len(rows),
        "productionApprovedCount": 0,
        "assets": rows,
        "warnings": [
            "Static GLB structure and binary FBX signatures are validated; Unity Humanoid mapping has not yet been imported.",
            "No visual, facial likeness, deformation, weapon-grip, animator, LOD, Android, GPU or CPU acceptance is claimed.",
            "The 45k triangle mobile target and 60k runtime hard limit are separate from the 90k source-intake ceiling; any candidate above 60k remains source-only until retopology and Android profiling pass.",
            "Four material slots are the preferred mobile target and eight are the runtime hard ceiling; greater source material counts are permitted only in quarantined intake pending texture-atlas/material-section reduction.",
            "Skin Enhancer/SSS, micro-pore inspection, natural imperfection review and skin-material calibration remain required in the Unity Editor.",
            "These models are candidates for the named existing archetypes only; they do not amend lore, dialogue, AI behavior or canonical identity."
        ],
    }
    (root / "ARA3D-ACQUIRED-MANIFEST.v1.json").write_text(
        json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8"
    )
    return manifest


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, required=True)
    parser.add_argument("--archetypes", default=",".join(EXPECTED))
    args = parser.parse_args()
    root = args.root.resolve()
    keys = [item.strip() for item in args.archetypes.split(",") if item.strip()]
    unknown = sorted(set(keys) - set(EXPECTED))
    if unknown:
        parser.error("unknown archetype IDs: " + ", ".join(unknown))
    try:
        manifest = validate_batch(root, keys)
    except (OSError, ValueError, BatchValidationError) as exc:
        print(f"ARA3D CHARACTER BATCH FAILED: {exc}", file=sys.stderr)
        return 1
    print(json.dumps({
        "candidateCount": manifest["candidateCount"],
        "productionApprovedCount": manifest["productionApprovedCount"],
        "manifestPath": str(root / "ARA3D-ACQUIRED-MANIFEST.v1.json"),
        "assets": [
            {
                "archetypeId": x["archetypeId"],
                "triangles": x["glb"]["metrics"]["triangleCount"],
                "triangleStatus": x["mobileBudgetReview"]["triangleStatus"],
                "bones": x["glb"]["metrics"]["maxSkinJointCount"],
                "animations": x["glb"]["metrics"]["animationCount"],
                "materials": x["glb"]["metrics"]["materialCount"],
                "materialStatus": x["mobileBudgetReview"]["materialStatus"],
                "heightMetres": x["medium"]["metadata"]["heightMetres"],
                "highSourceTriangles": x["highSource"]["glb"]["metrics"]["triangleCount"],
                "highSourceMaterials": x["highSource"]["glb"]["metrics"]["materialCount"],
                "highSourceHeightMetres": x["highSource"]["metadata"]["heightMetres"],
                "faceSeed": x["medium"]["metadata"]["faceSeed"],
                "faceMorphologyHash": x["medium"]["metadata"]["faceModifierSha256"],
                "curatedClipCount": x["medium"]["metadata"]["clipCount"],
            }
            for x in manifest["assets"]
        ],
    }, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
