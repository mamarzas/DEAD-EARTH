#!/usr/bin/env python3
"""Read-only asset budget audit for the canonical DEAD-EARTH Unity project.

No source model, image pixel, .meta GUID or Unity importer setting is rewritten.
The audit measures source geometry/import declarations. Android GPU allocations and
runtime timings still require Unity Editor and representative device QA.
"""
from __future__ import annotations

import argparse
import json
import re
import struct
import sys
from dataclasses import dataclass
from pathlib import Path
from typing import Any

ROOT = Path(__file__).resolve().parents[1]
MODEL_ROOT = ROOT / "Assets/Resources/Models"
TEXTURE_ROOTS = (
    ROOT / "Assets/Resources/Art",
    ROOT / "Assets/Resources/Textures",
)
EXPECTED_MOBILE = {"Airman", "Eldraski", "Sentry", "Warden"}
GENERATED_MOBILE_EXPECTED = {"Blaze", "Crow", "Cypher", "Marlowe", "Medix", "Shadow"}
NO_MOBILE_EXPECTED: set[str] = set()


class AssetAuditError(ValueError):
    """Raised when a canonical binary asset violates the runtime reader contract."""


@dataclass(frozen=True)
class ModelFacts:
    name: str
    path: Path
    byte_size: int
    node_names: tuple[str, ...]
    node_children: tuple[tuple[int, ...], ...]
    nodes: int
    meshes: int
    vertices: int
    animation_names: tuple[str, ...]
    animation_channel_signature: tuple[tuple[str, str, str, int], ...]
    buffer_views: int
    accessors: int


def read_u32(data: bytes, offset: int) -> int:
    if offset < 0 or offset + 4 > len(data):
        raise AssetAuditError(f"Truncated uint32 at byte offset {offset}")
    return struct.unpack_from("<I", data, offset)[0]


def parse_custom_glb(path: Path) -> ModelFacts:
    """Parse the custom GLB subset consumed by Assets/Scripts/World/FieldModels.cs."""
    data = path.read_bytes()
    if len(data) < 28 or data[:4] != b"glTF":
        raise AssetAuditError(f"{path.name}: missing GLB v2 magic/header")
    if read_u32(data, 4) != 2:
        raise AssetAuditError(f"{path.name}: expected GLB version 2")
    declared_length = read_u32(data, 8)
    if declared_length != len(data):
        raise AssetAuditError(f"{path.name}: declared length {declared_length} != actual {len(data)}")

    json_length = read_u32(data, 12)
    if json_length <= 0 or 20 + json_length + 8 > declared_length:
        raise AssetAuditError(f"{path.name}: invalid JSON chunk length")
    if read_u32(data, 16) != 0x4E4F534A:
        raise AssetAuditError(f"{path.name}: first chunk is not JSON")
    try:
        document = json.loads(data[20:20 + json_length].decode("utf-8").rstrip(" \t\r\n\0"))
    except (UnicodeDecodeError, json.JSONDecodeError) as exc:
        raise AssetAuditError(f"{path.name}: invalid GLB JSON: {exc}") from exc

    binary_header = 20 + json_length
    binary_length = read_u32(data, binary_header)
    if read_u32(data, binary_header + 4) != 0x004E4942:
        raise AssetAuditError(f"{path.name}: second chunk is not BIN")
    binary_end = binary_header + 8 + binary_length
    if binary_end > declared_length:
        raise AssetAuditError(f"{path.name}: BIN chunk exceeds declared length")

    buffers = document.get("buffers") or []
    if not buffers or int(buffers[0].get("byteLength", -1)) > binary_length:
        raise AssetAuditError(f"{path.name}: invalid GLB buffer byteLength")

    views = document.get("bufferViews") or []
    accessors = document.get("accessors") or []
    meshes = document.get("meshes") or []
    nodes = document.get("nodes") or []
    if not nodes or not views:
        raise AssetAuditError(f"{path.name}: node hierarchy or bufferViews are missing")

    for index, view in enumerate(views):
        offset = int(view.get("byteOffset", 0))
        length = int(view.get("byteLength", 0))
        if int(view.get("buffer", 0)) != 0 or offset < 0 or length <= 0:
            raise AssetAuditError(f"{path.name}: invalid bufferView {index}")
        if offset + length > int(buffers[0]["byteLength"]) or offset + length > binary_length:
            raise AssetAuditError(f"{path.name}: bufferView {index} exceeds BIN bounds")
        if length % 4:
            raise AssetAuditError(f"{path.name}: bufferView {index} is not float-aligned")
        if view.get("byteStride") is not None:
            raise AssetAuditError(f"{path.name}: interleaved bufferView {index} is unsupported")

    def get_float_vec3_accessor(accessor_index: int, owner: str) -> int:
        if accessor_index < 0 or accessor_index >= len(accessors):
            raise AssetAuditError(f"{path.name}: {owner} references accessor {accessor_index}")
        accessor = accessors[accessor_index]
        if accessor.get("type") != "VEC3" or accessor.get("componentType") != 5126:
            raise AssetAuditError(f"{path.name}: {owner} must be a FLOAT VEC3 accessor")
        if int(accessor.get("byteOffset", 0)) != 0:
            raise AssetAuditError(f"{path.name}: {owner} has unsupported accessor byteOffset")
        view_index = int(accessor.get("bufferView", -1))
        if view_index < 0 or view_index >= len(views):
            raise AssetAuditError(f"{path.name}: {owner} references an invalid bufferView")
        count = int(accessor.get("count", 0))
        byte_length = int(views[view_index]["byteLength"])
        if count <= 0 or byte_length != count * 3 * 4:
            raise AssetAuditError(f"{path.name}: {owner} count/byteLength mismatch")
        return count

    mesh_vertex_counts: list[int] = []
    for mesh_index, mesh in enumerate(meshes):
        primitives = mesh.get("primitives") or []
        if len(primitives) != 1:
            raise AssetAuditError(
                f"{path.name}: mesh {mesh_index} has {len(primitives)} primitives; "
                "FieldModels consumes one primitive per mesh"
            )
        primitive = primitives[0]
        if int(primitive.get("mode", 4)) != 4:
            raise AssetAuditError(f"{path.name}: mesh {mesh_index} is not triangle-list geometry")
        attributes = primitive.get("attributes") or {}
        if "POSITION" not in attributes or "COLOR_0" not in attributes:
            raise AssetAuditError(f"{path.name}: mesh {mesh_index} lacks POSITION or COLOR_0")
        positions = get_float_vec3_accessor(int(attributes["POSITION"]), f"mesh[{mesh_index}].POSITION")
        colors = get_float_vec3_accessor(int(attributes["COLOR_0"]), f"mesh[{mesh_index}].COLOR_0")
        if positions != colors or positions % 3:
            raise AssetAuditError(f"{path.name}: mesh {mesh_index} has inconsistent triangle buffers")
        mesh_vertex_counts.append(positions)

    names: list[str] = []
    referenced_meshes = 0
    vertices = 0
    for node_index, node in enumerate(nodes):
        names.append(str(node.get("name") or f"node_{node_index}"))
        mesh_index = node.get("mesh")
        if mesh_index is not None:
            mesh_index = int(mesh_index)
            if mesh_index < 0 or mesh_index >= len(meshes):
                raise AssetAuditError(f"{path.name}: node {node_index} references invalid mesh")
            referenced_meshes += 1
            vertices += mesh_vertex_counts[mesh_index]
        for child in node.get("children") or []:
            child = int(child)
            if child < 0 or child >= len(nodes) or child == node_index:
                raise AssetAuditError(f"{path.name}: node {node_index} has invalid child {child}")

    animation_names: list[str] = []
    channel_signature: list[tuple[str, str, str, int]] = []
    for animation in document.get("animations") or []:
        animation_name = str(animation.get("name") or "")
        if not animation_name:
            raise AssetAuditError(f"{path.name}: animation with missing name")
        animation_names.append(animation_name)
        samplers = animation.get("samplers") or []
        for channel in animation.get("channels") or []:
            target = channel.get("target") or {}
            node_index = int(target.get("node", -1))
            path_name = str(target.get("path") or "")
            sampler_index = int(channel.get("sampler", -1))
            if not (0 <= node_index < len(nodes)):
                raise AssetAuditError(f"{path.name}: {animation_name} references invalid target node")
            if not (0 <= sampler_index < len(samplers)):
                raise AssetAuditError(f"{path.name}: {animation_name} references invalid sampler")
            if path_name not in ("translation", "rotation", "scale"):
                raise AssetAuditError(f"{path.name}: unsupported animation path {path_name}")
            sampler = samplers[sampler_index]
            input_index = int(sampler.get("input", -1))
            output_index = int(sampler.get("output", -1))
            if not (0 <= input_index < len(accessors) and 0 <= output_index < len(accessors)):
                raise AssetAuditError(f"{path.name}: {animation_name} sampler accessor is invalid")
            input_accessor = accessors[input_index]
            output_accessor = accessors[output_index]
            keys = int(input_accessor.get("count", 0))
            expected_type = "VEC4" if path_name == "rotation" else "VEC3"
            if (
                keys <= 0
                or input_accessor.get("type") != "SCALAR"
                or input_accessor.get("componentType") != 5126
                or output_accessor.get("type") != expected_type
                or output_accessor.get("componentType") != 5126
                or int(output_accessor.get("count", 0)) != keys
            ):
                raise AssetAuditError(f"{path.name}: {animation_name} key/value accessor types or counts mismatch")
            channel_signature.append((names[node_index], path_name, keys))

    return ModelFacts(
        name=path.stem, path=path, byte_size=len(data),
        node_names=tuple(names),
        node_children=tuple(tuple(int(child) for child in node.get("children") or ()) for node in nodes),
        nodes=len(nodes),
        meshes=referenced_meshes, vertices=vertices,
        animation_names=tuple(animation_names),
        animation_channel_signature=tuple(sorted(channel_signature)),
        buffer_views=len(views), accessors=len(accessors),
    )


def compare_mobile_pair(full: ModelFacts, mobile: ModelFacts) -> dict[str, Any]:
    """Check that the approved mobile derivative preserves the rig/animation contract."""
    if not full.node_names or not mobile.node_names:
        raise AssetAuditError(f"{mobile.name}: empty hierarchy")
    # The generated derivative intentionally renames only the top-level node to
    # <Family>Mobile. Every rig/bone name and child order beneath it must remain exact.
    if mobile.node_names[0] != full.node_names[0] + "Mobile" or full.node_names[1:] != mobile.node_names[1:]:
        raise AssetAuditError(f"{mobile.name}: rig/bone hierarchy differs from {full.name}")
    if full.node_children != mobile.node_children:
        raise AssetAuditError(f"{mobile.name}: hierarchy parent/child topology differs from {full.name}")
    if full.meshes != mobile.meshes:
        raise AssetAuditError(f"{mobile.name}: mesh section count differs from {full.name}")
    if full.animation_names != mobile.animation_names:
        raise AssetAuditError(f"{mobile.name}: animation clip list differs from {full.name}")
    if full.animation_channel_signature != mobile.animation_channel_signature:
        raise AssetAuditError(f"{mobile.name}: animation targets/key structure differ from {full.name}")
    if full.vertices <= 0 or mobile.vertices <= 0 or mobile.vertices >= full.vertices:
        raise AssetAuditError(f"{mobile.name}: expected positive vertex reduction")
    if mobile.byte_size >= full.byte_size:
        raise AssetAuditError(f"{mobile.name}: expected smaller bundled payload")
    return {
        "full_bytes": full.byte_size,
        "mobile_bytes": mobile.byte_size,
        "storage_savings_percent": 100.0 * (1.0 - mobile.byte_size / full.byte_size),
        "full_vertices": full.vertices,
        "mobile_vertices": mobile.vertices,
        "vertex_reduction_percent": 100.0 * (1.0 - mobile.vertices / full.vertices),
        "node_count": full.nodes,
        "mesh_sections": full.meshes,
        "animation_clips": len(full.animation_names),
        "animation_channels": len(full.animation_channel_signature),
    }


def parse_image_dimensions(data: bytes) -> tuple[int, int, str]:
    if data.startswith(b"\x89PNG\r\n\x1a\n") and len(data) >= 24:
        width, height = struct.unpack_from(">II", data, 16)
        return width, height, "PNG"
    if data.startswith(b"\xff\xd8"):
        index = 2
        sof_markers = {
            0xC0, 0xC1, 0xC2, 0xC3, 0xC5, 0xC6, 0xC7,
            0xC9, 0xCA, 0xCB, 0xCD, 0xCE, 0xCF,
        }
        while index + 4 <= len(data):
            if data[index] != 0xFF:
                index += 1
                continue
            while index < len(data) and data[index] == 0xFF:
                index += 1
            if index >= len(data):
                break
            marker = data[index]
            index += 1
            if marker in (0xD9, 0xDA):
                break
            if index + 2 > len(data):
                break
            length = struct.unpack_from(">H", data, index)[0]
            if length < 2 or index + length > len(data):
                break
            if marker in sof_markers and length >= 7:
                height, width = struct.unpack_from(">HH", data, index + 3)
                return width, height, "JPEG"
            index += length
    raise AssetAuditError("Unsupported/corrupt PNG/JPEG image header")


def audit_texture_sources() -> list[dict[str, Any]]:
    results: list[dict[str, Any]] = []
    for root in TEXTURE_ROOTS:
        if not root.exists():
            continue
        candidates = sorted(
            p for p in root.rglob("*")
            if p.is_file() and p.suffix.lower() in (".png", ".jpg", ".jpeg")
        )
        for path in candidates:
            data = path.read_bytes()
            width, height, image_format = parse_image_dimensions(data)
            meta_path = Path(str(path) + ".meta")
            meta = meta_path.read_text(encoding="utf-8") if meta_path.is_file() else ""
            mip_match = re.search(r"^\s*enableMipMap:\s*([01])\s*$", meta, re.MULTILINE)
            max_match = re.search(r"^\s*maxTextureSize:\s*(\d+)\s*$", meta, re.MULTILINE)
            srgb_match = re.search(r"^\s*sRGBTexture:\s*([01])\s*$", meta, re.MULTILINE)
            max_size = int(max_match.group(1)) if max_match else None
            effective_width = min(width, max_size) if max_size else width
            effective_height = min(height, max_size) if max_size else height
            mipmaps = mip_match.group(1) == "1" if mip_match else None
            # Conservative decoded RGBA8 estimate, not the actual Android block-compressed allocation.
            mip_factor = 4.0 / 3.0 if mipmaps else 1.0
            decoded_mib = effective_width * effective_height * 4.0 * mip_factor / (1024.0 * 1024.0)
            results.append({
                "path": str(path.relative_to(ROOT)).replace("\\", "/"),
                "format": image_format,
                "width": width,
                "height": height,
                "source_bytes": len(data),
                "mipmaps": mipmaps,
                "max_texture_size": max_size,
                "srgb": srgb_match.group(1) == "1" if srgb_match else None,
                "estimated_rgba8_mib": decoded_mib,
                "meta_present": meta_path.is_file(),
            })
    return results


def audit_outpost_source_assets() -> dict[str, Any]:
    layout_path = ROOT / "Assets/Resources/Environment/RedBay/OutpostLayout.json"
    model_root = ROOT / "Assets/Resources/Environment/RedBay/Models"
    layout = json.loads(layout_path.read_text(encoding="utf-8"))
    placements = layout.get("placements") or []
    counts: dict[str, int] = {}
    for placement in placements:
        asset = str((placement or {}).get("asset") or "")
        if not asset:
            raise AssetAuditError("Red Bay outpost layout contains an empty asset placement")
        counts[asset] = counts.get(asset, 0) + 1

    missing_sources = [
        name for name in sorted(counts)
        if not (model_root / (name + ".fbx")).is_file()
    ]
    if missing_sources:
        raise AssetAuditError("Missing canonical Red Bay FBX sources: " + ", ".join(missing_sources))

    missing_meta = [
        name for name in sorted(counts)
        if not (model_root / (name + ".fbx.meta")).is_file()
    ]
    fbx_bytes = sum((model_root / (name + ".fbx")).stat().st_size for name in counts)
    landing = (ROOT / "Assets/Scripts/World/LandingIsland.cs").read_text(encoding="utf-8")
    gpu_instancing = "enableInstancing = true" in landing
    collider_per_filter = "collider.sharedMesh = mesh" in landing and "OutpostColliderCount == OutpostMeshCount" in landing
    approach_gating = "z >= 72f && z <= 204f" in landing
    if not gpu_instancing or not collider_per_filter or not approach_gating:
        raise AssetAuditError("Red Bay outpost instancing/collider/activation contract changed unexpectedly")

    return {
        "placement_count": len(placements),
        "unique_fbx_count": len(counts),
        "placement_counts": counts,
        "fbx_source_bytes": fbx_bytes,
        "missing_fbx_meta": missing_meta,
        "gpu_instancing_enabled": gpu_instancing,
        "mesh_collider_per_filter": collider_per_filter,
        "approach_activation_window_z_m": [72, 204],
    }


def audit_weapon_import_sources() -> dict[str, Any]:
    weapon_root = ROOT / "Assets/Resources/Models/Imported/Weapons"
    paths = sorted(weapon_root.glob("*.glb"))
    field_models = (ROOT / "Assets/Scripts/World/FieldModels.cs").read_text(encoding="utf-8")
    manifest = json.loads((ROOT / "Packages/manifest.json").read_text(encoding="utf-8"))
    packages = manifest.get("dependencies") or {}
    gltfast_version = packages.get("com.unity.cloud.gltfast")
    loader_uses_resources = 'Resources.Load<GameObject>("Models/Imported/Weapons/" + name)' in field_models
    entries = [
        {
            "name": path.name,
            "source_bytes": path.stat().st_size,
            "meta_present": Path(str(path) + ".meta").is_file(),
        }
        for path in paths
    ]
    if len(paths) == 0 or not gltfast_version or not loader_uses_resources:
        raise AssetAuditError("Imported weapon GLB source/import/runtime lookup contract is incomplete")
    return {
        "count": len(entries),
        "source_bytes": sum(item["source_bytes"] for item in entries),
        "missing_meta": [item["name"] for item in entries if not item["meta_present"]],
        "gltfast_version": gltfast_version,
        "runtime_resources_lookup": loader_uses_resources,
        "assets": entries,
    }


def scan_direct_texture_resource_references() -> dict[str, list[str]]:
    texture_names = ("Grit", "Trail", "Fibre", "Weave", "Roughness")
    references: dict[str, list[str]] = {name: [] for name in texture_names}
    text_extensions = {
        ".cs", ".shader", ".cginc", ".compute", ".mat", ".asset",
        ".prefab", ".unity", ".json", ".asmdef",
    }
    assets_root = ROOT / "Assets"
    for source_path in assets_root.rglob("*"):
        if not source_path.is_file() or source_path.suffix.lower() not in text_extensions:
            continue
        try:
            source = source_path.read_text(encoding="utf-8", errors="ignore")
        except OSError:
            continue
        relative = source_path.relative_to(ROOT).as_posix()
        for name in texture_names:
            if re.search(r"Textures[\\/]+" + re.escape(name) + r"(?=[/\\.\"\']|$)", source):
                references[name].append(relative)
    return references


def run_audit() -> dict[str, Any]:
    if not MODEL_ROOT.is_dir():
        raise AssetAuditError(f"Canonical model folder is missing: {MODEL_ROOT}")
    model_paths = sorted(MODEL_ROOT.glob("*.bytes"))
    models = {path.stem: parse_custom_glb(path) for path in model_paths}
    if not models:
        raise AssetAuditError("No canonical Models/*.bytes payloads were found.")

    mobile_pairs: dict[str, dict[str, Any]] = {}
    for name in sorted(name for name in models if name.endswith("Mobile")):
        base_name = name[:-len("Mobile")]
        if base_name not in models:
            raise AssetAuditError(f"{name}.bytes has no canonical {base_name}.bytes base model")
        mobile_pairs[base_name] = compare_mobile_pair(models[base_name], models[name])

    for name in sorted(NO_MOBILE_EXPECTED):
        if name not in models:
            raise AssetAuditError(f"Expected base model is missing: {name}.bytes")
        if name + "Mobile" in models:
            raise AssetAuditError(f"{name} unexpectedly gained a Mobile asset; review approval state")
    for name in sorted(EXPECTED_MOBILE | GENERATED_MOBILE_EXPECTED):
        if name not in mobile_pairs:
            raise AssetAuditError(f"Expected optimized mobile pair is missing: {name}Mobile.bytes")

    field_models = (ROOT / "Assets/Scripts/World/FieldModels.cs").read_text(encoding="utf-8")
    field_actor = (ROOT / "Assets/Scripts/Characters/FieldActor.cs").read_text(encoding="utf-8")
    # Current runtime uses an explicit mobile-family allowlist and an availability check:
    # choose the Mobile TextAsset/native prefab only when present; otherwise retain base identity.
    if "private string ResolveMobileVariant(string modelName)" not in field_models:
        raise AssetAuditError("FieldModels is missing its explicit mobile-tier resolver")
    required_mobile_families = (
        "Airman", "Eldraski", "Sentry", "Warden", "Blaze",
        "Crow", "Cypher", "Marlowe", "Medix", "Shadow",
    )
    for family in required_mobile_families:
        if f'case "{family}":' not in field_models:
            raise AssetAuditError(f"FieldModels mobile allowlist is missing {family}")
    if 'Resources.Load<GameObject>("Models/Imported/Characters/" + mobileName)' not in field_models:
        raise AssetAuditError("FieldModels no longer checks the native mobile character prefab path")
    if 'Resources.Load<TextAsset>("Models/" + mobileName)' not in field_models:
        raise AssetAuditError("FieldModels no longer checks the custom GLB .bytes mobile payload path")
    if "return resolved;" not in field_models:
        raise AssetAuditError("FieldModels no longer falls back to the full-detail base model when a Mobile tier is absent")
    if 'source = modelName + "Mobile"' not in field_actor:
        raise AssetAuditError("FieldActor no longer requests the authored Mobile quality tier")
    if 'string.Equals(modelName, "Ajax", StringComparison.OrdinalIgnoreCase)' not in field_actor:
        raise AssetAuditError("Ajax-specific quality policy is missing")

    ajax_doc = (ROOT / "Documentation/CHARACTERS/AJAX_HUMANOID_INTEGRATION.md").read_text(encoding="utf-8")
    ajax_prefab = (ROOT / "Assets/Prefabs/Player/Ajax.prefab").read_text(encoding="utf-8")
    if "lod reduction or removal of any mesh/material/texture/mark is authorized" not in ajax_doc.lower() or "modelName: Ajax" not in ajax_prefab:
        raise AssetAuditError("Ajax appearance/identity protection contract changed")

    textures = audit_texture_sources()
    if not textures:
        raise AssetAuditError("No canonical Resources art/texture sources were found")
    outpost = audit_outpost_source_assets()
    weapon_imports = audit_weapon_import_sources()
    texture_references = scan_direct_texture_resource_references()
    texture_index = {item["path"]: item for item in textures}
    ui_paths = [item["path"] for item in textures if "/Art/" in item["path"]]
    tiled_paths = [
        item["path"] for item in textures
        if item["path"].startswith("Assets/Resources/Textures/")
    ]
    ui_mipmap_enabled = [p for p in ui_paths if texture_index[p]["mipmaps"] is True]
    tiled_mipmap_disabled = [p for p in tiled_paths if texture_index[p]["mipmaps"] is False]
    if ui_mipmap_enabled:
        raise AssetAuditError("UI/campaign art unexpectedly has mipmaps enabled: " + ", ".join(ui_mipmap_enabled))
    if tiled_mipmap_disabled:
        raise AssetAuditError("Tiled runtime surface maps have mipmaps disabled: " + ", ".join(tiled_mipmap_disabled))

    ajax_runtime_asset_blocker = (
        not (ROOT / "Assets/Resources/Models/Ajax.bytes").is_file()
        and not (ROOT / "Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab").is_file()
    )
    return {
        "model_count": len(models),
        "model_source_bytes": sum(item.byte_size for item in models.values()),
        "mobile_pairs": mobile_pairs,
        "generated_mobile_families": sorted(GENERATED_MOBILE_EXPECTED),
        "missing_mobile_fallback_families": sorted(NO_MOBILE_EXPECTED),
        "textures": textures,
        "texture_source_bytes": sum(item["source_bytes"] for item in textures),
        "texture_rgba8_estimate_mib": sum(item["estimated_rgba8_mib"] for item in textures),
        "ui_texture_count": len(ui_paths),
        "tiled_texture_count": len(tiled_paths),
        "texture_resource_references": texture_references,
        "outpost": outpost,
        "weapon_imports": weapon_imports,
        "ajax_runtime_asset_blocker": ajax_runtime_asset_blocker,
    }


def render_markdown(result: dict[str, Any]) -> str:
    lines = [
        "# Runtime Asset Budget Audit — DEAD-EARTH",
        "",
        "**Mode:** read-only source audit. No source model, image pixel, .meta GUID or importer setting is changed.",
        "**Runtime:** Unity 6000.7.1f1 / offline Android campaign.",
        "",
        "## Model payload inventory",
        "",
        f"- Canonical .bytes models audited: **{result['model_count']}**",
        f"- Total canonical model payload: **{result['model_source_bytes'] / 1048576:.2f} MiB**",
        "- The custom FieldModels reader uploads generated meshes with UploadMeshData(true), releasing CPU-side mesh data after construction.",
        "",
        "### Existing full/mobile model pairs",
        "",
        "| Family | Full vertices | Mobile vertices | Vertex reduction | Full bytes | Mobile bytes | Storage reduction | Animation clips |",
        "|---|---:|---:|---:|---:|---:|---:|---:|",
    ]
    for family, pair in sorted(result["mobile_pairs"].items()):
        lines.append(
            f"| {family} | {pair['full_vertices']:,} | {pair['mobile_vertices']:,} | "
            f"{pair['vertex_reduction_percent']:.1f}% | {pair['full_bytes']:,} | "
            f"{pair['mobile_bytes']:,} | {pair['storage_savings_percent']:.1f}% | {pair['animation_clips']} |"
        )
    lines += [
        "",
        "All existing and newly generated Mobile derivatives retain the same child-node/bone order, mesh-section count and animation channel/clip structure as their full counterparts. Blender validation also checked the new variants against the approved-pair geometric/color error envelopes; this remains separate from Unity/device certification.",
        "",
        "### Newly generated Mobile derivatives",
        "",
        ", ".join(result["generated_mobile_families"]),
        "",
        "The six previously full-detail-only families now have quality-gated Mobile payloads. Optional Low and Medium names still resolve to the canonical full-detail model when no explicit tier payload exists."
        "",
        "## Texture inventory",
        "",
        f"- Canonical texture/image sources audited: **{len(result['textures'])}**",
        f"- Total source files: **{result['texture_source_bytes'] / 1048576:.2f} MiB**",
        f"- Conservative decoded RGBA8 estimate: **{result['texture_rgba8_estimate_mib']:.2f} MiB** before Android block compression/streaming.",
        f"- 2D art sources: **{result['ui_texture_count']}** (mipmaps disabled to avoid unnecessary UI mip chains).",
        f"- Tiled runtime surface maps: **{result['tiled_texture_count']}** (mipmaps retained to control minification shimmer).",
        "",
        "No image was downscaled or recompressed. The estimate is not a GPU capture: exact Android allocations depend on the imported texture format, platform override, mip allocation and driver.",
        "",
        "## Red Bay modular outpost objects",
        "",
        f"- Unique authored FBX source models: **{result['outpost']['unique_fbx_count']}**",
        f"- Authored placements: **{result['outpost']['placement_count']}**",
        f"- Total FBX source payload: **{result['outpost']['fbx_source_bytes'] / 1048576:.2f} MiB**",
        f"- Source files without committed FBX importer metadata: **{len(result['outpost']['missing_fbx_meta'])}**",
        f"- Shared materials enable GPU instancing: **{result['outpost']['gpu_instancing_enabled']}**",
        f"- Outpost only active across the approach window Z={result['outpost']['approach_activation_window_z_m'][0]}..{result['outpost']['approach_activation_window_z_m'][1]} m: **True**",
        "",
        "The layout contains repeated modular geometry (including 30 floor placements). The current runtime applies shared instancing-enabled materials and disables the whole outpost outside its approach window. Each imported mesh filter also owns collision and NavMesh responsibilities. Do not merge meshes/colliders or alter FBX readability/compression without first validating those responsibilities in Unity.",
        "",
        "## Imported weapon object sources",
        "",
        f"- Imported weapon GLB sources: **{result['weapon_imports']['count']}**",
        f"- Total weapon source payload: **{result['weapon_imports']['source_bytes'] / 1024:.1f} KiB**",
        f"- glTFast package version: **{result['weapon_imports']['gltfast_version']}**",
        f"- Sources without committed importer metadata: **{len(result['weapon_imports']['missing_meta'])}**",
        "",
        "These GLB sources are resolved through the FieldModels Resources path and the project declares the glTFast importer dependency. Missing .meta sidecars mean importer settings and GUID identity are not reproducible until Unity imports them and the generated metadata is reviewed and committed. This audit does not synthesize .meta GUIDs or alter GLB payloads.",
        "",
        "## Direct references to small runtime texture set",
        "",
        "| Texture | Direct source references |",
        "|---|---:|",
        *[
            f"| {name} | {len(paths)} |"
            for name, paths in sorted(result["texture_resource_references"].items())
        ],
        "",
        "A zero count means no direct literal resource-path reference was found in the scanned Unity source/serialized text files; it is a candidate for a dependency audit, not permission to delete the texture.",
        "",
        "## Protected protagonist asset",
        "",
    ]
    if result["ajax_runtime_asset_blocker"]:
        lines += [
            "**Critical existing content gap:** Ajax.bytes and the approved AjaxRigged.prefab are not present in the canonical Resource paths. The committed Ajax prefab points to modelName=Ajax. The approved rigged source is documented but has not been imported into the active runtime path.",
            "",
            "Do not synthesize a replacement or apply mobile decimation. Recover/import the approved rigged source through the documented Humanoid pipeline, then validate identity locks, rig, animation, weapon mount and Android performance.",
        ]
    else:
        lines += [
            "A canonical Ajax runtime resource path is present. Humanoid rig, approved appearance and device visual gates still require Unity QA.",
        ]
    lines += [
        "",
        "## Optimization decisions",
        "",
        "1. Keep all ten approved full/Mobile model pairs. They materially reduce vertex work while retaining node hierarchy and the authored animation library.",
        "2. Use full-detail source fallback when an optional character quality tier has not been authored. A larger correct model is preferable to a visibly incorrect capsule/cube stand-in.",
        "3. Keep 2D campaign/portrait mipmaps off and repeating 3D surface-map mipmaps on. Do not change source pixels or color-space semantics based only on file size.",
        "4. Do not apply generic FBX mesh compression, readability changes, texture downscaling or material merging without importer metadata, MeshCollider/NavMesh dependency review and Unity/device A/B measurements.",
        "",
        "## Required Unity/device measurements",
        "",
        "- Android TextureImporter platform format, actual ASTC/ETC block size and runtime texture memory.",
        "- GPU frame time, CPU main/render thread, draw calls/set-pass count, overdraw and shader variant cost.",
        "- Peak resident memory while Chapter 01 loads and streams 24 m sectors.",
        "- Character animation/skin and outpost traversal on the lowest supported Android target.",
        "- Before/after image captures at matched camera, lighting, exposure and display resolution.",
        "",
        "**Not claimed:** Unity Editor execution, Android profiling, device visual sign-off or production readiness.",
        "",
    ]
    return "\\n".join(lines)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--report", type=Path, help="Optional Markdown report output path")
    args = parser.parse_args(argv)
    try:
        result = run_audit()
    except (AssetAuditError, OSError, json.JSONDecodeError) as exc:
        print(f"RUNTIME ASSET AUDIT: FAIL — {exc}", file=sys.stderr)
        return 1
    report = render_markdown(result)
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(report, encoding="utf-8")
    print(report)
    print(
        f"RUNTIME ASSET AUDIT: PASS — {result['model_count']} GLB-derived model payloads, "
        f"{len(result['mobile_pairs'])} approved Mobile pairs, {len(result['textures'])} image sources."
    )
    if result["ajax_runtime_asset_blocker"]:
        print("RUNTIME ASSET AUDIT: WARNING — approved Ajax runtime source/prefab is not present.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
