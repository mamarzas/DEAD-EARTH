#!/usr/bin/env python3
"""Evaluate a Unity Editor static mobile-content audit without inventing device timings."""
from __future__ import annotations

import argparse
import json
import math
import re
import sys
from pathlib import Path
from typing import Any


DEFAULT_REPORT = Path("Library/DEAD-EARTH/Reports/QuarantineDocksMobileAudit.json")
ASTC_PATTERN = re.compile(r"ASTC_(\d+)x(\d+)", re.IGNORECASE)


def mip_chain_rgba32_bytes(width: int, height: int, mipmaps: bool = True) -> int:
    """Exact RGBA32 byte count, optionally including every mip level down to 1x1."""
    if int(width) <= 0 or int(height) <= 0:
        raise ValueError("Texture dimensions must be positive.")
    w, h = int(width), int(height)
    total = w * h * 4
    while mipmaps and (w > 1 or h > 1):
        w, h = max(1, w // 2), max(1, h // 2)
        total += w * h * 4
    return total


def mip_chain_astc_bytes(width: int, height: int, block_width: int, block_height: int, mipmaps: bool = True) -> int:
    """Exact ASTC storage, counting 16-byte edge blocks and optional full mip chain."""
    if int(width) <= 0 or int(height) <= 0:
        raise ValueError("Texture dimensions must be positive.")
    if block_width <= 0 or block_height <= 0:
        raise ValueError("ASTC block dimensions must be positive.")
    w, h = int(width), int(height)
    total = math.ceil(w / block_width) * math.ceil(h / block_height) * 16
    while mipmaps and (w > 1 or h > 1):
        w, h = max(1, w // 2), max(1, h // 2)
        total += math.ceil(w / block_width) * math.ceil(h / block_height) * 16
    return total


def analyze_report(report: dict[str, Any]) -> dict[str, Any]:
    textures = report.get("textures", [])
    if not isinstance(textures, list):
        raise ValueError("Report field 'textures' must be a list.")

    rgba32_bytes = 0
    astc_bytes = 0
    astc_count = 0
    rgba_count = 0
    unknown = []

    texture_details = []
    non_mipmapped_count = 0
    for index, texture in enumerate(textures):
        if not isinstance(texture, dict):
            raise ValueError(f"Texture sample {index} must be an object.")

        source_width = int(texture.get("width", 0))
        source_height = int(texture.get("height", 0))
        width = int(texture.get("androidEffectiveWidth", 0))
        height = int(texture.get("androidEffectiveHeight", 0))
        if width <= 0 or height <= 0:
            width, height = source_width, source_height
        if width <= 0 or height <= 0:
            unknown.append(texture.get("name", f"texture[{index}]") + ": invalid or unavailable Android dimensions")
            continue

        fmt = str(texture.get("androidFormat", "UNKNOWN"))
        overridden = bool(texture.get("androidOverride", False))
        mipmaps = bool(texture.get("mipmapEnabled", False))
        if not overridden:
            unknown.append(texture.get("name", f"texture[{index}]") + ": Android format not explicitly overridden")
            continue

        estimated_bytes = 0
        match = ASTC_PATTERN.search(fmt)
        if match:
            estimated_bytes = mip_chain_astc_bytes(
                width, height, int(match.group(1)), int(match.group(2)), mipmaps)
            astc_bytes += estimated_bytes
            astc_count += 1
        elif fmt.upper() in {"RGBA32", "ARGB32"}:
            estimated_bytes = mip_chain_rgba32_bytes(width, height, mipmaps)
            rgba32_bytes += estimated_bytes
            rgba_count += 1
        else:
            unknown.append(texture.get("name", f"texture[{index}]") + f": unsupported/automatic format {fmt}")

        if not mipmaps:
            non_mipmapped_count += 1
        texture_details.append({
            "name": str(texture.get("name", f"texture[{index}]")),
            "sourceWidth": source_width,
            "sourceHeight": source_height,
            "androidEffectiveWidth": width,
            "androidEffectiveHeight": height,
            "androidMaxTextureSize": int(texture.get("androidMaxTextureSize", 0)),
            "format": fmt,
            "mipmaps": mipmaps,
            "estimatedBytes": estimated_bytes,
        })

    target_fps = max(1, int(report.get("targetFramesPerSecond", 30)))
    return {
        "sceneName": str(report.get("sceneName", "UNKNOWN")),
        "targetFramesPerSecond": target_fps,
        "targetFrameBudgetMilliseconds": 1000.0 / target_fps,
        "rendererCount": int(report.get("rendererCount", 0)),
        "triangleCount": int(report.get("triangleCount", 0)),
        "materialSlotCount": int(report.get("materialSlotCount", 0)),
        "maximumMaterialSlotsPerCharacter": int(report.get("maximumMaterialSlotsPerCharacter", 0)),
        "maximumSkinnedRenderersPerCharacter": int(report.get("maximumSkinnedRenderersPerCharacter", 0)),
        "uniqueTextureCount": len(textures),
        "nonMipmappedTextureCount": non_mipmapped_count,
        "androidTextureDetails": texture_details,
        "explicitAstcTextureCount": astc_count,
        "explicitRgba32TextureCount": rgba_count,
        "estimatedAstcMipBytes": astc_bytes,
        "estimatedRgba32MipBytes": rgba32_bytes,
        "unknownTextureFormats": unknown,
        "deviceProfilerCaptured": bool(report.get("deviceProfilerCaptured", False)),
        "deviceModel": str(report.get("deviceModel", "NOT_CAPTURED")),
        "status": "DEVICE_PROFILE_REQUIRED" if not report.get("deviceProfilerCaptured", False) else "DEVICE_PROFILE_ATTACHED",
        "limitations": str(report.get("limitations", "")),
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("report", nargs="?", type=Path, default=DEFAULT_REPORT)
    parser.add_argument("--require-device-profile", action="store_true")
    args = parser.parse_args()

    if not args.report.is_file():
        print(f"ERROR: mobile audit report not found: {args.report}", file=sys.stderr)
        print("Open the intended Unity scene and run: DEAD-EARTH/Production/Audit Current Scene - Mobile Content Budget",
              file=sys.stderr)
        return 2

    try:
        report = json.loads(args.report.read_text(encoding="utf-8"))
        result = analyze_report(report)
    except (OSError, json.JSONDecodeError, TypeError, ValueError) as exc:
        print(f"ERROR: invalid mobile audit report: {exc}", file=sys.stderr)
        return 2

    print(json.dumps(result, indent=2, ensure_ascii=False))
    if args.require_device_profile and not result["deviceProfilerCaptured"]:
        return 3
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
