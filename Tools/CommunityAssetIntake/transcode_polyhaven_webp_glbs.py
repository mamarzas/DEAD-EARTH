#!/usr/bin/env python3
"""Create PNG-backed GLB import-prep derivatives without modifying pinned sources."""
from __future__ import annotations

import argparse
import hashlib
import io
import json
import os
import struct
import sys
import tempfile
from pathlib import Path
from typing import Any

from PIL import Image

SOURCE_ROOT = Path("AssetStaging/Community/PolyHaven-CC0-Props")
OUTPUT_ROOT = SOURCE_ROOT / "ImporterPrep"
EXPECTED_ASSETS = 18


class TranscodeError(RuntimeError):
    pass


def sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def align4(value: int) -> int:
    return (value + 3) & ~3


def parse_glb(raw: bytes, label: str):
    if len(raw) < 20 or raw[:4] != b"glTF":
        raise TranscodeError(f"{label}: invalid GLB header")
    version, total = struct.unpack_from("<II", raw, 4)
    if version != 2 or total != len(raw):
        raise TranscodeError(f"{label}: invalid GLB v2 or declared length")
    offset, document, binary, extras = 12, None, None, []
    while offset < len(raw):
        if offset + 8 > len(raw):
            raise TranscodeError(f"{label}: truncated chunk header")
        size, kind = struct.unpack_from("<II", raw, offset)
        offset += 8
        end = offset + size
        if end > len(raw):
            raise TranscodeError(f"{label}: chunk exceeds file bounds")
        chunk = raw[offset:end]
        if kind == 0x4E4F534A:
            if document is not None:
                raise TranscodeError(f"{label}: duplicate JSON chunk")
            document = json.loads(chunk.decode("utf-8").rstrip(" \t\r\n\x00"))
        elif kind == 0x004E4942:
            if binary is not None:
                raise TranscodeError(f"{label}: multiple BIN chunks are unsupported")
            binary = chunk
        else:
            extras.append((kind, chunk))
        offset = end
    if not isinstance(document, dict) or binary is None:
        raise TranscodeError(f"{label}: one JSON and one BIN chunk are required")
    buffers = document.get("buffers", [])
    if len(buffers) != 1 or "uri" in buffers[0]:
        raise TranscodeError(f"{label}: only a single embedded GLB buffer is supported")
    declared = int(buffers[0].get("byteLength", -1))
    if declared < 0 or declared > len(binary):
        raise TranscodeError(f"{label}: invalid embedded buffer length")
    return document, binary, extras


def webp_to_png(payload: bytes, label: str):
    try:
        with Image.open(io.BytesIO(payload)) as source:
            source.load()
            info = dict(source.info)
            alpha = "A" in source.getbands() or "transparency" in info
            decoded = source.convert("RGBA" if alpha else "RGB")
            output = io.BytesIO()
            args = {"format": "PNG", "optimize": False, "compress_level": 6}
            if info.get("icc_profile"):
                args["icc_profile"] = info["icc_profile"]
            if info.get("dpi"):
                args["dpi"] = info["dpi"]
            decoded.save(output, **args)
            return output.getvalue(), {
                "width": source.width,
                "height": source.height,
                "sourceFormat": source.format,
                "targetFormat": "PNG",
                "sourceBytes": len(payload),
            }
    except Exception as exc:
        raise TranscodeError(f"{label}: cannot decode embedded image: {exc}") from exc


def transcode_glb(raw: bytes, label: str):
    document, binary, extra_chunks = parse_glb(raw, label)
    declared = int(document["buffers"][0]["byteLength"])
    bin_data = bytearray(binary[:declared])
    views = document.setdefault("bufferViews", [])
    images = document.get("images", [])
    image_reports = []

    for image_index, image in enumerate(images):
        if not isinstance(image, dict):
            raise TranscodeError(f"{label}: image {image_index} is malformed")
        view_index = image.get("bufferView")
        if not isinstance(view_index, int) or not (0 <= view_index < len(views)):
            raise TranscodeError(f"{label}: image {image_index} must use an embedded bufferView")
        view = views[view_index]
        if int(view.get("buffer", 0)) != 0:
            raise TranscodeError(f"{label}: image {image_index} references an unexpected buffer")
        start, size = int(view.get("byteOffset", 0)), int(view.get("byteLength", 0))
        if size <= 0 or start < 0 or start + size > declared:
            raise TranscodeError(f"{label}: image {image_index} bufferView is out of bounds")
        mime = image.get("mimeType", "")
        if mime not in ("image/webp", "image/png", "image/jpeg"):
            raise TranscodeError(f"{label}: unsupported image MIME {mime!r}")

        if mime == "image/webp":
            png, detail = webp_to_png(binary[start:start + size], f"{label} image {image_index}")
            new_offset = align4(len(bin_data))
            bin_data.extend(b"\x00" * (new_offset - len(bin_data)))
            new_view_index = len(views)
            views.append({"buffer": 0, "byteOffset": new_offset, "byteLength": len(png)})
            bin_data.extend(png)
            image["bufferView"] = new_view_index
            image["mimeType"] = "image/png"
            image.pop("uri", None)
            detail.update({
                "imageIndex": image_index,
                "oldBufferView": view_index,
                "newBufferView": new_view_index,
                "targetBytes": len(png),
            })
            image_reports.append(detail)
        else:
            image_reports.append({
                "imageIndex": image_index,
                "sourceFormat": mime,
                "targetFormat": mime.split("/", 1)[-1].upper(),
                "sourceBytes": size,
                "targetBytes": size,
            })

    # The source texture uses EXT_texture_webp.source as its effective image.
    # Promote that exact image index to the core glTF texture.source field.
    for texture_index, texture in enumerate(document.get("textures", [])):
        extensions = texture.get("extensions", {})
        webp_extension = extensions.pop("EXT_texture_webp", None)
        if webp_extension is not None:
            image_source = webp_extension.get("source")
            if not isinstance(image_source, int) or not (0 <= image_source < len(images)):
                raise TranscodeError(f"{label}: texture {texture_index} has invalid WebP source")
            texture["source"] = image_source
        if not extensions:
            texture.pop("extensions", None)

    for key in ("extensionsUsed", "extensionsRequired"):
        if key in document:
            remaining = [name for name in document[key] if name != "EXT_texture_webp"]
            if remaining:
                document[key] = remaining
            else:
                document.pop(key, None)

    # Preserve all non-WebP material extensions; their visual semantics are not
    # approximated here. Report them for a deliberate Unity/importer decision.
    remaining_material_extensions = sorted({
        name
        for material in document.get("materials", [])
        for name in material.get("extensions", {})
    })

    document["buffers"][0]["byteLength"] = len(bin_data)
    json_bytes = json.dumps(document, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
    json_bytes += b" " * (align4(len(json_bytes)) - len(json_bytes))
    padded_bin = bytes(bin_data) + b"\x00" * (align4(len(bin_data)) - len(bin_data))
    chunks = [
        struct.pack("<II", len(json_bytes), 0x4E4F534A) + json_bytes,
        struct.pack("<II", len(padded_bin), 0x004E4942) + padded_bin,
    ]
    for kind, data in extra_chunks:
        padded = data + b"\x00" * (align4(len(data)) - len(data))
        chunks.append(struct.pack("<II", len(padded), kind) + padded)
    body = b"".join(chunks)
    converted = b"glTF" + struct.pack("<II", 2, 12 + len(body)) + body

    final_document, _, _ = parse_glb(converted, label + " prepared")
    if "EXT_texture_webp" in final_document.get("extensionsUsed", []):
        raise TranscodeError(f"{label}: EXT_texture_webp remains in extensionsUsed")
    if "EXT_texture_webp" in final_document.get("extensionsRequired", []):
        raise TranscodeError(f"{label}: EXT_texture_webp remains in extensionsRequired")
    if any(image.get("mimeType") == "image/webp" for image in final_document.get("images", [])):
        raise TranscodeError(f"{label}: a WebP image remains")
    for index, texture in enumerate(final_document.get("textures", [])):
        if "EXT_texture_webp" in texture.get("extensions", {}):
            raise TranscodeError(f"{label}: texture {index} still uses EXT_texture_webp")
        if not isinstance(texture.get("source"), int):
            raise TranscodeError(f"{label}: texture {index} has no core source index")

    return (
        converted,
        image_reports,
        sorted(final_document.get("extensionsUsed", [])),
        remaining_material_extensions,
    )


def transcode_all(source_root: Path, output_root: Path):
    source_root = source_root.resolve()
    output_root = output_root.resolve()
    if output_root != (source_root / "ImporterPrep").resolve():
        raise TranscodeError("Output path is locked to the ImporterPrep staging folder")
    models = sorted(source_root.glob("*/model.glb"))
    if len(models) != EXPECTED_ASSETS:
        raise TranscodeError(f"Expected {EXPECTED_ASSETS} source GLBs, found {len(models)}")

    output_root.mkdir(parents=True, exist_ok=True)
    assets = []
    for source in models:
        asset_id = source.parent.name
        original = source.read_bytes()
        converted, images, extensions, material_extensions = transcode_glb(original, asset_id)
        destination = output_root / asset_id / "model.glb"
        destination.parent.mkdir(parents=True, exist_ok=True)
        fd, temporary = tempfile.mkstemp(prefix=f".{asset_id}-", suffix=".glb.tmp", dir=destination.parent)
        try:
            with os.fdopen(fd, "wb") as stream:
                stream.write(converted)
                stream.flush()
                os.fsync(stream.fileno())
            os.replace(temporary, destination)
        except Exception:
            try:
                os.unlink(temporary)
            except FileNotFoundError:
                pass
            raise
        assets.append({
            "id": asset_id,
            "source": source.relative_to(source_root).as_posix(),
            "sourceBytes": len(original),
            "sourceSha256": sha256(original),
            "importPrepDerivative": destination.relative_to(source_root).as_posix(),
            "derivativeBytes": len(converted),
            "derivativeSha256": sha256(converted),
            "images": images,
            "extensionsUsedAfterTranscode": extensions,
            "materialExtensionsRetainedForReview": material_extensions,
            "status": "source_derived_import_prep_not_unity_imported",
            "runtimeApproved": False,
        })

    report = {
        "schemaVersion": 1,
        "project": "DEAD-EARTH",
        "sourceRoot": source_root.name,
        "outputRoot": output_root.relative_to(source_root).as_posix(),
        "assetCount": len(assets),
        "convertedWebpImageCount": sum(
            1 for asset in assets for image in asset["images"]
            if image.get("sourceFormat") == "WEBP"
        ),
        "webpExtensionRemaining": False,
        "remainingExtensions": sorted({
            extension for asset in assets for extension in asset["extensionsUsedAfterTranscode"]
        }),
        "materialExtensionsRetainedForReview": sorted({
            extension for asset in assets for extension in asset["materialExtensionsRetainedForReview"]
        }),
        "unityImported": 0,
        "runtimeApproved": 0,
        "assets": assets,
        "warnings": [
            "Original pinned CC0 source GLBs remain untouched beside these derivatives.",
            "PNG conversion preserves decoded pixel samples but can increase package size; it does not reduce GPU texture memory by itself.",
            "Non-WebP material extensions are preserved without approximation and must be reviewed before Unity import.",
            "Unity import, material response, color-space, normal-map handling, scale, pivots, LODs, colliders and Android profiling remain unverified.",
        ],
    }
    manifest = output_root / "IMPORT-PREP-MANIFEST.v1.json"
    manifest.write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, default=SOURCE_ROOT)
    parser.add_argument("--output", type=Path, default=OUTPUT_ROOT)
    args = parser.parse_args()
    try:
        if args.source.as_posix() != SOURCE_ROOT.as_posix() or args.output.as_posix() != OUTPUT_ROOT.as_posix():
            raise TranscodeError("Source/output paths are locked to the source-only staging structure")
        report = transcode_all(args.source, args.output)
        print(json.dumps({
            "assetCount": report["assetCount"],
            "convertedWebpImageCount": report["convertedWebpImageCount"],
            "webpExtensionRemaining": report["webpExtensionRemaining"],
            "remainingExtensions": report["remainingExtensions"],
            "materialExtensionsRetainedForReview": report["materialExtensionsRetainedForReview"],
            "unityImported": report["unityImported"],
            "runtimeApproved": report["runtimeApproved"],
        }, indent=2))
    except (OSError, ValueError, TranscodeError, json.JSONDecodeError) as exc:
        print(f"POLYHAVEN IMPORT PREP FAILED: {exc}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
