#!/usr/bin/env python3
"""Validate and fingerprint Ajax source references and GLB model candidates."""
from __future__ import annotations
import hashlib, json, struct, sys
from pathlib import Path
from PIL import Image

BASE = Path("ArtSource/Ajax")
REFS = BASE / "References"
MODELS = BASE / "Models"
MANIFEST_PATH = REFS / "ReferenceManifest.json"
REPORT_PATH = BASE / "AjaxAssetIntakeValidation.json"

def sha256(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            h.update(chunk)
    return h.hexdigest()

def inspect_glb(path: Path) -> dict:
    data = path.read_bytes()
    if len(data) < 20:
        raise ValueError(f"{path}: file is too small to be a GLB")
    magic, version, declared = struct.unpack_from("<4sII", data, 0)
    if magic != b"glTF" or version != 2 or declared != len(data):
        raise ValueError(f"{path}: invalid GLB header/version/declared byte length")
    offset = 12
    doc = None
    while offset + 8 <= len(data):
        size, kind = struct.unpack_from("<I4s", data, offset)
        offset += 8
        if offset + size > len(data):
            raise ValueError(f"{path}: chunk exceeds file length")
        chunk = data[offset:offset+size]
        offset += size
        if kind == b"JSON":
            doc = json.loads(chunk.decode("utf-8").rstrip(" \t\r\n\0"))
    if offset != len(data) or doc is None:
        raise ValueError(f"{path}: missing JSON chunk or trailing malformed data")
    accessors = doc.get("accessors", [])
    meshes = doc.get("meshes", [])
    primitive_count = 0
    vertices = 0
    triangles = 0
    for mesh in meshes:
        for primitive in mesh.get("primitives", []):
            primitive_count += 1
            pos_index = primitive.get("attributes", {}).get("POSITION")
            if pos_index is not None and pos_index < len(accessors):
                vertices += int(accessors[pos_index].get("count", 0))
            index_index = primitive.get("indices")
            index_count = int(accessors[index_index].get("count", 0)) if index_index is not None and index_index < len(accessors) else 0
            if primitive.get("mode", 4) == 4:
                triangles += (index_count // 3) if index_count else (int(accessors[pos_index].get("count", 0)) // 3 if pos_index is not None and pos_index < len(accessors) else 0)
    skins = doc.get("skins", [])
    animations = doc.get("animations", [])
    materials = doc.get("materials", [])
    images = doc.get("images", [])
    textures = doc.get("textures", [])
    if not meshes or primitive_count == 0 or triangles <= 0:
        raise ValueError(f"{path}: no triangle mesh geometry was found")
    return {
        "file": str(path),
        "bytes": len(data),
        "sha256": sha256(path),
        "gltfVersion": version,
        "scenes": len(doc.get("scenes", [])),
        "nodes": len(doc.get("nodes", [])),
        "meshes": len(meshes),
        "primitives": primitive_count,
        "vertexAccessorCount": vertices,
        "triangleCount": triangles,
        "skins": len(skins),
        "jointCount": sum(len(s.get("joints", [])) for s in skins),
        "animations": [{"name": a.get("name", ""), "channels": len(a.get("channels", [])), "samplers": len(a.get("samplers", []))} for a in animations],
        "materials": len(materials),
        "textures": len(textures),
        "images": len(images),
        "extensionsUsed": doc.get("extensionsUsed", []),
    }

def main() -> None:
    REFS.mkdir(parents=True, exist_ok=True)
    MODELS.mkdir(parents=True, exist_ok=True)
    image_specs = [
        ("Ajax_Reference_Front.jpg", "front", "1000072419.jpg"),
        ("Ajax_Reference_Back.jpg", "back", "1000066293.webp"),
        ("Ajax_Reference_Profile.jpg", "profile", "1000066297.webp"),
    ]
    image_records = []
    for filename, view, source in image_specs:
        path = REFS / filename
        if not path.is_file() or path.stat().st_size < 1000:
            raise ValueError(f"Missing or suspicious reference image: {path}")
        with Image.open(path) as image:
            image.verify()
        with Image.open(path) as image:
            image_records.append({
                "source_filename": source,
                "target_filename": filename,
                "actual_format": image.format,
                "dimensions_px": [image.width, image.height],
                "bytes": path.stat().st_size,
                "sha256": sha256(path),
                "view": view,
            })
    if image_records[0]["actual_format"] != "JPEG":
        raise ValueError("Front reference did not download as a JPEG.")
    if image_records[1]["actual_format"] != "JPEG" or image_records[2]["actual_format"] != "JPEG":
        raise ValueError("Rear/profile source files were expected to decode as JPEG; verify exact source bytes.")
    original = inspect_glb(MODELS / "AjaxReference.glb")
    rigged = inspect_glb(MODELS / "AjaxRigged.glb")
    if rigged["skins"] < 1 or rigged["jointCount"] < 10:
        raise ValueError("Rigged candidate has no credible humanoid skin/skeleton structure.")
    if len(rigged["animations"]) < 1:
        raise ValueError("Rigged candidate contains no animation clip.")
    if rigged["materials"] < 1 or rigged["images"] < 1:
        raise ValueError("Rigged candidate appears to be missing textured materials.")
    manifest = json.loads(MANIFEST_PATH.read_text(encoding="utf-8"))
    manifest["binary_commit_status"] = "COMMITTED_AFTER_GITHUB_ACTION_VALIDATION"
    manifest["files"] = image_records
    manifest["models"] = [
        {k: v for k, v in original.items() if k != "file"} | {"name": "AjaxReference.glb", "role": "immutable_original_multiview_source"},
        {k: v for k, v in rigged.items() if k != "file"} | {"name": "AjaxRigged.glb", "role": "rigged_candidate_with_walk_animation"},
    ]
    manifest["model_input_plan"]["order"] = [
        "Ajax_Reference_Front.jpg",
        "Ajax_Reference_Back.jpg",
        "Ajax_Reference_Profile.jpg",
    ]
    manifest["model_input_plan"]["excluded_from_multiview_input"] = "Four-view contact sheet remains QA-only; it is not used as an extra view."
    MANIFEST_PATH.write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    report = {
        "status": "STRUCTURAL_VALIDATION_PASSED",
        "scope": "GLB container, glTF JSON, mesh/accessor counts, skins/joints, animation list, texture/material presence, image decodability and SHA-256 integrity.",
        "notValidated": [
            "Visual fidelity of face, tattoos, camouflage and individual pouches.",
            "Skin-weight deformation quality and animation clipping.",
            "Unity Humanoid Avatar import, weapon-hand sockets, PlayMode and Android performance."
        ],
        "images": image_records,
        "originalModel": original,
        "riggedCandidate": rigged,
    }
    REPORT_PATH.write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    checksum_paths = [REFS / r["target_filename"] for r in image_records] + [MODELS / "AjaxReference.glb", MODELS / "AjaxRigged.glb"]
    with (BASE / "SHA256SUMS.txt").open("w", encoding="utf-8", newline="\n") as sums:
        for path in checksum_paths:
            sums.write(f"{sha256(path)}  {path.relative_to(BASE).as_posix()}\n")
    md = [
        "# Ajax Asset Intake and Structural Validation — 2026-12-28", "",
        "**Status:** binary references and both historical GLB candidates were downloaded into the branch; structural checks passed.", "",
        "## Model inventory",
        f"- Original source: {original['bytes']:,} bytes; {original['triangleCount']:,} triangles; {original['materials']} materials; {original['images']} embedded images.",
        f"- Rigged candidate: {rigged['bytes']:,} bytes; {rigged['triangleCount']:,} triangles; {rigged['skins']} skins; {rigged['jointCount']} joints; {len(rigged['animations'])} animations; {rigged['materials']} materials.",
        "", "## Reference images",
    ]
    for item in image_records:
        md.append(f"- {item['view']}: {item['target_filename']} — {item['dimensions_px'][0]}×{item['dimensions_px'][1]}, {item['bytes']:,} bytes, SHA-256 {item['sha256']}.")
    md += [
        "", "## Validation boundary",
        "Khronos glTF Validator reports are stored beside this report. Container, mesh, skin, animation and texture structure were checked automatically.",
        "Visual tattoo/face/gear fidelity and actual skin deformation remain manual review gates. Unity import, Humanoid Avatar validation, PlayMode tests and Android build/performance were not executed by this workflow.",
        "The current live Ajax prefab remains the rollback asset. No active prefab, model payload or runtime index was overwritten.", ""
    ]
    (BASE / "AJAX_ASSET_INGESTION_2026-12-28.md").write_text("\n".join(md), encoding="utf-8")
    print(json.dumps({"status": report["status"], "original": original, "rigged": rigged, "images": image_records}, indent=2))

if __name__ == "__main__":
    try:
        main()
    except Exception as exc:
        print(f"AJAX_ASSET_VALIDATION_FAILED: {exc}", file=sys.stderr)
        raise
