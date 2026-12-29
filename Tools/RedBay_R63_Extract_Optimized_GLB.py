#!/usr/bin/env python3
"""Extract the lossless GLB payload embedded in RedBay_R63_Optimized_GLTF_Payload.png.

The PNG is a transport container, not a texture. No third-party packages are required.
The script validates PNG chunk CRCs, the embedded GLB SHA-256 and the GLB 2.0 header
before atomically writing the optimized .glb file.
"""
from __future__ import annotations

import argparse
import hashlib
import os
import struct
import sys
import tempfile
import zlib
from pathlib import Path

PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"
PAYLOAD_MAGIC = b"DERBGLB1"
PAYLOAD_HEADER_SIZE = 8 + 4 + 8 + 32


class PayloadError(RuntimeError):
    pass


def read_png_container(path: Path) -> tuple[int, int, bytes]:
    data = path.read_bytes()
    if not data.startswith(PNG_SIGNATURE):
        raise PayloadError("Input is not a PNG file (signature mismatch).")

    offset = len(PNG_SIGNATURE)
    width = height = bit_depth = color_type = None
    idat_parts: list[bytes] = []
    saw_iend = False

    while offset + 12 <= len(data):
        length = struct.unpack_from(">I", data, offset)[0]
        offset += 4
        chunk_type = data[offset : offset + 4]
        offset += 4
        end = offset + length
        if end + 4 > len(data):
            raise PayloadError("PNG chunk exceeds file bounds.")
        chunk_data = data[offset:end]
        stored_crc = struct.unpack_from(">I", data, end)[0]
        actual_crc = zlib.crc32(chunk_type + chunk_data) & 0xFFFFFFFF
        if stored_crc != actual_crc:
            raise PayloadError(f"PNG CRC mismatch in {chunk_type.decode('ascii', 'replace')} chunk.")
        offset = end + 4

        if chunk_type == b"IHDR":
            if length != 13:
                raise PayloadError("Invalid PNG IHDR length.")
            width, height, bit_depth, color_type, compression, filtering, interlace = struct.unpack(">IIBBBBB", chunk_data)
            if (bit_depth, color_type, compression, filtering, interlace) != (8, 6, 0, 0, 0):
                raise PayloadError("Unsupported PNG profile; expected non-interlaced RGBA8 PNG.")
            if width <= 0 or height <= 0 or width > 16384 or height > 16384:
                raise PayloadError("PNG dimensions are outside the supported bounds.")
        elif chunk_type == b"IDAT":
            idat_parts.append(chunk_data)
        elif chunk_type == b"IEND":
            saw_iend = True
            break

    if width is None or height is None or not saw_iend or not idat_parts:
        raise PayloadError("PNG is missing IHDR, IDAT or IEND data.")

    try:
        scanlines = zlib.decompress(b"".join(idat_parts))
    except zlib.error as exc:
        raise PayloadError(f"PNG zlib decompression failed: {exc}") from exc

    row_bytes = width * 4
    expected = height * (row_bytes + 1)
    if len(scanlines) != expected:
        raise PayloadError(f"PNG decompressed length mismatch: expected {expected}, got {len(scanlines)}.")

    pixel_stream = bytearray(width * height * 4)
    write_offset = 0
    read_offset = 0
    for row in range(height):
        filter_type = scanlines[read_offset]
        read_offset += 1
        if filter_type != 0:
            raise PayloadError(f"Unsupported PNG row filter {filter_type} at row {row}; expected filter 0.")
        pixel_stream[write_offset : write_offset + row_bytes] = scanlines[read_offset : read_offset + row_bytes]
        read_offset += row_bytes
        write_offset += row_bytes

    return width, height, bytes(pixel_stream)


def extract_glb(payload: bytes) -> tuple[bytes, dict[str, object]]:
    if len(payload) < PAYLOAD_HEADER_SIZE:
        raise PayloadError("Payload is shorter than its fixed header.")
    if payload[:8] != PAYLOAD_MAGIC:
        raise PayloadError("Payload magic mismatch; this is not a Red Bay R63 package.")

    version, glb_length = struct.unpack_from("<IQ", payload, 8)
    expected_sha = payload[20:52]
    if version != 1:
        raise PayloadError(f"Unsupported payload version {version}.")
    end = PAYLOAD_HEADER_SIZE + glb_length
    if glb_length <= 0 or end > len(payload):
        raise PayloadError("Embedded GLB length is invalid or truncated.")

    glb = payload[PAYLOAD_HEADER_SIZE:end]
    actual_sha = hashlib.sha256(glb).digest()
    if actual_sha != expected_sha:
        raise PayloadError("Embedded GLB SHA-256 verification failed.")

    if len(glb) < 20 or glb[:4] != b"glTF":
        raise PayloadError("Embedded file is not a GLB 2.0 binary.")
    glb_magic, glb_version, declared_length = struct.unpack_from("<4sII", glb, 0)
    if glb_magic != b"glTF" or glb_version != 2 or declared_length != len(glb):
        raise PayloadError("GLB header/version/length validation failed.")

    json_length, json_type = struct.unpack_from("<II", glb, 12)
    if json_type != 0x4E4F534A or json_length <= 0 or 20 + json_length > len(glb):
        raise PayloadError("GLB JSON chunk validation failed.")
    import json
    manifest = json.loads(glb[20 : 20 + json_length].decode("utf-8").rstrip(" \x00"))
    used = manifest.get("extensionsUsed", [])
    required = manifest.get("extensionsRequired", [])
    if "EXT_meshopt_compression" not in used or "EXT_meshopt_compression" not in required:
        raise PayloadError("GLB does not declare required EXT_meshopt_compression support.")
    if "EXT_mesh_gpu_instancing" not in used:
        raise PayloadError("GLB does not declare EXT_mesh_gpu_instancing.")

    return glb, {
        "version": version,
        "glb_bytes": len(glb),
        "sha256": actual_sha.hex(),
        "glb_version": glb_version,
        "extensions_used": used,
        "extensions_required": required,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("payload_png", type=Path, help="Downloaded RedBay_R63_Optimized_GLTF_Payload.png")
    parser.add_argument(
        "--output",
        type=Path,
        default=Path("RedBay_OpenWorld_Optimized_R63.glb"),
        help="Output GLB path (default: ./RedBay_OpenWorld_Optimized_R63.glb)",
    )
    args = parser.parse_args()

    try:
        width, height, pixel_stream = read_png_container(args.payload_png)
        glb, info = extract_glb(pixel_stream)
        args.output.parent.mkdir(parents=True, exist_ok=True)
        fd, temp_name = tempfile.mkstemp(prefix=args.output.name + ".", suffix=".tmp", dir=str(args.output.parent))
        try:
            with os.fdopen(fd, "wb") as out:
                out.write(glb)
                out.flush()
                os.fsync(out.fileno())
            os.replace(temp_name, args.output)
        except Exception:
            try:
                os.unlink(temp_name)
            except OSError:
                pass
            raise

        print(f"PNG container: {width} x {height} RGBA8")
        print(f"GLB version:   {info['glb_version']}")
        print(f"GLB size:      {info['glb_bytes']:,} bytes")
        print(f"SHA-256:       {info['sha256']}")
        print(f"Extensions:    {', '.join(info['extensions_used'])}")
        print(f"Output:        {args.output.resolve()}")
        return 0
    except (OSError, PayloadError, ValueError, struct.error) as exc:
        print(f"ERROR: {exc}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    raise SystemExit(main())
