#!/usr/bin/env python3
"""Audit full/mobile character payload pairs against the DEAD-EARTH runtime GLB contract."""
from __future__ import annotations

import argparse
import json
import math
import struct
import sys
from dataclasses import dataclass
from pathlib import Path
from typing import Any


ROOT = Path(__file__).resolve().parents[1]
DEFAULT_MANIFEST = ROOT / "Documentation/Production/CharacterMobileTierAdmission.json"
MODEL_ROOT = ROOT / "Assets/Resources/Models"


class CharacterAdmissionError(RuntimeError):
    pass


@dataclass(frozen=True)
class ModelFacts:
    name: str
    path: Path
    byte_size: int
    node_names: tuple[str, ...]
    node_children: tuple[tuple[int, ...], ...]
    meshes: int
    vertices: int
    animation_names: tuple[str, ...]
    animation_channel_signature: tuple[tuple[str, str, int], ...]


def _u32(data: bytes, offset: int) -> int:
    if offset < 0 or offset + 4 > len(data):
        raise CharacterAdmissionError("Truncated GLB integer at byte " + str(offset))
    return struct.unpack_from("<I", data, offset)[0]


def parse_custom_glb(path: Path) -> ModelFacts:
    """Parse only the GLB 2.0 subset actually consumed by FieldModels.Read."""
    try:
        data = path.read_bytes()
    except OSError as exc:
        raise CharacterAdmissionError(f"{path}: cannot read model payload: {exc}") from exc

    if data.startswith(b"version https://git-lfs.github.com/spec/v1"):
        raise CharacterAdmissionError(
            f"{path}: unresolved Git LFS pointer; hydrate LFS payloads before character admission."
        )
    if len(data) < 28 or data[:4] != b"glTF" or _u32(data, 4) != 2:
        raise CharacterAdmissionError(f"{path}: expected a hydrated GLB 2.0 payload.")
    declared_length = _u32(data, 8)
    if declared_length != len(data):
        raise CharacterAdmissionError(
            f"{path}: GLB declared length {declared_length} does not match actual {len(data)}."
        )

    json_length = _u32(data, 12)
    if json_length <= 0 or 20 + json_length + 8 > declared_length:
        raise CharacterAdmissionError(f"{path}: invalid JSON chunk length.")
    if _u32(data, 16) != 0x4E4F534A:
        raise CharacterAdmissionError(f"{path}: first GLB chunk is not JSON.")
    try:
        document = json.loads(data[20:20 + json_length].decode("utf-8").rstrip(" \t\r\n\0"))
    except (UnicodeDecodeError, json.JSONDecodeError) as exc:
        raise CharacterAdmissionError(f"{path}: invalid GLB JSON chunk: {exc}") from exc

    binary_header = 20 + json_length
    binary_length = _u32(data, binary_header)
    if _u32(data, binary_header + 4) != 0x004E4942:
        raise CharacterAdmissionError(f"{path}: second GLB chunk is not BIN.")
    binary_start = binary_header + 8
    binary_end = binary_start + binary_length
    if binary_end > declared_length:
        raise CharacterAdmissionError(f"{path}: BIN chunk exceeds declared GLB length.")

    buffers = document.get("buffers") or []
    views = document.get("bufferViews") or []
    accessors = document.get("accessors") or []
    meshes = document.get("meshes") or []
    nodes = document.get("nodes") or []
    if not buffers or not views or not nodes or not meshes:
        raise CharacterAdmissionError(f"{path}: model lacks buffers, bufferViews, nodes or meshes.")
    buffer_bytes = int(buffers[0].get("byteLength", -1))
    if buffer_bytes <= 0 or buffer_bytes > binary_length:
        raise CharacterAdmissionError(f"{path}: invalid GLB buffer byteLength.")

    for index, view in enumerate(views):
        offset = int(view.get("byteOffset", 0))
        length = int(view.get("byteLength", 0))
        if int(view.get("buffer", 0)) != 0 or offset < 0 or length <= 0:
            raise CharacterAdmissionError(f"{path}: invalid bufferView {index}.")
        if offset + length > buffer_bytes or offset + length > binary_length:
            raise CharacterAdmissionError(f"{path}: bufferView {index} exceeds BIN bounds.")
        if length % 4:
            raise CharacterAdmissionError(f"{path}: bufferView {index} is not float-aligned.")
        if view.get("byteStride") is not None:
            raise CharacterAdmissionError(f"{path}: interleaved bufferView {index} is unsupported.")

    def vec3_float_accessor(accessor_index: int, owner: str) -> int:
        if accessor_index < 0 or accessor_index >= len(accessors):
            raise CharacterAdmissionError(f"{path}: {owner} references an invalid accessor.")
        accessor = accessors[accessor_index]
        if accessor.get("type") != "VEC3" or int(accessor.get("componentType", -1)) != 5126:
            raise CharacterAdmissionError(f"{path}: {owner} must be a FLOAT VEC3 accessor.")
        if int(accessor.get("byteOffset", 0)) != 0:
            raise CharacterAdmissionError(f"{path}: {owner} has unsupported accessor byteOffset.")
        view_index = int(accessor.get("bufferView", -1))
        if view_index < 0 or view_index >= len(views):
            raise CharacterAdmissionError(f"{path}: {owner} references invalid bufferView.")
        count = int(accessor.get("count", 0))
        if count <= 0 or int(views[view_index]["byteLength"]) != count * 3 * 4:
            raise CharacterAdmissionError(f"{path}: {owner} accessor count/byteLength mismatch.")
        return count

    mesh_vertex_counts: list[int] = []
    for mesh_index, mesh in enumerate(meshes):
        primitives = mesh.get("primitives") or []
        if len(primitives) != 1:
            raise CharacterAdmissionError(
                f"{path}: mesh {mesh_index} has {len(primitives)} primitives; FieldModels requires one."
            )
        primitive = primitives[0]
        if int(primitive.get("mode", 4)) != 4:
            raise CharacterAdmissionError(f"{path}: mesh {mesh_index} is not triangle-list geometry.")
        attributes = primitive.get("attributes") or {}
        if "POSITION" not in attributes or "COLOR_0" not in attributes:
            raise CharacterAdmissionError(f"{path}: mesh {mesh_index} lacks POSITION or COLOR_0.")
        positions = vec3_float_accessor(int(attributes["POSITION"]), f"mesh[{mesh_index}].POSITION")
        colors = vec3_float_accessor(int(attributes["COLOR_0"]), f"mesh[{mesh_index}].COLOR_0")
        if positions != colors or positions % 3:
            raise CharacterAdmissionError(f"{path}: mesh {mesh_index} has inconsistent triangle buffers.")
        mesh_vertex_counts.append(positions)

    node_names: list[str] = []
    node_children: list[tuple[int, ...]] = []
    vertices = 0
    mesh_references = 0
    for node_index, node in enumerate(nodes):
        name = str(node.get("name") or f"node_{node_index}")
        node_names.append(name)
        children = tuple(int(child) for child in (node.get("children") or []))
        for child in children:
            if child < 0 or child >= len(nodes) or child == node_index:
                raise CharacterAdmissionError(f"{path}: node {node_index} has invalid child {child}.")
        node_children.append(children)
        mesh_index = node.get("mesh")
        if mesh_index is not None:
            mesh_index = int(mesh_index)
            if mesh_index < 0 or mesh_index >= len(meshes):
                raise CharacterAdmissionError(f"{path}: node {node_index} references invalid mesh.")
            mesh_references += 1
            vertices += mesh_vertex_counts[mesh_index]

    if len(node_names) != len(set(node_names)):
        raise CharacterAdmissionError(f"{path}: duplicate node names make rig identity ambiguous.")

    animation_names: list[str] = []
    channel_signature: list[tuple[str, str, int]] = []
    for animation in document.get("animations") or []:
        animation_name = str(animation.get("name") or "")
        if not animation_name:
            raise CharacterAdmissionError(f"{path}: animation is missing a stable clip name.")
        animation_names.append(animation_name)
        samplers = animation.get("samplers") or []
        channels = animation.get("channels") or []
        if not channels:
            raise CharacterAdmissionError(f"{path}: animation {animation_name} has no channels.")
        for channel in channels:
            target = channel.get("target") or {}
            node_index = int(target.get("node", -1))
            path_name = str(target.get("path") or "")
            sampler_index = int(channel.get("sampler", -1))
            if node_index < 0 or node_index >= len(node_names):
                raise CharacterAdmissionError(f"{path}: {animation_name} targets an invalid node.")
            if path_name not in ("translation", "rotation", "scale"):
                raise CharacterAdmissionError(f"{path}: unsupported animation path {path_name}.")
            if sampler_index < 0 or sampler_index >= len(samplers):
                raise CharacterAdmissionError(f"{path}: {animation_name} references an invalid sampler.")
            sampler = samplers[sampler_index]
            input_index = int(sampler.get("input", -1))
            output_index = int(sampler.get("output", -1))
            if not (0 <= input_index < len(accessors) and 0 <= output_index < len(accessors)):
                raise CharacterAdmissionError(f"{path}: {animation_name} sampler accessor is invalid.")
            time_accessor = accessors[input_index]
            value_accessor = accessors[output_index]
            keys = int(time_accessor.get("count", 0))
            expected_type = "VEC4" if path_name == "rotation" else "VEC3"
            if (
                keys <= 0
                or time_accessor.get("type") != "SCALAR"
                or int(time_accessor.get("componentType", -1)) != 5126
                or value_accessor.get("type") != expected_type
                or int(value_accessor.get("componentType", -1)) != 5126
                or int(value_accessor.get("count", 0)) != keys
            ):
                raise CharacterAdmissionError(f"{path}: {animation_name} key/value contract mismatch.")
            channel_signature.append((node_names[node_index], path_name, keys))

    if not animation_names:
        raise CharacterAdmissionError(f"{path}: no animation clips are present.")

    return ModelFacts(
        name=path.stem,
        path=path,
        byte_size=len(data),
        node_names=tuple(node_names),
        node_children=tuple(node_children),
        meshes=mesh_references,
        vertices=vertices,
        animation_names=tuple(animation_names),
        animation_channel_signature=tuple(sorted(channel_signature)),
    )


def compare_mobile_pair(full: ModelFacts, mobile: ModelFacts) -> dict[str, Any]:
    """A mobile tier must preserve rig identity and all animation channels."""
    if not full.node_names or not mobile.node_names:
        raise CharacterAdmissionError(f"{mobile.name}: empty hierarchy.")
    if mobile.node_names[0] != full.node_names[0] + "Mobile":
        raise CharacterAdmissionError(f"{mobile.name}: mobile root node name is not source root + Mobile.")
    if full.node_names[1:] != mobile.node_names[1:]:
        raise CharacterAdmissionError(f"{mobile.name}: non-root rig/bone node names changed.")
    if full.node_children != mobile.node_children:
        raise CharacterAdmissionError(f"{mobile.name}: node parent/child topology changed.")
    if full.meshes != mobile.meshes:
        raise CharacterAdmissionError(f"{mobile.name}: mesh section count changed.")
    if full.animation_names != mobile.animation_names:
        raise CharacterAdmissionError(f"{mobile.name}: animation clip names/order changed.")
    if full.animation_channel_signature != mobile.animation_channel_signature:
        raise CharacterAdmissionError(f"{mobile.name}: animation channel/key signature changed.")
    if full.vertices <= 0 or mobile.vertices <= 0 or mobile.vertices >= full.vertices:
        raise CharacterAdmissionError(f"{mobile.name}: mobile geometry did not reduce vertices.")
    if mobile.byte_size >= full.byte_size:
        raise CharacterAdmissionError(f"{mobile.name}: mobile payload is not smaller than full detail.")

    return {
        "model": full.name,
        "sourceVerticesMeasured": full.vertices,
        "mobileVerticesMeasured": mobile.vertices,
        "vertexReduction": 1.0 - mobile.vertices / full.vertices,
        "sourceBytesMeasured": full.byte_size,
        "mobileBytesMeasured": mobile.byte_size,
        "byteReduction": 1.0 - mobile.byte_size / full.byte_size,
        "meshSections": full.meshes,
        "animationClips": len(full.animation_names),
        "animationChannels": len(full.animation_channel_signature),
        "hierarchyParity": True,
        "animationParity": True,
        "not_a_new_base_family": True,
    }


def run_audit(root: Path = ROOT, manifest_path: Path = DEFAULT_MANIFEST) -> dict[str, Any]:
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    character_families = list(manifest.get("characterFamilies") or [])
    mobile_records = list(manifest.get("mobileTiers") or [])
    if not character_families or not mobile_records:
        raise CharacterAdmissionError("Admission manifest must declare base families and Mobile tiers.")

    family_payloads = [
        family for family in character_families
        if (root / "Assets/Resources/Models" / f"{family}.bytes").is_file()
    ]
    if len(family_payloads) != len(character_families):
        missing = sorted(set(character_families) - set(family_payloads))
        raise CharacterAdmissionError("Missing canonical full-detail character payload(s): " + ", ".join(missing))

    resolver_source = (root / "Assets/Scripts/World/FieldModels.cs").read_text(encoding="utf-8")
    if "LoadLegacyModelPayload" not in resolver_source or 'OptionalQualitySuffixes = { "Mobile", "Low", "Medium" }' not in resolver_source:
        raise CharacterAdmissionError("FieldModels optional Mobile suffix resolver contract is missing.")

    pair_reports = []
    seen = set()
    for record in mobile_records:
        family = str(record.get("model") or "")
        if not family or family in seen:
            raise CharacterAdmissionError("Mobile tier manifest has an empty or duplicate family.")
        seen.add(family)
        full_path = root / "Assets/Resources/Models" / f"{family}.bytes"
        mobile_path = root / "Assets/Resources/Models" / f"{family}Mobile.bytes"
        mobile_meta_path = Path(str(mobile_path) + ".meta")
        if not mobile_path.is_file() or not mobile_meta_path.is_file():
            raise CharacterAdmissionError(f"{family}: Mobile payload or .meta sidecar is missing.")
        meta = mobile_meta_path.read_text(encoding="utf-8")
        if not __import__("re").search(r"(?m)^guid: [0-9a-f]{32}$", meta):
            raise CharacterAdmissionError(f"{family}: Mobile sidecar has no stable GUID.")
        full_facts = parse_custom_glb(full_path)
        mobile_facts = parse_custom_glb(mobile_path)
        measured = compare_mobile_pair(full_facts, mobile_facts)

        expected = {
            "sourceVertices": measured["sourceVerticesMeasured"],
            "mobileVertices": measured["mobileVerticesMeasured"],
            "sourceBytes": measured["sourceBytesMeasured"],
            "mobileBytes": measured["mobileBytesMeasured"],
        }
        for field, measured_value in expected.items():
            declared = int(record.get(field, -1))
            if declared != measured_value:
                raise CharacterAdmissionError(
                    f"{family}: manifest {field}={declared} disagrees with hydrated payload {measured_value}."
                )
        if measured["vertexReduction"] < float(manifest["qualityGate"]["vertexReductionMinimum"]):
            raise CharacterAdmissionError(f"{family}: vertex reduction does not meet the Mobile gate.")
        if measured["byteReduction"] < float(manifest["qualityGate"]["payloadReductionMinimum"]):
            raise CharacterAdmissionError(f"{family}: payload reduction does not meet the Mobile gate.")
        if measured["animationClips"] != int(manifest["qualityGate"]["animationClipsExact"]):
            raise CharacterAdmissionError(f"{family}: clip count differs from the production contract.")
        if measured["animationChannels"] != int(manifest["qualityGate"]["animationChannelsExact"]):
            raise CharacterAdmissionError(f"{family}: animation channel count differs from the production contract.")
        pair_reports.append(measured)

    models_root = root / "Assets/Resources/Models"
    mobile_tier_count = len(list(models_root.glob("*Mobile.bytes")))
    existing_mobile_families = list(manifest.get("existingMobileTiers") or [])
    resolver_valid = all(
        (models_root / f"{family}Mobile.bytes").is_file()
        for family in existing_mobile_families
    )
    if not resolver_valid:
        raise CharacterAdmissionError("One or more pre-existing Mobile tiers in the manifest are missing.")

    return {
        "schemaVersion": 1,
        "status": "PASS_STATIC_GLTF_AND_RUNTIME_RESOLVER_CONTRACT",
        "baseFamilyCount": len(family_payloads),
        "fullDetailPayloadCount": len(family_payloads),
        "mobileTierCount": mobile_tier_count,
        "runtimeResolvableTierCount": mobile_tier_count,
        "newlyAdmittedMobileTierCount": len(pair_reports),
        "newUniqueBaseFamilyCount": 0,
        "not_a_new_base_family": True,
        "mobilePairs": pair_reports,
        "limitations": [
            "This audit verifies hydrated GLB structure and FieldModels resolution, not Unity Editor import or Avatar retargeting.",
            "It does not recompute the upstream bidirectional geometric surface-distance metric.",
            "Target Android GPU, memory residency, thermal and sustained frame-time evidence is still required."
        ],
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=ROOT)
    parser.add_argument("--manifest", type=Path, default=None)
    parser.add_argument("--output", type=Path, default=None)
    args = parser.parse_args()
    manifest = args.manifest or (args.root / "Documentation/Production/CharacterMobileTierAdmission.json")
    try:
        report = run_audit(args.root, manifest)
    except (OSError, ValueError, KeyError, TypeError, json.JSONDecodeError, CharacterAdmissionError) as exc:
        print(f"CHARACTER ADMISSION FAILED: {exc}", file=sys.stderr)
        return 2
    output = json.dumps(report, indent=2, ensure_ascii=False)
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(output + "\n", encoding="utf-8")
    print(output)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
