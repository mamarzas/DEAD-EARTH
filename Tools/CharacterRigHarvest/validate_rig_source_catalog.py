#!/usr/bin/env python3
"""Validate DEAD-EARTH rig-source provenance, GLB skin structure and seed manifests.

This is a static intake gate only. It never grants Unity, visual, legal-release,
PlayMode, or Android production approval.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import re
import struct
import sys
from pathlib import Path
from typing import Any

HEX40 = re.compile(r"^[0-9a-f]{40}$")
JSON_CHUNK = 0x4E4F534A


def validate_catalog(doc: dict[str, Any]) -> list[str]:
    errors: list[str] = []
    if doc.get("schemaVersion") != 1:
        errors.append("schemaVersion must be 1")
    sources = doc.get("sources")
    audits = doc.get("binaryAudits")
    if not isinstance(sources, list) or not sources:
        errors.append("sources must be a non-empty array")
        sources = []
    if not isinstance(audits, list):
        errors.append("binaryAudits must be an array")
        audits = []
    by_id: dict[str, dict[str, Any]] = {}
    for i, source in enumerate(sources):
        label = f"sources[{i}]"
        if not isinstance(source, dict):
            errors.append(f"{label} must be an object")
            continue
        sid = source.get("id")
        repo = source.get("repository")
        license_info = source.get("assetLicense")
        if not isinstance(sid, str) or not sid or sid in by_id:
            errors.append(f"{label}.id is missing or duplicated")
            continue
        by_id[sid] = source
        if not isinstance(repo, dict) or not isinstance(repo.get("fullName"), str):
            errors.append(f"{label}.repository.fullName is required")
        elif not isinstance(repo.get("commit"), str) or not HEX40.fullmatch(repo["commit"]):
            errors.append(f"{label}.repository.commit must be a pinned 40-char SHA")
        if not isinstance(license_info, dict) or not isinstance(license_info.get("redistributionAllowed"), bool):
            errors.append(f"{label}.assetLicense needs an explicit redistributionAllowed decision")
        if isinstance(license_info, dict) and license_info.get("redistributionAllowed") is True and license_info.get("state") in {"unknown", "restricted", "review_required"}:
            errors.append(f"{label} allows redistribution despite an unresolved/restricted license")
        if source.get("runtimeApproval") != "not_approved":
            errors.append(f"{label}.runtimeApproval must remain not_approved")
    model_ids: set[str] = set()
    for i, model in enumerate(audits):
        label = f"binaryAudits[{i}]"
        if not isinstance(model, dict):
            errors.append(f"{label} must be an object")
            continue
        mid = model.get("id")
        if not isinstance(mid, str) or not mid or mid in model_ids:
            errors.append(f"{label}.id is missing or duplicated")
        else:
            model_ids.add(mid)
        if model.get("sourceId") not in by_id:
            errors.append(f"{label}.sourceId does not resolve")
        if not isinstance(model.get("sourcePath"), str) or not model["sourcePath"].endswith(".glb"):
            errors.append(f"{label}.sourcePath must identify a GLB")
        if not isinstance(model.get("sourceBlobSha"), str) or not HEX40.fullmatch(model["sourceBlobSha"]):
            errors.append(f"{label}.sourceBlobSha must be a Git blob SHA")
        if not isinstance(model.get("rigged"), bool):
            errors.append(f"{label}.rigged must be boolean")
        if model.get("productionApproval") is not False:
            errors.append(f"{label}.productionApproval must be false")
        metrics = model.get("metrics")
        if not isinstance(metrics, dict):
            errors.append(f"{label}.metrics is required")
        elif model.get("rigged") is True and (metrics.get("skinJointCount", 0) <= 0 or metrics.get("skinnedPrimitiveCount", 0) <= 0):
            errors.append(f"{label} is marked rigged without a skin and weighted primitive")
    variant = doc.get("variantProgram")
    if not isinstance(variant, dict):
        errors.append("variantProgram is required")
    else:
        if variant.get("targetSeedCount") != 1000:
            errors.append("variantProgram.targetSeedCount must be 1000")
        if variant.get("generatedModelCount") != 0:
            errors.append("variantProgram.generatedModelCount must remain 0 until real exports exist")
        if variant.get("rigStrategy") != "shared_skeleton_variants":
            errors.append("variantProgram must use shared_skeleton_variants")
    return errors


def validate_seed_manifest(doc: dict[str, Any]) -> list[str]:
    errors: list[str] = []
    entries = doc.get("entries")
    if doc.get("schemaVersion") != 1 or not isinstance(entries, list):
        return ["seed manifest schema or entries are invalid"]
    if doc.get("entryColumns") != ["id", "seed", "factionPool"]:
        errors.append("entryColumns must be id, seed, factionPool")
    if doc.get("targetSeedCount") != len(entries):
        errors.append("targetSeedCount does not match entries")
    if doc.get("generatedModelCount") != 0 or doc.get("status") != "seed_only_no_mesh_exported" or doc.get("generatedAssetPath") is not None:
        errors.append("seed manifest must not claim exported models or paths")
    if doc.get("requiresArchetypeReview") is not True:
        errors.append("archetype review must remain required")
    ids: set[str] = set()
    seeds: set[int] = set()
    factions = {"BLACKTIDE", "SURVIVORS"}
    for i, row in enumerate(entries):
        if not isinstance(row, list) or len(row) != 3:
            errors.append(f"entries[{i}] must be [id, seed, factionPool]")
            continue
        rid, seed, faction = row
        if not isinstance(rid, str) or rid in ids:
            errors.append(f"entries[{i}] has a missing or duplicate id")
        ids.add(rid)
        if not isinstance(seed, int) or isinstance(seed, bool) or seed <= 0 or seed in seeds:
            errors.append(f"entries[{i}] has a non-positive or duplicate seed")
        seeds.add(seed)
        if faction not in factions:
            errors.append(f"entries[{i}] has an unsupported faction pool")
    if len(entries) == 1000:
        counts = {name: sum(1 for row in entries if isinstance(row, list) and len(row) == 3 and row[2] == name) for name in factions}
        if counts != {"BLACKTIDE": 740, "SURVIVORS": 260}:
            errors.append(f"1000-seed faction allocation must be 740/260, got {counts}")
    return errors


def inspect_glb(path: Path, *, max_bones: int = 90, max_triangles: int = 45000, max_materials: int = 4) -> dict[str, Any]:
    data = path.read_bytes()
    if len(data) < 20 or data[:4] != b"glTF":
        raise ValueError("invalid or truncated GLB header")
    version, declared = struct.unpack_from("<II", data, 4)
    if version != 2 or declared != len(data):
        raise ValueError("GLB must be version 2 and declared length must match file size")
    offset = 12
    doc = None
    chunks: list[str] = []
    while offset + 8 <= len(data):
        length, kind = struct.unpack_from("<II", data, offset)
        end = offset + 8 + length
        if end > len(data):
            raise ValueError("GLB chunk exceeds file boundary")
        chunks.append(hex(kind))
        if kind == JSON_CHUNK:
            doc = json.loads(data[offset + 8:end].decode("utf-8").rstrip("\x00 \t\r\n"))
            break
        offset = end
    if not isinstance(doc, dict) or not str(doc.get("asset", {}).get("version", "")).startswith("2"):
        raise ValueError("GLB JSON chunk or glTF 2.x asset metadata is missing")
    accessors = doc.get("accessors", [])
    nodes = doc.get("nodes", [])
    skins = doc.get("skins", [])
    materials = doc.get("materials", [])
    animations = doc.get("animations", [])
    vertex_count = triangle_count = weighted = malformed = extra_sets = 0
    unsupported_modes = 0

    def accessor_count(index: Any) -> int:
        if not isinstance(index, int) or isinstance(index, bool) or index < 0 or index >= len(accessors):
            return 0
        count = accessors[index].get("count", 0)
        return count if isinstance(count, int) and count >= 0 else 0

    for mesh in doc.get("meshes", []):
        for primitive in mesh.get("primitives", []):
            attrs = primitive.get("attributes", {})
            positions = accessor_count(attrs.get("POSITION"))
            vertex_count += positions
            indices = accessor_count(primitive.get("indices")) if "indices" in primitive else positions
            mode = primitive.get("mode", 4)
            if mode == 4:
                triangle_count += indices // 3
            elif mode in (5, 6):
                triangle_count += max(0, indices - 2)
            else:
                unsupported_modes += 1
            j0, w0 = "JOINTS_0" in attrs, "WEIGHTS_0" in attrs
            if j0 != w0:
                malformed += 1
            elif j0 and w0:
                weighted += 1
                if accessor_count(attrs["JOINTS_0"]) != positions or accessor_count(attrs["WEIGHTS_0"]) != positions:
                    malformed += 1
            if "JOINTS_1" in attrs or "WEIGHTS_1" in attrs:
                extra_sets += 1

    invalid_joint_refs = 0
    skin_counts: list[int] = []
    for skin in skins:
        joints = skin.get("joints", [])
        skin_counts.append(len(joints) if isinstance(joints, list) else 0)
        if not isinstance(joints, list) or any(not isinstance(j, int) or j < 0 or j >= len(nodes) for j in joints):
            invalid_joint_refs += 1
    skinned_nodes = sum(1 for node in nodes if isinstance(node, dict) and isinstance(node.get("skin"), int) and isinstance(node.get("mesh"), int))
    structural_errors: list[str] = []
    warnings: list[str] = []
    if not skins:
        structural_errors.append("no_skin")
    if not weighted:
        structural_errors.append("no_skin_weights")
    if malformed:
        structural_errors.append("malformed_skin_weight_attributes")
    if extra_sets:
        structural_errors.append("more_than_four_influence_channels")
    if invalid_joint_refs:
        structural_errors.append("invalid_skin_joint_references")
    if not skinned_nodes:
        structural_errors.append("no_skinned_node_reference")
    if max(skin_counts, default=0) > max_bones:
        structural_errors.append("bone_limit_exceeded")
    if triangle_count > max_triangles:
        warnings.append("triangle_budget_exceeded")
    if len(materials) > max_materials:
        warnings.append("material_slot_budget_exceeded")
    if not animations:
        warnings.append("no_animation_clips")
    if unsupported_modes:
        warnings.append("non_triangle_primitive_modes_present")
    return {
        "path": str(path),
        "sha256": hashlib.sha256(data).hexdigest(),
        "bytes": len(data),
        "glbVersion": version,
        "vertexCount": vertex_count,
        "triangleCount": triangle_count,
        "nodeCount": len(nodes),
        "skinCount": len(skins),
        "skinJointCounts": skin_counts,
        "maxSkinJointCount": max(skin_counts, default=0),
        "skinnedPrimitiveCount": weighted,
        "skinnedNodeCount": skinned_nodes,
        "animationCount": len(animations),
        "materialCount": len(materials),
        "imageCount": len(doc.get("images", [])),
        "textureCount": len(doc.get("textures", [])),
        "extraInfluenceSetCount": extra_sets,
        "malformedWeightPairCount": malformed,
        "structuralErrors": structural_errors,
        "warnings": warnings,
        "meetsStaticRigGate": not structural_errors and skinned_nodes > 0,
        "productionApproved": False,
        "chunkTypes": chunks,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--catalog", type=Path)
    parser.add_argument("--variant-seeds", type=Path)
    parser.add_argument("--inspect-glb", type=Path)
    parser.add_argument("--max-bones", type=int, default=90)
    parser.add_argument("--max-triangles", type=int, default=45000)
    parser.add_argument("--max-materials", type=int, default=4)
    args = parser.parse_args()
    failed = False
    if args.catalog:
        doc = json.loads(args.catalog.read_text(encoding="utf-8"))
        errors = validate_catalog(doc)
        report = {"catalog": str(args.catalog), "sourceCount": len(doc.get("sources", [])), "binaryAuditCount": len(doc.get("binaryAudits", [])), "errors": errors, "valid": not errors}
        print(json.dumps(report, indent=2))
        failed |= bool(errors)
    if args.variant_seeds:
        doc = json.loads(args.variant_seeds.read_text(encoding="utf-8"))
        errors = validate_seed_manifest(doc)
        report = {"variantSeedManifest": str(args.variant_seeds), "seedCount": len(doc.get("entries", [])), "errors": errors, "valid": not errors}
        print(json.dumps(report, indent=2))
        failed |= bool(errors)
    if args.inspect_glb:
        report = inspect_glb(args.inspect_glb, max_bones=args.max_bones, max_triangles=args.max_triangles, max_materials=args.max_materials)
        print(json.dumps(report, indent=2))
        failed |= not report["meetsStaticRigGate"]
    if not (args.catalog or args.variant_seeds or args.inspect_glb):
        parser.error("provide --catalog, --variant-seeds and/or --inspect-glb")
    return 1 if failed else 0


if __name__ == "__main__":
    raise SystemExit(main())
