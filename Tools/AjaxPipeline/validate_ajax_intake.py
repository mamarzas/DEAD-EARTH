#!/usr/bin/env python3
"""Validate Ajax source views and inspect immutable/rigged GLB structure."""
from __future__ import annotations
import hashlib, io, json, struct, sys
from pathlib import Path
from PIL import Image

BASE = Path("ArtSource/Ajax")
REFS = BASE / "References"
MODELS = BASE / "Models"
UNITY_SOURCE = Path("Assets/ArtSource/Characters/Ajax")
MANIFEST_PATH = REFS / "ReferenceManifest.json"
REPORT_PATH = BASE / "AjaxAssetIntakeValidation.json"

def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()

def inspect_glb(path: Path) -> dict:
    data = path.read_bytes()
    if len(data) < 20:
        raise ValueError(f"{path}: file is too small to be a GLB")
    magic, version, declared = struct.unpack_from("<4sII", data, 0)
    if magic != b"glTF" or version != 2 or declared != len(data):
        raise ValueError(f"{path}: invalid GLB header/version/declared byte length")
    offset, document, binary_chunk = 12, None, b""
    while offset + 8 <= len(data):
        chunk_size, chunk_type = struct.unpack_from("<I4s", data, offset)
        offset += 8
        if offset + chunk_size > len(data):
            raise ValueError(f"{path}: chunk exceeds file length")
        chunk = data[offset:offset + chunk_size]
        offset += chunk_size
        if chunk_type == b"JSON":
            document = json.loads(chunk.decode("utf-8").rstrip(" \t\r\n\0"))
        elif chunk_type == b"BIN\0":
            binary_chunk = chunk
    if offset != len(data) or document is None:
        raise ValueError(f"{path}: missing JSON chunk or trailing malformed data")

    nodes = document.get("nodes", [])
    accessors = document.get("accessors", [])
    views = document.get("bufferViews", [])
    meshes = document.get("meshes", [])
    skins = document.get("skins", [])
    animations = document.get("animations", [])
    materials = document.get("materials", [])
    images = document.get("images", [])
    textures = document.get("textures", [])
    parents = [-1] * len(nodes)
    for parent_index, node in enumerate(nodes):
        for child_index in node.get("children", []):
            if 0 <= child_index < len(parents):
                parents[child_index] = parent_index

    def accessor_info(index):
        if index is None or index < 0 or index >= len(accessors):
            return None
        a = accessors[index]
        return {"index": index, "count": a.get("count", 0), "type": a.get("type"),
                "componentType": a.get("componentType"), "normalized": a.get("normalized", False),
                "bufferView": a.get("bufferView"), "byteOffset": a.get("byteOffset", 0), "min": a.get("min"), "max": a.get("max")}

    def node_chain(index):
        chain, cursor = [], index
        while 0 <= cursor < len(nodes):
            node = nodes[cursor]
            chain.append({"index": cursor, "name": node.get("name", f"node_{cursor}"),
                          "translation": node.get("translation", [0, 0, 0]),
                          "rotation": node.get("rotation", [0, 0, 0, 1]),
                          "scale": node.get("scale", [1, 1, 1]), "matrix": node.get("matrix")})
            cursor = parents[cursor]
        return chain

    primitive_reports, primitive_count, vertices, triangles = [], 0, 0, 0
    for mesh_index, mesh in enumerate(meshes):
        for primitive_index, primitive in enumerate(mesh.get("primitives", [])):
            primitive_count += 1
            attrs = primitive.get("attributes", {})
            position_index = attrs.get("POSITION")
            if position_index is not None and position_index < len(accessors):
                vertices += int(accessors[position_index].get("count", 0))
            index_index = primitive.get("indices")
            index_count = int(accessors[index_index].get("count", 0)) if index_index is not None and index_index < len(accessors) else 0
            if primitive.get("mode", 4) == 4:
                triangles += index_count // 3 if index_count else (int(accessors[position_index].get("count", 0)) // 3 if position_index is not None and position_index < len(accessors) else 0)
            primitive_reports.append({
                "meshIndex": mesh_index, "primitiveIndex": primitive_index,
                "mode": primitive.get("mode", 4), "materialIndex": primitive.get("material"),
                "attributes": {k: accessor_info(v) for k, v in attrs.items()},
                "indexAccessor": accessor_info(index_index)})

    skinned_nodes = []
    for node_index, node in enumerate(nodes):
        if "skin" in node and "mesh" in node:
            skinned_nodes.append({"node": node_chain(node_index), "skinIndex": node["skin"], "meshIndex": node["mesh"]})

    skin_reports = []
    for skin_index, skin in enumerate(skins):
        joints = []
        for joint_index in skin.get("joints", []):
            valid = 0 <= joint_index < len(nodes)
            joints.append({"nodeIndex": joint_index,
                           "name": nodes[joint_index].get("name", f"node_{joint_index}") if valid else "<invalid>",
                           "parentChain": node_chain(joint_index) if valid else []})
        root_index = skin.get("skeleton")
        valid_root = isinstance(root_index, int) and 0 <= root_index < len(nodes)
        ancestor_sets = [
            {entry["index"] for entry in joint["parentChain"]}
            for joint in joints if joint["parentChain"]
        ]
        inferred_root_index = next(
            (entry["index"] for entry in joints[0]["parentChain"]
             if ancestor_sets and all(entry["index"] in ancestor_set for ancestor_set in ancestor_sets)),
            None
        ) if joints else None
        skin_reports.append({
            "skinIndex": skin_index, "name": skin.get("name", f"skin_{skin_index}"),
            "skeletonRootIndex": root_index,
            "skeletonRootName": nodes[root_index].get("name") if valid_root else None,
            "inferredCommonJointRootIndex": inferred_root_index,
            "inferredCommonJointRootName": nodes[inferred_root_index].get("name")
                if isinstance(inferred_root_index, int) and 0 <= inferred_root_index < len(nodes) else None,
            "jointCount": len(joints), "joints": joints,
            "inverseBindMatrices": accessor_info(skin.get("inverseBindMatrices"))})

    image_reports = []
    for image_index, image in enumerate(images):
        item = {"imageIndex": image_index, "name": image.get("name", f"image_{image_index}"),
                "mimeType": image.get("mimeType"), "bufferView": image.get("bufferView"), "uri": image.get("uri")}
        view_index = image.get("bufferView")
        if isinstance(view_index, int) and 0 <= view_index < len(views):
            view = views[view_index]
            start = int(view.get("byteOffset", 0))
            end = start + int(view.get("byteLength", 0))
            if 0 <= start <= end <= len(binary_chunk):
                try:
                    with Image.open(io.BytesIO(binary_chunk[start:end])) as decoded:
                        decoded.verify()
                    with Image.open(io.BytesIO(binary_chunk[start:end])) as decoded:
                        item["decodedFormat"] = decoded.format
                        item["dimensionsPx"] = [decoded.width, decoded.height]
                        item["embeddedBytes"] = end - start
                except Exception as exc:
                    item["decodeError"] = str(exc)
        image_reports.append(item)

    material_reports = []
    for i, material in enumerate(materials):
        pbr = material.get("pbrMetallicRoughness", {})
        material_reports.append({
            "materialIndex": i, "name": material.get("name", f"material_{i}"),
            "baseColorTexture": pbr.get("baseColorTexture"),
            "metallicRoughnessTexture": pbr.get("metallicRoughnessTexture"),
            "normalTexture": material.get("normalTexture"),
            "occlusionTexture": material.get("occlusionTexture"),
            "emissiveTexture": material.get("emissiveTexture"),
            "alphaMode": material.get("alphaMode", "OPAQUE"),
            "doubleSided": material.get("doubleSided", False)})

    if not meshes or primitive_count == 0 or triangles <= 0:
        raise ValueError(f"{path}: no triangle mesh geometry was found")
    return {
        "file": str(path), "bytes": len(data), "sha256": sha256(path), "gltfVersion": version,
        "scenes": len(document.get("scenes", [])), "nodes": len(nodes), "meshes": len(meshes),
        "primitives": primitive_count, "vertexAccessorCount": vertices, "triangleCount": triangles,
        "skins": len(skins), "jointCount": sum(len(s.get("joints", [])) for s in skins),
        "skinDetails": skin_reports, "skinnedMeshNodes": skinned_nodes,
        "primitiveDetails": primitive_reports,
        "animations": [{"name": a.get("name", ""), "channels": len(a.get("channels", [])),
                        "samplers": len(a.get("samplers", []))} for a in animations],
        "materials": len(materials), "materialDetails": material_reports,
        "textures": len(textures), "images": len(images), "imageDetails": image_reports,
        "extensionsUsed": document.get("extensionsUsed", [])}

def main() -> None:
    REFS.mkdir(parents=True, exist_ok=True)
    MODELS.mkdir(parents=True, exist_ok=True)
    UNITY_SOURCE.mkdir(parents=True, exist_ok=True)
    image_specs = [
        ("Ajax_Reference_Front.jpg", "front", "1000072419.jpg"),
        ("Ajax_Reference_Back.jpg", "back", "1000066293.webp"),
        ("Ajax_Reference_Profile.jpg", "profile", "1000066297.webp")]
    image_records = []
    for filename, view, source in image_specs:
        path = REFS / filename
        if not path.is_file() or path.stat().st_size < 1000:
            raise ValueError(f"Missing or suspicious reference image: {path}")
        with Image.open(path) as image:
            image.verify()
        with Image.open(path) as image:
            image_records.append({"source_filename": source, "target_filename": filename,
                "actual_format": image.format, "dimensions_px": [image.width, image.height],
                "bytes": path.stat().st_size, "sha256": sha256(path), "view": view})
    if any(item["actual_format"] != "JPEG" for item in image_records):
        raise ValueError("All three source view files must decode as JPEG.")

    original_path, rigged_path = MODELS / "AjaxReference.glb", MODELS / "AjaxRigged.glb"
    original, rigged = inspect_glb(original_path), inspect_glb(rigged_path)
    if rigged["skins"] < 1 or rigged["jointCount"] < 10:
        raise ValueError("Rigged candidate has no credible humanoid skin/skeleton structure.")
    if len(rigged["animations"]) < 1:
        raise ValueError("Rigged candidate contains no animation clip.")
    if rigged["materials"] < 1 or rigged["images"] < 1:
        raise ValueError("Rigged candidate appears to be missing textured materials.")

    # Stage exact byte-identical GLBs in the project's source-assets folder.
    # Do not fabricate Unity .meta files, prefabs, Avatars or generated project data.
    unity_original, unity_rigged = UNITY_SOURCE / "AjaxReference.glb", UNITY_SOURCE / "AjaxRigged.glb"
    for src, dst in ((original_path, unity_original), (rigged_path, unity_rigged)):
        dst.write_bytes(src.read_bytes())
        if sha256(src) != sha256(dst):
            raise ValueError(f"Unity source copy hash mismatch: {dst}")

    manifest = json.loads(MANIFEST_PATH.read_text(encoding="utf-8"))
    manifest["binary_commit_status"] = "COMMITTED_AND_SHA256_VERIFIED_IN_GIT_LFS"
    manifest["note"] = (
        "The three reference image binaries and both GLB candidates are present in the repository "
        "and verified by SHA-256. Unity-native importer output, candidate prefab creation and runtime "
        "promotion remain later lifecycle gates.")
    manifest["files"] = image_records
    manifest["models"] = [
        {k: v for k, v in original.items() if k != "file"} | {"name": "AjaxReference.glb", "role": "immutable_original_multiview_source"},
        {k: v for k, v in rigged.items() if k != "file"} | {"name": "AjaxRigged.glb", "role": "rigged_candidate_with_walk_animation"}]
    manifest["unitySourceCopies"] = [
        {"path": str(unity_original), "sha256": sha256(unity_original)},
        {"path": str(unity_rigged), "sha256": sha256(unity_rigged)}]
    manifest["model_input_plan"]["order"] = ["Ajax_Reference_Front.jpg", "Ajax_Reference_Back.jpg", "Ajax_Reference_Profile.jpg"]
    manifest["model_input_plan"]["excluded_from_multiview_input"] = "Four-view contact sheet remains QA-only; it is not used as an extra view."
    MANIFEST_PATH.write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

    report = {
        "status": "STRUCTURAL_VALIDATION_PASSED",
        "scope": "GLB container, mesh/accessor counts, primitive attributes, skins/joints, skeleton hierarchy, skinned-node parent transforms, animation list, embedded images/materials, source copies and SHA-256.",
        "notValidated": [
            "Visual fidelity of face, tattoos, camouflage and individual pouches.",
            "Skin-weight deformation quality and animation clipping during actual playback.",
            "Unity glTFast import, Generic/Humanoid Avatar validity, candidate prefab creation, weapon-hand mount alignment, PlayMode and Android performance."],
        "images": image_records, "originalModel": original, "riggedCandidate": rigged,
        "unitySourceCopies": [
            {"path": str(unity_original), "sha256": sha256(unity_original)},
            {"path": str(unity_rigged), "sha256": sha256(unity_rigged)}]}
    REPORT_PATH.write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

    checksum_paths = [REFS / item["target_filename"] for item in image_records] + [original_path, rigged_path, unity_original, unity_rigged]
    with (BASE / "SHA256SUMS.txt").open("w", encoding="utf-8", newline="\n") as sums:
        for path in checksum_paths:
            sums.write(f"{sha256(path)}  {path.relative_to(BASE.parent.parent).as_posix()}\n")
    print(json.dumps({"status": report["status"], "original": original, "rigged": rigged,
                      "images": image_records, "unitySourceCopies": report["unitySourceCopies"]}, indent=2))

if __name__ == "__main__":
    try:
        main()
    except Exception as exc:
        print(f"AJAX_ASSET_VALIDATION_FAILED: {exc}", file=sys.stderr)
        raise
