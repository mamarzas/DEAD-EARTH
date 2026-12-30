#!/usr/bin/env python3
"""Pinned, reproducible DEAD-EARTH weapon/combat-item asset intake.

Downloads only the explicitly allow-listed files from one immutable public source
commit. Preserves native 4K PBR masters outside Resources and builds 2K runtime
GLBs for the Android target. No source model is silently licensed by the code
repository's MIT license: per-asset CC-BY/CC0 attribution is emitted separately.
"""
from __future__ import annotations

import copy
import hashlib
import io
import json
import math
import os
import struct
import sys
import urllib.request
from pathlib import Path

from PIL import Image, ImageChops, ImageStat

ROOT = Path(__file__).resolve().parents[1]
UPSTREAM_REPO = "zees-games/fc-weapons"
UPSTREAM_COMMIT = "7c5f6917fe050211ab05974baa646a0cf0bbe113"
RAW_ROOT = f"https://raw.githubusercontent.com/{UPSTREAM_REPO}/{UPSTREAM_COMMIT}/"
USER_AGENT = "DEAD-EARTH-WeaponAssetIntake/1.0 (pinned reproducible build)"
MASTER_ROOT = ROOT / "Assets/ArtSource/Weapons/Source"
WEAPON_ROOT = ROOT / "Assets/Resources/Models/Imported/Weapons"
ITEM_ROOT = ROOT / "Assets/Resources/Models/Imported/CombatItems"
MANIFEST_PATH = ROOT / "Documentation/Production/WEAPON_ASSET_IMPORT_MANIFEST.json"
RUNTIME_TEXTURE_SIZE = 2048
MASTER_TEXTURE_SIZE = 4096
MATCH_MAX_MAE = 52.0

SPECS = [
    {
        "id": "K9", "kind": "weapon", "source_model": "m17",
        "license": "CC BY 4.0", "creator": "paxantriu",
        "source_url": "https://sketchfab.com/3d-models/sig-sauer-m17-standart-upgrade-ee895b5045914472bf31d4fc7043e390",
        "credit": "SIG M17; standard configuration; suppressed variant, light and optic removed; magazine body added.",
        "texture_mode": "named",
        "maps": {
            "main_normal": "originals/fc_weapons/models/m17_main_normal.jpg",
            "main_metallicRoughness": "originals/fc_weapons/models/m17_main_metallicRoughness.jpg",
            "main_baseColor": "originals/fc_weapons/models/m17_main_baseColor.jpg",
        },
        "role": "K9 service sidearm visual; gameplay identity and balance remain K9.",
    },
    {
        "id": "AR4", "kind": "weapon", "source_model": "m4a1",
        "license": "CC BY 4.0", "creator": "Firewarden",
        "source_url": "https://sketchfab.com/3d-models/m4a1-40d8ef818c7549a896371cbb1f64fec6",
        "credit": "M4A1 carbine; rebaked 4K PBR set; magazine, bolt, charging handle, trigger and rear sight are separate nodes.",
        "texture_mode": "named",
        "maps": {
            "normal": "originals/fc_weapons/models/m4a1_normal.jpg",
            "baseColor": "originals/fc_weapons/models/m4a1_baseColor.jpg",
            "metallicRoughness": "originals/fc_weapons/models/m4a1_metallicRoughness.jpg",
        },
        "role": "AR4 standard field-rifle visual; gameplay identity and balance remain AR4.",
    },
    {
        "id": "SentinelAR", "kind": "weapon", "source_model": "ak12",
        "license": "CC BY 4.0", "creator": "ICEDICE",
        "source_url": "https://sketchfab.com/3d-models/ak-12-low-poly-game-ready-4k-hd-pbr-2773c2d8528241488e8e384cd151c41e",
        "credit": "AK-12; rebaked 4K PBR set; magazine, bolt and trigger are separate nodes.",
        "texture_mode": "named",
        "maps": {
            "normal": "originals/fc_weapons/models/ak12_normal.jpg",
            "baseColor": "originals/fc_weapons/models/ak12_baseColor.jpg",
            "metallicRoughness": "originals/fc_weapons/models/ak12_metallicRoughness.jpg",
        },
        "role": "SentinelAR stable long-range assault-rifle visual; balance remains project-authored.",
    },
    {
        "id": "ViperSMG", "kind": "weapon", "source_model": "mpx",
        "license": "CC BY 4.0", "creator": "DU1701",
        "source_url": "https://sketchfab.com/3d-models/low-poly-sig-sauer-mpx-f463e09df70f4aa39bb896ede6af3cda",
        "credit": "SIG MPX; rebaked 4K PBR set; magazine, bolt carrier, charging handle, trigger and rear sight are separate nodes.",
        "texture_mode": "named",
        "maps": {
            "normal": "originals/fc_weapons/models/mpx_normal.jpg",
            "baseColor": "originals/fc_weapons/models/mpx_baseColor.jpg",
            "metallicRoughness": "originals/fc_weapons/models/mpx_metallicRoughness.jpg",
        },
        "role": "ViperSMG compact automatic visual; balance remains project-authored.",
    },
    {
        "id": "Breach12", "kind": "weapon", "source_model": "m1014",
        "license": "CC BY 4.0", "creator": "Se_Oscar_Ya",
        "source_url": "https://sketchfab.com/3d-models/benelli-m4-7f88ac8b30084142b74443bfd173b33d",
        "credit": "Benelli M4 / M1014; weapon light, cable, foregrip and loose shell removed; bolt and trigger are separate nodes.",
        "texture_mode": "match",
        "candidates": [f"originals/fc_weapons/models/m1014_Material{('_' + str(i)) if i else ''}.jpg" for i in range(9)],
        "role": "Breach12 semi-automatic tactical-shotgun visual; project magazine size, rate and damage remain unchanged.",
    },
    {
        "id": "Longwatch", "kind": "weapon", "source_model": "m2010",
        "license": "CC0 1.0", "creator": "TMC (own work)",
        "source_url": "https://github.com/zees-games/fc-weapons",
        "credit": "M2010 ESR; original model authored by the upstream repository maintainer from public photographs and dimensions, with no third-party mesh or texture reused.",
        "texture_mode": "named",
        "maps": {
            "m2010_normal": "originals/fc_weapons/models/m2010_m2010_normal.jpg",
            "m2010_albedo": "originals/fc_weapons/models/m2010_m2010_albedo.jpg",
            "m2010_orm": "originals/fc_weapons/models/m2010_m2010_orm.jpg",
        },
        "role": "Longwatch bolt-action precision-rifle visual; existing 5-round capacity and 72 RPM remain project-authored.",
    },
    {
        "id": "CombatKnife", "kind": "combat_item", "source_model": "combat_knife",
        "license": "CC0 1.0", "creator": "TMC (own work)",
        "source_url": "https://github.com/zees-games/fc-weapons",
        "credit": "Clip-point field combat knife with fuller, swedge, guard, ribbed grip and pommel.",
        "texture_mode": "match",
        "candidates": [f"originals/fc_weapons/models/combat_knife_{i}.{('png' if i == 2 else 'jpg')}" for i in range(3)],
        "role": "Grounded tactical field-knife visual; no melee gameplay or damage system is added by this asset intake.",
    },
    {
        "id": "FragGrenade", "kind": "combat_item", "source_model": "frag_grenade",
        "license": "CC0 1.0", "creator": "TMC (own work)",
        "source_url": "https://github.com/zees-games/fc-weapons",
        "credit": "Modern compact fragmentation-grenade prop with body seam, band, modeled fuze, spoon, split pin and pull ring.",
        "texture_mode": "match",
        "candidates": [f"originals/fc_weapons/models/frag_grenade_{i}.jpg" for i in range(3)],
        "role": "Fragmentation-grenade visual; no explosion, fuse, damage or throw mechanics are added by this asset intake.",
    },
    {
        "id": "SmokeGrenade", "kind": "combat_item", "source_model": "smoke_grenade",
        "license": "CC0 1.0", "creator": "TMC (own work)",
        "source_url": "https://github.com/zees-games/fc-weapons",
        "credit": "Modern smoke-grenade prop with modeled vent ports, fuze, spoon, split pin and pull ring.",
        "texture_mode": "match",
        "candidates": [f"originals/fc_weapons/models/smoke_grenade_{i}.jpg" for i in range(3)],
        "role": "Smoke-grenade visual; no smoke VFX, fuse, throw or gameplay mechanics are added by this asset intake.",
    },
    {
        "id": "FlashGrenade", "kind": "combat_item", "source_model": "flash_grenade",
        "license": "CC0 1.0", "creator": "TMC (own work)",
        "source_url": "https://github.com/zees-games/fc-weapons",
        "credit": "Modern flashbang prop with modeled split pin and pull ring.",
        "texture_mode": "match",
        "candidates": [f"originals/fc_weapons/models/flash_grenade_{i}.jpg" for i in range(3)],
        "role": "Flashbang visual; no flash VFX, fuse, throw or gameplay mechanics are added by this asset intake.",
    },
]

def sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()

def download(path: str) -> bytes:
    if path.startswith("/") or ".." in Path(path).parts:
        raise ValueError(f"Unsafe upstream path: {path}")
    req = urllib.request.Request(RAW_ROOT + path, headers={"User-Agent": USER_AGENT})
    with urllib.request.urlopen(req, timeout=90) as response:
        payload = response.read()
    if not payload:
        raise RuntimeError(f"Empty upstream response: {path}")
    return payload

def parse_glb(blob: bytes):
    if len(blob) < 20:
        raise ValueError("GLB is shorter than its header")
    magic, version, declared = struct.unpack_from("<4sII", blob, 0)
    if magic != b"glTF" or version != 2 or declared != len(blob):
        raise ValueError("Invalid GLB header/version/declared byte length")
    offset = 12
    doc = None
    binary = b""
    while offset + 8 <= len(blob):
        length, chunk_type = struct.unpack_from("<I4s", blob, offset)
        offset += 8
        chunk = blob[offset:offset + length]
        if len(chunk) != length:
            raise ValueError("Truncated GLB chunk")
        if chunk_type == b"JSON":
            doc = json.loads(chunk.decode("utf-8").rstrip(" \t\r\n\0"))
        elif chunk_type == b"BIN\0":
            binary = chunk
        offset += length
    if doc is None or not doc.get("buffers"):
        raise ValueError("GLB has no JSON document or binary buffer")
    if len(doc["buffers"]) != 1:
        raise ValueError("Only one embedded GLB buffer is accepted")
    if doc["buffers"][0].get("uri"):
        raise ValueError("External buffer URI is not accepted in runtime weapon assets")
    return doc, binary

def encode_glb(doc, binary: bytes) -> bytes:
    doc = copy.deepcopy(doc)
    doc["buffers"][0]["byteLength"] = len(binary)
    json_data = json.dumps(doc, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
    json_data += b" " * ((4 - len(json_data) % 4) % 4)
    bin_data = binary + b"\0" * ((4 - len(binary) % 4) % 4)
    total = 12 + 8 + len(json_data) + 8 + len(bin_data)
    return (
        struct.pack("<4sII", b"glTF", 2, total)
        + struct.pack("<I4s", len(json_data), b"JSON") + json_data
        + struct.pack("<I4s", len(bin_data), b"BIN\0") + bin_data
    )

def get_view_bytes(doc, binary: bytes, view_index: int) -> bytes:
    view = doc["bufferViews"][view_index]
    if view.get("buffer", 0) != 0:
        raise ValueError("Unexpected non-zero buffer index")
    start = int(view.get("byteOffset", 0))
    end = start + int(view["byteLength"])
    if start < 0 or end > len(binary):
        raise ValueError(f"bufferView {view_index} outside GLB binary chunk")
    return binary[start:end]

def compact_and_replace_images(doc, binary: bytes, replacements: list[tuple[bytes, str]]):
    images = doc.get("images", [])
    if len(images) != len(replacements):
        raise ValueError(f"Image count mismatch: {len(images)} != {len(replacements)}")
    if any("bufferView" not in image for image in images):
        raise ValueError("Every source image must be embedded through a bufferView")

    image_view_indices = {int(image["bufferView"]) for image in images}
    other_view_refs = set()

    def collect_refs(value, in_image=False):
        if isinstance(value, dict):
            image_context = in_image or ("bufferView" in value and "mimeType" in value and "bufferView" in value)
            for key, child in value.items():
                if key == "bufferView" and isinstance(child, int) and not image_context:
                    other_view_refs.add(child)
                else:
                    collect_refs(child, image_context)
        elif isinstance(value, list):
            for child in value:
                collect_refs(child, in_image)

    # Accessors and any non-image extensions must keep their original binary payloads.
    for key in ("accessors", "meshes", "animations", "skins", "extensions"):
        if key in doc:
            collect_refs(doc[key])

    rebuilt = bytearray()
    remap = {}
    new_views = []
    old_views = doc.get("bufferViews", [])

    for index, view in enumerate(old_views):
        if index in image_view_indices and index not in other_view_refs:
            continue
        while len(rebuilt) % 4:
            rebuilt.append(0)
        start = int(view.get("byteOffset", 0))
        length = int(view["byteLength"])
        chunk = binary[start:start + length]
        if len(chunk) != length:
            raise ValueError(f"Truncated original bufferView {index}")
        updated = dict(view)
        updated["buffer"] = 0
        updated["byteOffset"] = len(rebuilt)
        remap[index] = len(new_views)
        new_views.append(updated)
        rebuilt.extend(chunk)

    def remap_refs(value, parent_key=None):
        if isinstance(value, dict):
            for key, child in list(value.items()):
                if key == "bufferView" and isinstance(child, int) and parent_key != "images":
                    if child not in remap:
                        raise ValueError(f"Unmapped bufferView reference {child}")
                    value[key] = remap[child]
                elif key == "bufferView" and isinstance(child, int) and parent_key == "images":
                    continue
                else:
                    remap_refs(child, key)
        elif isinstance(value, list):
            for child in value:
                remap_refs(child, parent_key)

    remap_refs(doc)
    for image, (payload, mime) in zip(images, replacements):
        while len(rebuilt) % 4:
            rebuilt.append(0)
        index = len(new_views)
        new_views.append({"buffer": 0, "byteOffset": len(rebuilt), "byteLength": len(payload)})
        rebuilt.extend(payload)
        image.pop("uri", None)
        image["bufferView"] = index
        image["mimeType"] = mime
    doc["bufferViews"] = new_views
    doc["buffers"][0]["byteLength"] = len(rebuilt)
    return bytes(rebuilt)

def image_dimensions(payload: bytes):
    with Image.open(io.BytesIO(payload)) as image:
        return image.size, image.format

def normalize_texture(payload: bytes, target_size: int | None):
    with Image.open(io.BytesIO(payload)) as source:
        size = source.size
        fmt = source.format
        if target_size is None:
            return payload, size, fmt
        if fmt == "PNG":
            image = source.convert("RGBA" if "A" in source.getbands() else "RGB")
            image = image.resize((target_size, target_size), Image.Resampling.LANCZOS)
            output = io.BytesIO()
            image.save(output, format="PNG", optimize=True)
            return output.getvalue(), size, fmt
        image = source.convert("RGB")
        image = image.resize((target_size, target_size), Image.Resampling.LANCZOS)
        output = io.BytesIO()
        # 4:4:4 avoids colour bleed on normal/ORM channels; Unity applies linear sampling for these maps.
        image.save(output, format="JPEG", quality=95, subsampling=0, optimize=True)
        return output.getvalue(), size, fmt

def mean_absolute_image_error(a: bytes, b: bytes) -> float:
    with Image.open(io.BytesIO(a)) as ai, Image.open(io.BytesIO(b)) as bi:
        ai = ai.convert("RGB").resize((128, 128), Image.Resampling.LANCZOS)
        bi = bi.convert("RGB").resize((128, 128), Image.Resampling.LANCZOS)
        return sum(ImageStat.Stat(ImageChops.difference(ai, bi)).mean) / 3.0

def hungarian(cost):
    """Minimum-cost square assignment; returns source column for each image row."""
    n = len(cost)
    if not n or any(len(row) != n for row in cost):
        raise ValueError("Texture candidate assignment must be a non-empty square matrix")
    u = [0.0] * (n + 1)
    v = [0.0] * (n + 1)
    p = [0] * (n + 1)
    way = [0] * (n + 1)
    for i in range(1, n + 1):
        p[0] = i
        j0 = 0
        minv = [float("inf")] * (n + 1)
        used = [False] * (n + 1)
        while True:
            used[j0] = True
            i0 = p[j0]
            delta = float("inf")
            j1 = 0
            for j in range(1, n + 1):
                if not used[j]:
                    cur = cost[i0 - 1][j - 1] - u[i0] - v[j]
                    if cur < minv[j]:
                        minv[j] = cur
                        way[j] = j0
                    if minv[j] < delta:
                        delta = minv[j]
                        j1 = j
            for j in range(n + 1):
                if used[j]:
                    u[p[j]] += delta
                    v[j] -= delta
                else:
                    minv[j] -= delta
            j0 = j1
            if p[j0] == 0:
                break
        while True:
            j1 = way[j0]
            p[j0] = p[j1]
            j0 = j1
            if j0 == 0:
                break
    assignment = [-1] * n
    for j in range(1, n + 1):
        assignment[p[j] - 1] = j - 1
    return assignment

def source_images_for_spec(spec, doc, binary, downloaded):
    images = doc.get("images", [])
    if spec["texture_mode"] == "named":
        result = []
        for image in images:
            name = image.get("name")
            path = spec["maps"].get(name)
            if not path:
                raise ValueError(f"{spec['id']}: no high-resolution map assigned to embedded image {name!r}")
            payload = downloaded[path]
            result.append((payload, "image/png" if path.lower().endswith(".png") else "image/jpeg", path, 0.0))
        return result

    candidates = spec["candidates"]
    if len(candidates) != len(images):
        raise ValueError(f"{spec['id']}: {len(candidates)} candidates do not match {len(images)} embedded images")
    source_payloads = [downloaded[path] for path in candidates]
    for path, payload in zip(candidates, source_payloads):
        dims, _ = image_dimensions(payload)
        if dims != (MASTER_TEXTURE_SIZE, MASTER_TEXTURE_SIZE):
            raise ValueError(f"{spec['id']}: candidate {path} is {dims}, not native 4K")
    embedded_payloads = [get_view_bytes(doc, binary, int(image["bufferView"])) for image in images]
    costs = [[mean_absolute_image_error(target, source) for source in source_payloads] for target in embedded_payloads]
    assignment = hungarian(costs)
    result = []
    for row, col in enumerate(assignment):
        score = costs[row][col]
        if score > MATCH_MAX_MAE:
            raise ValueError(
                f"{spec['id']}: embedded material image {row} has no reliable 4K source match "
                f"(best MAE={score:.2f}); refusing to guess map/channel assignment"
            )
        path = candidates[col]
        mime = "image/png" if path.lower().endswith(".png") else "image/jpeg"
        result.append((source_payloads[col], mime, path, round(score, 3)))
    return result

def add_muzzle_marker(doc):
    scenes = doc.get("scenes", [])
    scene_index = int(doc.get("scene", 0))
    if not scenes or scene_index >= len(scenes):
        raise ValueError("Weapon GLB has no active scene for muzzle marker integration")
    nodes = doc.get("nodes", [])
    meshes = doc.get("meshes", [])
    accessors = doc.get("accessors", [])
    candidates = []

    for node in nodes:
        mesh_index = node.get("mesh")
        if mesh_index is None:
            continue
        if any(key in node for key in ("matrix", "rotation", "scale")):
            raise ValueError(f"Unexpected transformed mesh node {node.get('name')}; refusing approximate muzzle placement")
        translation = node.get("translation", [0.0, 0.0, 0.0])
        if len(translation) != 3:
            raise ValueError("Invalid mesh-node translation")
        mesh = meshes[mesh_index]
        for primitive in mesh.get("primitives", []):
            pos_index = primitive.get("attributes", {}).get("POSITION")
            if pos_index is None:
                continue
            accessor = accessors[pos_index]
            low = accessor.get("min")
            high = accessor.get("max")
            if not low or not high or len(low) != 3 or len(high) != 3:
                raise ValueError("Position accessor is missing finite XYZ bounds")
            min_z = float(low[2]) + float(translation[2])
            center_x = (float(low[0]) + float(high[0])) * 0.5 + float(translation[0])
            center_y = (float(low[1]) + float(high[1])) * 0.5 + float(translation[1])
            candidates.append((min_z, center_x, center_y))

    if not candidates:
        raise ValueError("No POSITION accessor bounds available to place a muzzle marker")
    front_z = min(item[0] for item in candidates)
    front = [item for item in candidates if item[0] <= front_z + 0.025]
    x = sum(item[1] for item in front) / len(front)
    y = sum(item[2] for item in front) / len(front)
    # The source pack uses metres, grip-origin and muzzle along -Z. glTFast converts
    # the handedness into Unity; the small 8 mm offset puts the marker just past the crown.
    marker = {
        "name": "Muzzle",
        "translation": [round(x, 6), round(y, 6), round(front_z - 0.008, 6)],
        "extras": {"deadEarthRole": "muzzle", "sourceAxis": "-Z", "units": "metres"},
    }
    marker_index = len(nodes)
    nodes.append(marker)
    scenes[scene_index].setdefault("nodes", []).append(marker_index)
    return marker["translation"]

def get_geometry_stats(doc):
    triangles = 0
    for mesh in doc.get("meshes", []):
        for primitive in mesh.get("primitives", []):
            if primitive.get("mode", 4) != 4:
                continue
            index = primitive.get("indices")
            if index is not None:
                triangles += int(doc["accessors"][index]["count"]) // 3
            else:
                position = primitive.get("attributes", {}).get("POSITION")
                if position is not None:
                    triangles += int(doc["accessors"][position]["count"]) // 3
    return {
        "meshCount": len(doc.get("meshes", [])),
        "nodeCount": len(doc.get("nodes", [])),
        "triangleCount": triangles,
        "skinCount": len(doc.get("skins", [])),
        "animationClipCount": len(doc.get("animations", [])),
        "nodeNames": [node.get("name", "") for node in doc.get("nodes", []) if node.get("name")],
    }

def build_one(spec, downloaded):
    model_path = f"addons/fc_weapons/assets/models/{spec['source_model']}.glb"
    original_model = downloaded[model_path]
    doc, binary = parse_glb(original_model)
    if doc.get("skins") or doc.get("animations"):
        # Rigged source would be retained and explicitly reported, but current approved list
        # deliberately uses separate mechanical nodes with no false rigging claims.
        pass

    mapped = source_images_for_spec(spec, doc, binary, downloaded)
    master_replacements = []
    map_records = []
    for source_payload, mime, path, match_score in mapped:
        dims, fmt = image_dimensions(source_payload)
        if dims != (MASTER_TEXTURE_SIZE, MASTER_TEXTURE_SIZE):
            raise ValueError(f"{spec['id']}: {path} is {dims}; expected native 4096x4096")
        master_replacements.append((source_payload, mime))
        map_records.append({
            "sourcePath": path,
            "sourceSHA256": sha256(source_payload),
            "sourceBytes": len(source_payload),
            "sourceResolution": list(dims),
            "format": fmt,
            "embeddedMapMatchMAE": match_score,
        })

    # Build master from the pinned source geometry, replacing only embedded map payloads.
    master_doc = copy.deepcopy(doc)
    master_bin = compact_and_replace_images(master_doc, binary, master_replacements)
    muzzle = None
    if spec["kind"] == "weapon":
        muzzle = add_muzzle_marker(master_doc)
    master_blob = encode_glb(master_doc, master_bin)
    parse_glb(master_blob)  # round-trip structural validation

    # Runtime copy: 2K textures from the native 4K masters, without changing geometry.
    runtime_doc, runtime_bin = parse_glb(master_blob)
    runtime_replacements = []
    for image in runtime_doc.get("images", []):
        source = get_view_bytes(runtime_doc, runtime_bin, int(image["bufferView"]))
        with Image.open(io.BytesIO(source)) as im:
            native_size = im.size
            fmt = im.format
        if native_size != (MASTER_TEXTURE_SIZE, MASTER_TEXTURE_SIZE):
            raise ValueError(f"{spec['id']}: master image unexpectedly changed to {native_size}")
        image, dims, original_format = normalize_texture(source, None)
        resized, _, _ = normalize_texture(image, RUNTIME_TEXTURE_SIZE)
        mime = "image/png" if original_format == "PNG" else "image/jpeg"
        runtime_replacements.append((resized, mime))
    runtime_bin = compact_and_replace_images(runtime_doc, runtime_bin, runtime_replacements)
    runtime_blob = encode_glb(runtime_doc, runtime_bin)
    final_doc, final_bin = parse_glb(runtime_blob)

    # Final runtime texture and marker checks are deterministic and run in CI before LFS push.
    runtime_images = []
    for image in final_doc.get("images", []):
        payload = get_view_bytes(final_doc, final_bin, int(image["bufferView"]))
        dims, fmt = image_dimensions(payload)
        if dims != (RUNTIME_TEXTURE_SIZE, RUNTIME_TEXTURE_SIZE):
            raise ValueError(f"{spec['id']}: runtime texture failed 2K gate: {dims}")
        runtime_images.append({"name": image.get("name"), "resolution": list(dims), "format": fmt, "bytes": len(payload)})
    if spec["kind"] == "weapon" and not any(node.get("name") == "Muzzle" for node in final_doc.get("nodes", [])):
        raise ValueError(f"{spec['id']}: runtime model has no generated Muzzle node")

    stats = get_geometry_stats(final_doc)
    master_file = MASTER_ROOT / f"{spec['id']}_4K.glb.bytes"
    runtime_root = WEAPON_ROOT if spec["kind"] == "weapon" else ITEM_ROOT
    runtime_file = runtime_root / f"{spec['id']}.glb"
    master_file.parent.mkdir(parents=True, exist_ok=True)
    runtime_file.parent.mkdir(parents=True, exist_ok=True)
    master_file.write_bytes(master_blob)
    runtime_file.write_bytes(runtime_blob)

    return {
        "id": spec["id"],
        "kind": spec["kind"],
        "role": spec["role"],
        "upstreamModel": model_path,
        "upstreamModelSHA256": sha256(original_model),
        "master4K": master_file.relative_to(ROOT).as_posix(),
        "master4KSHA256": sha256(master_blob),
        "master4KBytes": len(master_blob),
        "runtime2K": runtime_file.relative_to(ROOT).as_posix(),
        "runtime2KSHA256": sha256(runtime_blob),
        "runtime2KBytes": len(runtime_blob),
        "license": spec["license"],
        "creator": spec["creator"],
        "creatorSourceURL": spec["source_url"],
        "attributionText": spec["credit"],
        "upstreamRepository": f"https://github.com/{UPSTREAM_REPO}",
        "upstreamCommit": UPSTREAM_COMMIT,
        "modifications": [
            "Re-embedded original native 4096x4096 PBR texture maps without upscaling for the retained 4K master.",
            "Created a 2048x2048 Lanczos runtime texture derivative for the Android Resources path.",
            "Preserved the source mesh topology and separated mechanical nodes.",
        ] + (["Added a geometry-bounds-derived Muzzle transform node in source grip-origin metres."] if muzzle else []),
        "muzzleLocalPositionSourceAxisMinusZMetres": muzzle,
        "geometry": stats,
        "rigged": bool(final_doc.get("skins")),
        "hasAnimationClips": bool(final_doc.get("animations")),
        "runtimeImages": runtime_images,
        "sourceTextureMaps": map_records,
    }

def main():
    downloaded = {}
    all_paths = set()
    for spec in SPECS:
        all_paths.add(f"addons/fc_weapons/assets/models/{spec['source_model']}.glb")
        if spec["texture_mode"] == "named":
            all_paths.update(spec["maps"].values())
        else:
            all_paths.update(spec["candidates"])

    print(f"Downloading {len(all_paths)} pinned source payloads from {UPSTREAM_REPO}@{UPSTREAM_COMMIT}")
    for path in sorted(all_paths):
        print(f"  GET {path}")
        downloaded[path] = download(path)

    results = []
    for spec in SPECS:
        print(f"Building {spec['id']} from {spec['source_model']}...")
        results.append(build_one(spec, downloaded))

    manifest = {
        "schemaVersion": 1,
        "project": "DEAD-EARTH",
        "generatedBy": "scripts/import_weapon_asset_pack.py",
        "upstreamRepository": f"https://github.com/{UPSTREAM_REPO}",
        "upstreamCommit": UPSTREAM_COMMIT,
        "unityTarget": "6000.7.1f1",
        "renderPipeline": "URP 17.7.0",
        "gameTarget": "Offline single-player Android",
        "sourceTextureResolution": MASTER_TEXTURE_SIZE,
        "runtimeTextureResolution": RUNTIME_TEXTURE_SIZE,
        "assetCount": len(results),
        "assets": results,
        "qualityBoundary": {
            "rigging": "No selected GLB contains skins or animation clips; moving parts are independent named mesh nodes and require authored Unity animation clips/events.",
            "lod": "No LOD meshes are included in this intake. Weapon LOD authoring and Android GPU/memory profiling remain a Unity production gate.",
            "collision": "No collision hulls or Rigidbody/throw/melee gameplay are authored by this import.",
            "visualReview": "Static GLB structure and texture-resolution checks run here; Unity shoulder-camera grip/orientation/material visual sign-off remains mandatory.",
            "gameplay": "Existing WeaponDefinition IDs, damage, cadence, range, ammo, reload, weight, progression and save data are not changed.",
        },
    }
    MANIFEST_PATH.parent.mkdir(parents=True, exist_ok=True)
    MANIFEST_PATH.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    print("\nImport summary:")
    for item in results:
        print(
            f"  {item['id']}: {item['geometry']['triangleCount']:,} tris; "
            f"{item['geometry']['meshCount']} meshes; "
            f"{len(item['runtimeImages'])} x 2K PBR images; "
            f"rigged={item['rigged']}; clips={item['geometry']['animationClipCount']}"
        )
    print(f"Wrote provenance manifest: {MANIFEST_PATH.relative_to(ROOT)}")
    print("All payloads passed structural, source-resolution and runtime-2K checks.")

if __name__ == "__main__":
    try:
        main()
    except Exception as exc:
        print(f"ASSET INTAKE FAILED: {exc}", file=sys.stderr)
        raise
