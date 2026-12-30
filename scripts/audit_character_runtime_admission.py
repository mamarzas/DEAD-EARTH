#!/usr/bin/env python3
"""Audit full/mobile character pairs against the exact custom GLB subset FieldModels.Read consumes."""
from __future__ import annotations

import argparse
import json
import math
import re
import struct
import sys
from dataclasses import dataclass
from pathlib import Path
from typing import Any


ROOT = Path(__file__).resolve().parents[1]
DEFAULT_MANIFEST = ROOT / "Documentation/Production/CharacterMobileTierAdmission.json"
MODEL_ROOT = ROOT / "Assets/Resources/Models"
LFS_POINTER_PREFIX = b"version https://git-lfs.github.com/spec/v1"


class CharacterAdmissionError(RuntimeError):
    pass


@dataclass(frozen=True)
class ModelFacts:
    name: str
    byte_size: int
    node_names: tuple[str, ...]
    node_children: tuple[tuple[int, ...], ...]
    geometry_by_node: tuple[tuple[str, int], ...]
    mesh_sections: int
    vertices: int
    animation_names: tuple[str, ...]
    animation_channel_signature: tuple[tuple[str, str, int], ...]
    animation_value_signature: tuple[tuple[str, str, tuple[float, ...], tuple[float, ...]], ...]


def _u32(data: bytes, offset: int) -> int:
    if offset < 0 or offset + 4 > len(data):
        raise CharacterAdmissionError("Truncated GLB header/chunk integer at byte " + str(offset))
    return struct.unpack_from("<I", data, offset)[0]


def _read_floats(data: bytes, absolute_offset: int, length: int, label: str) -> tuple[float, ...]:
    if length <= 0 or length % 4:
        raise CharacterAdmissionError(label + ": bufferView length must be a positive float-aligned byte count.")
    end = absolute_offset + length
    if absolute_offset < 0 or end < absolute_offset or end > len(data):
        raise CharacterAdmissionError(label + ": bufferView exceeds the hydrated BIN payload.")
    values = tuple(item[0] for item in struct.iter_unpack("<f", data[absolute_offset:end]))
    if any(not math.isfinite(value) for value in values):
        raise CharacterAdmissionError(label + ": binary buffer contains NaN or infinity.")
    return values


def parse_custom_glb(path: Path) -> ModelFacts:
    """Parse only the version-2 custom subset accepted by FieldModels.Read."""
    try:
        data = path.read_bytes()
    except OSError as exc:
        raise CharacterAdmissionError(f"{path}: cannot read model payload: {exc}") from exc

    if data.startswith(LFS_POINTER_PREFIX):
        raise CharacterAdmissionError(
            f"{path}: unresolved Git LFS pointer; hydrate LFS payloads before character admission."
        )
    if len(data) < 28 or data[:4] != b"glTF" or _u32(data, 4) != 2:
        raise CharacterAdmissionError(f"{path}: expected a hydrated GLB version-2 payload.")

    declared_length = _u32(data, 8)
    if declared_length < 28 or declared_length > len(data):
        raise CharacterAdmissionError(f"{path}: GLB declared length is outside the actual payload.")
    json_length = _u32(data, 12)
    if json_length <= 0 or json_length > declared_length - 28:
        raise CharacterAdmissionError(f"{path}: invalid JSON chunk length.")
    if _u32(data, 16) != 0x4E4F534A:
        raise CharacterAdmissionError(f"{path}: first chunk is not GLB JSON.")

    try:
        raw_json = data[20:20 + json_length].decode("utf-8").rstrip(" \t\r\n\0")
        document = json.loads(raw_json)
    except (UnicodeDecodeError, json.JSONDecodeError) as exc:
        raise CharacterAdmissionError(f"{path}: invalid custom GLB JSON: {exc}") from exc

    binary_header = 20 + json_length
    if binary_header > declared_length - 8:
        raise CharacterAdmissionError(f"{path}: missing binary chunk header.")
    binary_length = _u32(data, binary_header)
    if _u32(data, binary_header + 4) != 0x004E4942:
        raise CharacterAdmissionError(f"{path}: second chunk is not GLB BIN.")
    binary_start = binary_header + 8
    binary_end = binary_start + binary_length
    if binary_length < 0 or binary_end < binary_start or binary_end > declared_length:
        raise CharacterAdmissionError(f"{path}: BIN chunk exceeds declared GLB boundary.")

    nodes = document.get("nodes") or []
    meshes = document.get("meshes") or []
    views = document.get("bufferViews") or []
    animations = document.get("animations") or []
    if not nodes or not meshes or not views:
        raise CharacterAdmissionError(f"{path}: custom model must contain nodes, meshes and bufferViews.")

    decoded_views: dict[int, tuple[float, ...]] = {}

    def buffer(view_index: int, label: str) -> tuple[float, ...]:
        if not isinstance(view_index, int) or view_index < 0 or view_index >= len(views):
            raise CharacterAdmissionError(label + ": references an invalid bufferView index.")
        if view_index not in decoded_views:
            view = views[view_index]
            if not isinstance(view, dict):
                raise CharacterAdmissionError(label + ": bufferView is not an object.")
            offset = int(view.get("byteOffset", -1))
            length = int(view.get("byteLength", -1))
            absolute = binary_start + offset
            if offset < 0 or length <= 0 or absolute + length > binary_end:
                raise CharacterAdmissionError(label + ": bufferView lies outside BIN chunk.")
            decoded_views[view_index] = _read_floats(data, absolute, length, label)
        return decoded_views[view_index]

    node_names: list[str] = []
    node_children: list[tuple[int, ...]] = []
    parent_indices = [-1] * len(nodes)
    geometry: list[tuple[str, int]] = []
    vertex_count = 0

    for node_index, node in enumerate(nodes):
        if not isinstance(node, dict):
            raise CharacterAdmissionError(f"{path}: node {node_index} is not an object.")
        node_name = str(node.get("name") or "")
        if not node_name:
            raise CharacterAdmissionError(f"{path}: node {node_index} has no stable name.")
        translation = node.get("translation")
        if translation is not None:
            if len(translation) < 3 or any(not math.isfinite(float(value)) for value in translation[:3]):
                raise CharacterAdmissionError(f"{path}: node {node_name} has invalid translation.")
        node_names.append(node_name)

        children = tuple(int(child) for child in (node.get("children") or []))
        for child in children:
            if child < 0 or child >= len(nodes) or child == node_index:
                raise CharacterAdmissionError(f"{path}: node {node_name} has invalid child index.")
            if parent_indices[child] >= 0:
                raise CharacterAdmissionError(f"{path}: child node has multiple parents.")
            parent_indices[child] = node_index
        node_children.append(children)

        mesh_index = int(node.get("mesh", -1))
        if mesh_index < -1:
            raise CharacterAdmissionError(f"{path}: node {node_name} has a negative mesh index.")
        hierarchy_only = (
            node_name in ("Mount", "Arms")
            or mesh_index < 0
            or (node_index == 0 and bool(children))
        )
        if not hierarchy_only:
            if mesh_index >= len(meshes):
                raise CharacterAdmissionError(f"{path}: node {node_name} references an unknown mesh.")
            mesh = meshes[mesh_index]
            primitives = (mesh or {}).get("primitives") or []
            if not primitives or not isinstance(primitives[0], dict):
                raise CharacterAdmissionError(f"{path}: mesh {mesh_index} has no primitive.")
            attributes = primitives[0].get("attributes") or {}
            if not isinstance(attributes, dict) or "POSITION" not in attributes or "COLOR_0" not in attributes:
                raise CharacterAdmissionError(f"{path}: mesh {mesh_index} lacks POSITION/COLOR_0 views.")
            positions = buffer(int(attributes["POSITION"]), node_name + ".POSITION")
            colors = buffer(int(attributes["COLOR_0"]), node_name + ".COLOR_0")
            if not positions or len(positions) % 9 or len(colors) != len(positions):
                raise CharacterAdmissionError(f"{path}: mesh {mesh_index} has inconsistent unindexed triangle data.")
            count = len(positions) // 3
            geometry.append((node_name, count))
            vertex_count += count

    if len(node_names) != len(set(node_names)):
        raise CharacterAdmissionError(f"{path}: duplicate node names make rig identity ambiguous.")
    if parent_indices[0] >= 0:
        raise CharacterAdmissionError(f"{path}: node zero must be the hierarchy root.")
    for node_index in range(1, len(parent_indices)):
        if parent_indices[node_index] < 0:
            raise CharacterAdmissionError(f"{path}: hierarchy contains a disconnected node.")
        cursor = node_index
        for _ in range(len(parent_indices)):
            parent = parent_indices[cursor]
            if parent < 0:
                break
            cursor = parent
        if cursor != 0:
            raise CharacterAdmissionError(f"{path}: hierarchy does not terminate at node zero.")

    animation_names: list[str] = []
    channel_signature: list[tuple[str, str, int]] = []
    value_signature: list[tuple[str, str, tuple[float, ...], tuple[float, ...]]] = []
    for animation_index, animation in enumerate(animations):
        if not isinstance(animation, dict):
            raise CharacterAdmissionError(f"{path}: animation {animation_index} is invalid.")
        name = str(animation.get("name") or "")
        if not name or name in animation_names:
            raise CharacterAdmissionError(f"{path}: animation clip names must be non-empty and unique.")
        animation_names.append(name)
        channels = animation.get("channels")
        samplers = animation.get("samplers")
        if channels is None or samplers is None:
            raise CharacterAdmissionError(f"{path}: animation {name} has no channels/samplers.")
        for channel in channels:
            if not isinstance(channel, dict):
                raise CharacterAdmissionError(f"{path}: animation {name} contains an invalid channel.")
            target = channel.get("target") or {}
            node_index = int(target.get("node", -1))
            path_name = str(target.get("path") or "")
            sampler_index = int(channel.get("sampler", -1))
            if node_index < 0 or node_index >= len(node_names):
                raise CharacterAdmissionError(f"{path}: animation {name} targets an invalid rig node.")
            if path_name not in ("translation", "rotation", "scale"):
                raise CharacterAdmissionError(f"{path}: animation {name} has unsupported path {path_name}.")
            if sampler_index < 0 or sampler_index >= len(samplers):
                raise CharacterAdmissionError(f"{path}: animation {name} uses an invalid sampler.")
            sampler = samplers[sampler_index]
            if not isinstance(sampler, dict):
                raise CharacterAdmissionError(f"{path}: animation {name} has a null sampler.")
            times = buffer(int(sampler.get("input", -1)), name + ".time")
            values = buffer(int(sampler.get("output", -1)), name + ".value")
            axes = 4 if path_name == "rotation" else 3
            if not times or len(values) != len(times) * axes:
                raise CharacterAdmissionError(f"{path}: animation {name} key/value arrays do not match.")
            if any(times[index] < times[index - 1] for index in range(1, len(times))):
                raise CharacterAdmissionError(f"{path}: animation {name} key times are not ordered.")
            node_name = node_names[node_index]
            channel_signature.append((name + "/" + node_name, path_name, len(times)))
            value_signature.append((name + "/" + node_name, path_name, times, values))

    if not animation_names:
        raise CharacterAdmissionError(f"{path}: no animation clips are present.")

    return ModelFacts(
        name=path.stem,
        byte_size=len(data),
        node_names=tuple(node_names),
        node_children=tuple(node_children),
        geometry_by_node=tuple(geometry),
        mesh_sections=len(geometry),
        vertices=vertex_count,
        animation_names=tuple(animation_names),
        animation_channel_signature=tuple(channel_signature),
        animation_value_signature=tuple(value_signature),
    )


def compare_mobile_pair(full: ModelFacts, mobile: ModelFacts) -> dict[str, Any]:
    """A mobile tier must preserve hierarchy and every sampled animation value."""
    if not full.node_names or not mobile.node_names:
        raise CharacterAdmissionError(f"{mobile.name}: empty hierarchy.")
    valid_root_names = (full.node_names[0], full.node_names[0] + "Mobile")
    if mobile.node_names[0] not in valid_root_names:
        raise CharacterAdmissionError(f"{mobile.name}: root identity changed unexpectedly.")
    if full.node_names[1:] != mobile.node_names[1:]:
        raise CharacterAdmissionError(f"{mobile.name}: non-root rig/bone node names changed.")
    if full.node_children != mobile.node_children:
        raise CharacterAdmissionError(f"{mobile.name}: node parent/child topology changed.")
    if tuple(name for name, _ in full.geometry_by_node) != tuple(name for name, _ in mobile.geometry_by_node):
        raise CharacterAdmissionError(f"{mobile.name}: rendered geometry is attached to different rig nodes.")
    if full.mesh_sections != mobile.mesh_sections:
        raise CharacterAdmissionError(f"{mobile.name}: mesh section count changed.")
    if full.animation_names != mobile.animation_names:
        raise CharacterAdmissionError(f"{mobile.name}: animation clip names/order changed.")
    if full.animation_channel_signature != mobile.animation_channel_signature:
        raise CharacterAdmissionError(f"{mobile.name}: animation channel/key signature changed.")
    if full.animation_value_signature != mobile.animation_value_signature:
        raise CharacterAdmissionError(f"{mobile.name}: animation key times or values changed.")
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
        "meshSections": full.mesh_sections,
        "animationClips": len(full.animation_names),
        "animationChannels": len(full.animation_channel_signature),
        "hierarchyParity": True,
        "animationParity": True,
        "not_a_new_base_family": True,
    }


def validate_runtime_representation_contract(root: Path, manifest: dict[str, Any]) -> dict[str, Any]:
    """Prove that the six .bytes Mobile pairs are not mislabeled as skinned humanoids."""
    contract = manifest.get("runtimeRepresentationContract")
    if not isinstance(contract, dict):
        raise CharacterAdmissionError("Admission manifest must declare runtimeRepresentationContract.")

    expected = {
        "classification": "rigid_hierarchy_transform_animated",
        "sourceFormat": "GLB v2 custom subset packed as Resources TextAsset .bytes",
        "vertexSkinning": "not_supported",
        "skinnedMeshRenderer": False,
        "humanoidAvatar": False,
        "bindPoses": False,
        "jointWeights": False,
        "animationComponent": "UnityEngine.Animation (legacy)",
        "runtimeLoader": "FieldModels.Read(byte[])",
    }
    for key, value in expected.items():
        if contract.get(key) != value:
            raise CharacterAdmissionError(
                f"runtimeRepresentationContract.{key} must be {value!r}."
            )

    runtime = (root / "Assets/Scripts/World/FieldModels.cs").read_text(encoding="utf-8")
    required_tokens = (
        "GameObject Read(byte[] bytes)",
        "go.AddComponent<MeshFilter>().sharedMesh = mesh;",
        "go.AddComponent<MeshRenderer>().sharedMaterial = Surface;",
        "root.AddComponent<Animation>()",
        "clip.SetCurve(path, typeof(Transform), property + \"xyzw\"[axis], new AnimationCurve(keys))",
        "public int POSITION, COLOR_0;",
    )
    for token in required_tokens:
        if token not in runtime:
            raise CharacterAdmissionError(
                "FieldModels custom .bytes runtime contract changed; expected token: " + token
            )

    forbidden_tokens = (
        "SkinnedMeshRenderer",
        "Mesh.bindposes",
        "BoneWeight",
        "JOINTS_0",
        "WEIGHTS_0",
    )
    present = [token for token in forbidden_tokens if token in runtime]
    if present:
        raise CharacterAdmissionError(
            "FieldModels custom .bytes reader unexpectedly contains skinning support; "
            "review the representation contract before changing admission labels: " +
            ", ".join(present)
        )

    mobile_records = list(manifest.get("mobileTiers") or [])
    for record in mobile_records:
        if record.get("runtimeRepresentation") != expected["classification"]:
            raise CharacterAdmissionError(
                f"{record.get('model', '(unknown)')}: mobile tier representation label is missing or incorrect."
            )
        if record.get("vertexSkinning") is not False or record.get("skinnedMeshRenderer") is not False:
            raise CharacterAdmissionError(
                f"{record.get('model', '(unknown)')}: a rigid transform tier cannot claim vertex skinning."
            )

    return {
        "classification": expected["classification"],
        "skinnedMeshRenderer": False,
        "humanoidAvatar": False,
        "vertexSkinning": False,
        "meshBinding": "MeshFilter+MeshRenderer per rendered node",
        "animation": "Legacy Animation using Transform local position/rotation/scale curves",
        "sourceAttributes": ["POSITION", "COLOR_0"],
        "validatedAgainst": "Assets/Scripts/World/FieldModels.cs",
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

    runtime_representation = validate_runtime_representation_contract(root, manifest)

    resolver_source = (root / "Assets/Scripts/World/FieldModels.cs").read_text(encoding="utf-8")
    if (
        "ResolveMobileVariant" not in resolver_source
        or "Application.isMobilePlatform" not in resolver_source
        or "GameSettings.Current.qualityLevel" not in resolver_source
        or 'Resources.Load<TextAsset>("Models/" + mobileName)' not in resolver_source
        or "name = ResolveMobileVariant(name)" not in resolver_source
    ):
        raise CharacterAdmissionError("FieldModels mobile Performance-tier resolver contract is missing.")

    pair_reports = []
    seen = set()
    seen_guids = set()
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
        guid_match = re.search(r"(?m)^guid: ([0-9a-f]{32})$", meta)
        if not guid_match or guid_match.group(1) in seen_guids:
            raise CharacterAdmissionError(f"{family}: Mobile sidecar GUID is missing or duplicated.")
        seen_guids.add(guid_match.group(1))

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
        if measured["meshSections"] != int(record.get("meshSections", -1)):
            raise CharacterAdmissionError(f"{family}: mesh section count differs from the admission manifest.")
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
    if not all((models_root / f"{family}Mobile.bytes").is_file() for family in existing_mobile_families):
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
        "runtimeRepresentation": runtime_representation,
        "mobilePairs": pair_reports,
        "limitations": [
            "The six custom .bytes Mobile tiers are rigid node meshes animated by Transform curves; they have no SkinnedMeshRenderer, bind poses, joint weights or Humanoid Avatar.",
            "These lightweight render tiers are not substitutes for skinned high-fidelity human hero/enemy models or realistic skeletal deformation.",
            "This audit verifies hydrated custom GLB structure and FieldModels resolution, not Unity Editor import or Avatar retargeting.",
            "It verifies animation buffer values; upstream bidirectional geometric surface-distance results are retained as source provenance.",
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
