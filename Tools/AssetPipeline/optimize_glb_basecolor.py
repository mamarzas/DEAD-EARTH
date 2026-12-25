#!/usr/bin/env python3
"""Conservatively optimize embedded opaque base-color textures in a glTF 2.0 GLB.

Requires Pillow: python -m pip install Pillow

Only opaque RGB images used exclusively as baseColorTexture are eligible for
JPEG recompression. Alpha and non-color data (normal, metallic/roughness,
occlusion, emissive) are preserved. Source files are never modified.
"""
from __future__ import annotations
import argparse
import hashlib
import io
import json
import os
import struct
from PIL import Image

JSON_CHUNK = 0x4E4F534A
BIN_CHUNK = 0x004E4942


def sha256(path: str) -> str:
    digest = hashlib.sha256()
    with open(path, "rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def parse_glb(path: str):
    data = open(path, "rb").read()
    if len(data) < 20:
        raise ValueError("File is too small to be a GLB.")
    magic, version, declared_length = struct.unpack_from("<4sII", data, 0)
    if magic != b"glTF" or version != 2 or declared_length != len(data):
        raise ValueError("Expected a valid glTF 2.0 GLB with matching declared length.")
    chunks, offset = [], 12
    while offset < len(data):
        if offset + 8 > len(data):
            raise ValueError("Truncated GLB chunk header.")
        length, kind = struct.unpack_from("<II", data, offset)
        offset += 8
        payload = data[offset:offset + length]
        if len(payload) != length:
            raise ValueError("Truncated GLB chunk payload.")
        chunks.append((kind, payload))
        offset += length
    json_chunks = [payload for kind, payload in chunks if kind == JSON_CHUNK]
    bin_chunks = [payload for kind, payload in chunks if kind == BIN_CHUNK]
    if len(json_chunks) != 1 or len(bin_chunks) != 1:
        raise ValueError("Expected exactly one JSON and one BIN chunk.")
    document = json.loads(json_chunks[0].rstrip(b" \\t\\r\\n\\0"))
    return document, bytearray(bin_chunks[0])


def eligible_base_color_images(document):
    textures = document.get("textures", [])
    base_color, other = set(), set()
    for material in document.get("materials", []):
        pbr = material.get("pbrMetallicRoughness", {})
        slot = pbr.get("baseColorTexture")
        if slot is not None:
            texture = textures[slot["index"]]
            if "source" in texture:
                base_color.add(texture["source"])
        for slot_name in ("metallicRoughnessTexture",):
            slot = pbr.get(slot_name)
            if slot is not None and "source" in textures[slot["index"]]:
                other.add(textures[slot["index"]]["source"])
        for slot_name in ("normalTexture", "occlusionTexture", "emissiveTexture"):
            slot = material.get(slot_name)
            if slot is not None and "source" in textures[slot["index"]]:
                other.add(textures[slot["index"]]["source"])
    return sorted(base_color - other)


def optimize(source: str, destination: str, max_dimension: int = 2048, quality: int = 92):
    document, original_bin = parse_glb(source)
    eligible = eligible_base_color_images(document)
    replacement_by_view, image_audit = {}, []

    for image_index in eligible:
        image_ref = document["images"][image_index]
        if "bufferView" not in image_ref:
            continue
        view_index = image_ref["bufferView"]
        view = document["bufferViews"][view_index]
        start = view.get("byteOffset", 0)
        raw = bytes(original_bin[start:start + view["byteLength"]])
        decoded = Image.open(io.BytesIO(raw))
        decoded.load()
        if decoded.mode not in ("RGB", "L") or "A" in decoded.getbands():
            continue
        image = decoded.convert("RGB")
        source_size = image.size
        if max(image.size) > max_dimension:
            scale = max_dimension / max(image.size)
            target_size = (
                max(1, round(image.width * scale)),
                max(1, round(image.height * scale)),
            )
            image = image.resize(target_size, Image.Resampling.LANCZOS)
        encoded = io.BytesIO()
        image.save(encoded, "JPEG", quality=quality, optimize=True,
                   progressive=False, subsampling=0)
        payload = encoded.getvalue()
        replacement_by_view[view_index] = payload
        image_audit.append({
            "image_index": image_index,
            "source_mime": image_ref.get("mimeType"),
            "source_dimensions": list(source_size),
            "output_dimensions": list(image.size),
            "source_bytes": len(raw),
            "output_bytes": len(payload),
            "output_mime": "image/jpeg",
            "jpeg_quality": quality,
        })

    original_ranges = [
        (view.get("byteOffset", 0), view["byteLength"])
        for view in document.get("bufferViews", [])
    ]
    rebuilt = bytearray()
    for view_index, view in enumerate(document.get("bufferViews", [])):
        while len(rebuilt) % 4:
            rebuilt.append(0)
        old_start, old_length = original_ranges[view_index]
        view["byteOffset"] = len(rebuilt)
        if view_index in replacement_by_view:
            payload = replacement_by_view[view_index]
            rebuilt.extend(payload)
            view["byteLength"] = len(payload)
        else:
            rebuilt.extend(original_bin[old_start:old_start + old_length])

    for image_index in eligible:
        image_ref = document["images"][image_index]
        if image_ref.get("bufferView") in replacement_by_view:
            image_ref["mimeType"] = "image/jpeg"

    document["buffers"][0]["byteLength"] = len(rebuilt)
    json_bytes = json.dumps(document, separators=(",", ":"),
                            ensure_ascii=False).encode("utf-8")
    while len(json_bytes) % 4:
        json_bytes += b" "
    bin_bytes = bytes(rebuilt)
    while len(bin_bytes) % 4:
        bin_bytes += b"\\0"
    total_length = 12 + 8 + len(json_bytes) + 8 + len(bin_bytes)

    with open(destination, "wb") as stream:
        stream.write(struct.pack("<4sII", b"glTF", 2, total_length))
        stream.write(struct.pack("<II", len(json_bytes), JSON_CHUNK))
        stream.write(json_bytes)
        stream.write(struct.pack("<II", len(bin_bytes), BIN_CHUNK))
        stream.write(bin_bytes)

    source_bytes, output_bytes = os.path.getsize(source), os.path.getsize(destination)
    return {
        "source_file": os.path.basename(source),
        "output_file": os.path.basename(destination),
        "source_bytes": source_bytes,
        "output_bytes": output_bytes,
        "reduction_percent": round((1 - output_bytes / source_bytes) * 100, 2),
        "source_sha256": sha256(source),
        "output_sha256": sha256(destination),
        "nodes": len(document.get("nodes", [])),
        "meshes": len(document.get("meshes", [])),
        "materials": len(document.get("materials", [])),
        "eligible_base_color_images": eligible,
        "optimized_images": image_audit,
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source_glb")
    parser.add_argument("output_glb")
    parser.add_argument("--max-dimension", type=int, default=2048)
    parser.add_argument("--jpeg-quality", type=int, default=92)
    args = parser.parse_args()
    if args.max_dimension < 1 or not 1 <= args.jpeg_quality <= 100:
        parser.error("max-dimension must be positive; jpeg-quality must be 1..100")
    print(json.dumps(
        optimize(args.source_glb, args.output_glb,
                 args.max_dimension, args.jpeg_quality),
        indent=2,
    ))


if __name__ == "__main__":
    main()
