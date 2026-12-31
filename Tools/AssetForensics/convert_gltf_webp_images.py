#!/usr/bin/env python3
"""Build a non-destructive GLB derivative that replaces embedded EXT_texture_webp images with PNG.

The source is never modified. Meshopt payload bytes, accessors, meshes, materials, nodes,
and node transforms are preserved; image bufferViews and texture source declarations change.
"""
from __future__ import annotations

import argparse
import hashlib
import io
import json
import os
import struct
import tempfile
from pathlib import Path
from typing import Any

try:
    from PIL import Image
except Exception:
    Image = None

MAGIC = b"glTF"
JSON_CHUNK = b"JSON"
BIN_CHUNK = b"BIN\0"
WEBP_EXTENSION = "EXT_texture_webp"


def _sha(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def _align4(value: int) -> int:
    return (value + 3) & ~3


def _read_glb(path: Path) -> tuple[dict[str, Any], bytes]:
    raw = path.read_bytes()
    if len(raw) < 20:
        raise ValueError("GLB is shorter than the minimum v2 container")
    magic, version, declared = struct.unpack_from("<4sII", raw, 0)
    if magic != MAGIC or version != 2 or declared != len(raw) or declared % 4:
        raise ValueError("invalid GLB v2 header or declared file length")
    offset = 12
    document = None
    binary = None
    chunk_index = 0
    while offset < declared:
        if offset + 8 > declared:
            raise ValueError("truncated GLB chunk header")
        size, kind = struct.unpack_from("<I4s", raw, offset)
        offset += 8
        end = offset + size
        if size % 4 or end > declared:
            raise ValueError("invalid GLB chunk alignment or boundary")
        payload = raw[offset:end]
        offset = end
        if chunk_index == 0 and kind != JSON_CHUNK:
            raise ValueError("GLB JSON must be the first chunk")
        if kind == JSON_CHUNK:
            if document is not None:
                raise ValueError("duplicate GLB JSON chunk")
            document = json.loads(payload.decode("utf-8").rstrip(" \t\r\n\0"))
            if not isinstance(document, dict):
                raise ValueError("GLB JSON root must be an object")
        elif kind == BIN_CHUNK:
            if binary is not None:
                raise ValueError("duplicate GLB BIN chunk")
            binary = payload
        chunk_index += 1
    if document is None or binary is None:
        raise ValueError("GLB requires one JSON and one BIN chunk")
    buffers = document.get("buffers", [])
    if not buffers:
        raise ValueError("GLB has no buffer[0]")
    declared_buffer_length = int(buffers[0].get("byteLength", -1))
    # GLB BIN chunks may include up to three padding bytes beyond buffers[0].byteLength.
    if declared_buffer_length < 0 or len(binary) - declared_buffer_length not in (0, 1, 2, 3):
        raise ValueError("buffer[0].byteLength does not match BIN payload (allowing only GLB padding)")
    if any(binary[declared_buffer_length:]):
        raise ValueError("non-zero bytes found in GLB BIN padding")
    return document, binary[:declared_buffer_length]


def _view_bytes(document: dict[str, Any], binary: bytes, image: dict[str, Any], index: int) -> bytes:
    view_index = image.get("bufferView")
    if not isinstance(view_index, int) or view_index < 0 or view_index >= len(document.get("bufferViews", [])):
        raise ValueError(f"image[{index}] has no valid bufferView")
    view = document["bufferViews"][view_index]
    if int(view.get("buffer", 0)) != 0:
        raise ValueError(f"image[{index}] is not embedded in buffer[0]")
    start = int(view.get("byteOffset", 0))
    length = int(view.get("byteLength", 0))
    if start < 0 or length <= 0 or start + length > len(binary):
        raise ValueError(f"image[{index}] bufferView exceeds the GLB BIN payload")
    return binary[start:start + length]


def convert_webp_to_png(source: Path, output: Path) -> dict[str, Any]:
    source, output = source.resolve(), output.resolve()
    if source == output:
        raise ValueError("source and output must differ; source immutability is mandatory")
    if Image is None:
        raise RuntimeError("Pillow is required to convert WebP textures")
    document, source_bin = _read_glb(source)
    source_bytes = source.read_bytes()
    source_sha = _sha(source_bytes)
    images = document.get("images", [])
    textures = document.get("textures", [])
    sources: dict[int, list[int]] = {}
    for texture_index, texture in enumerate(textures):
        extension = (texture.get("extensions") or {}).get(WEBP_EXTENSION)
        if extension is None:
            continue
        if "source" in texture:
            raise ValueError(f"texture[{texture_index}] has ambiguous standard and WebP sources")
        image_index = extension.get("source")
        if not isinstance(image_index, int) or image_index < 0 or image_index >= len(images):
            raise ValueError(f"texture[{texture_index}] has an invalid WebP source")
        sources.setdefault(image_index, []).append(texture_index)
    if not sources:
        raise ValueError("GLB has no EXT_texture_webp texture sources")
    if int(document["buffers"][0]["byteLength"]) != len(source_bin):
        raise ValueError("buffer[0] length mismatch")

    binary = bytearray(source_bin)
    converted = []
    for image_index, texture_indices in sorted(sources.items()):
        image = images[image_index]
        if image.get("mimeType") != "image/webp" or "uri" in image:
            raise ValueError(f"image[{image_index}] is not an embedded image/webp image")
        payload = _view_bytes(document, source_bin, image, image_index)
        with Image.open(io.BytesIO(payload)) as original:
            if original.format != "WEBP":
                raise ValueError(f"image[{image_index}] MIME says WebP but decoder found {original.format}")
            alpha = "A" in original.getbands() or "transparency" in original.info
            pixels = original.convert("RGBA" if alpha else "RGB")
            stream = io.BytesIO()
            pixels.save(stream, format="PNG", optimize=False, compress_level=6)
            png = stream.getvalue()
            details = {
                "imageIndex": image_index,
                "width": original.width,
                "height": original.height,
                "mode": pixels.mode,
                "alpha": alpha,
                "sourceBytes": len(payload),
                "pngBytes": len(png),
                "sourceImageSha256": _sha(payload),
                "pngImageSha256": _sha(png),
            }
        new_offset = _align4(len(binary))
        binary.extend(b"\0" * (new_offset - len(binary)))
        view_index = len(document.setdefault("bufferViews", []))
        document["bufferViews"].append({
            "buffer": 0,
            "byteOffset": new_offset,
            "byteLength": len(png),
        })
        binary.extend(png)
        image["bufferView"] = view_index
        image["mimeType"] = "image/png"
        for texture_index in texture_indices:
            texture = textures[texture_index]
            extensions = texture.get("extensions", {})
            extensions.pop(WEBP_EXTENSION, None)
            if extensions:
                texture["extensions"] = extensions
            else:
                texture.pop("extensions", None)
            texture["source"] = image_index
        details["newBufferView"] = view_index
        converted.append(details)

    if any(x.get("mimeType") == "image/webp" for x in images):
        raise ValueError("unconverted image/webp remains")
    for texture in textures:
        if WEBP_EXTENSION in (texture.get("extensions") or {}):
            raise ValueError("unconverted EXT_texture_webp reference remains")
    for key in ("extensionsUsed", "extensionsRequired"):
        if key in document:
            document[key] = [x for x in document[key] if x != WEBP_EXTENSION]
            if not document[key]:
                document.pop(key, None)

    final_bin = bytes(binary)
    document["buffers"][0]["byteLength"] = len(final_bin)
    extras = document.setdefault("asset", {}).setdefault("extras", {})
    extras["deadEarthWebPCompatibilityDerivative"] = {
        "sourceSha256": source_sha,
        "operation": "Embedded WebP images decoded and re-encoded losslessly as PNG; mesh/accessor/node data preserved.",
        "convertedImages": converted,
    }
    json_bytes = json.dumps(document, ensure_ascii=False, separators=(",", ":"), allow_nan=False).encode("utf-8")
    json_bytes += b" " * ((-len(json_bytes)) % 4)
    bin_chunk = final_bin + b"\0" * ((-len(final_bin)) % 4)
    total = 12 + 8 + len(json_bytes) + 8 + len(bin_chunk)
    glb = struct.pack("<4sII", MAGIC, 2, total)
    glb += struct.pack("<I4s", len(json_bytes), JSON_CHUNK) + json_bytes
    glb += struct.pack("<I4s", len(bin_chunk), BIN_CHUNK) + bin_chunk

    output.parent.mkdir(parents=True, exist_ok=True)
    fd, temporary = tempfile.mkstemp(prefix=output.name + ".", suffix=".tmp", dir=output.parent)
    try:
        with os.fdopen(fd, "wb") as stream:
            stream.write(glb)
            stream.flush()
            os.fsync(stream.fileno())
        os.replace(temporary, output)
    except Exception:
        try:
            os.unlink(temporary)
        except OSError:
            pass
        raise

    # Re-open and validate bounds, image decode, extension removal and unchanged geometry/node data.
    result_doc, result_bin = _read_glb(output)
    if result_doc.get("meshes") != document.get("meshes"):
        raise ValueError("mesh data changed during image conversion")
    if result_doc.get("nodes") != document.get("nodes"):
        raise ValueError("node transforms changed during image conversion")
    if result_bin[:len(source_bin)] != source_bin:
        raise ValueError("original BIN prefix (including meshopt payloads) was altered")
    for view in result_doc.get("bufferViews", []):
        if int(view.get("buffer", 0)) == 0:
            start, length = int(view.get("byteOffset", 0)), int(view.get("byteLength", 0))
            if start < 0 or length < 0 or start + length > len(result_bin):
                raise ValueError("output bufferView exceeds buffer[0]")
        meshopt = (view.get("extensions") or {}).get("EXT_meshopt_compression")
        if meshopt:
            start, length = int(meshopt.get("byteOffset", 0)), int(meshopt.get("byteLength", 0))
            if start < 0 or length <= 0 or start + length > len(result_bin):
                raise ValueError("meshopt compressed byte range exceeds buffer[0]")
    for index, image in enumerate(result_doc.get("images", [])):
        if image.get("mimeType") == "image/png":
            with Image.open(io.BytesIO(_view_bytes(result_doc, result_bin, image, index))) as decoded:
                decoded.verify()
    if WEBP_EXTENSION in result_doc.get("extensionsUsed", []) or WEBP_EXTENSION in result_doc.get("extensionsRequired", []):
        raise ValueError("EXT_texture_webp remains declared")
    if result_bin[:len(source_bin)] != source_bin:
        raise ValueError("source binary prefix no longer matches derivative")

    return {
        "sourceSha256": source_sha,
        "outputSha256": _sha(output.read_bytes()),
        "sourceBytes": len(source_bytes),
        "outputBytes": output.stat().st_size,
        "convertedImages": converted,
        "extensionsUsed": result_doc.get("extensionsUsed", []),
        "extensionsRequired": result_doc.get("extensionsRequired", []),
        "meshoptPayloadPrefixPreserved": True,
        "meshesAndNodesPreserved": True,
        "sourceModified": _sha(source.read_bytes()) != source_sha,
        "skinCount": len(result_doc.get("skins", [])),
        "animationCount": len(result_doc.get("animations", [])),
        "runtimeApproved": False,
        "validation": "GLB container, bufferViews, PNG decode, meshopt ranges, source immutability, mesh and node preservation passed; Unity/DCC import not performed.",
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--report", type=Path)
    args = parser.parse_args()
    report = convert_webp_to_png(args.source, args.output)
    rendered = json.dumps(report, indent=2, ensure_ascii=False) + "\n"
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(rendered, encoding="utf-8")
    print(rendered, end="")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
