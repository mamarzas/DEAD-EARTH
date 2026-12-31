from __future__ import annotations

import io
import json
import struct
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]

from Tools.AssetForensics.asset_forensic_audit import (  # noqa: E402
    inspect_gltf,
    read_gltf,
    safe_member_name,
)
from Tools.AssetForensics import convert_gltf_webp_images as webp_converter  # noqa: E402


def _chunk(kind: bytes, payload: bytes, *, pad: bool = True) -> bytes:
    if pad:
        payload += b" " * ((4 - len(payload) % 4) % 4)
    return struct.pack("<I4s", len(payload), kind) + payload


def make_glb(document: dict, *, binary: bytes | None = None, chunks: list[tuple[bytes, bytes]] | None = None) -> bytes:
    if chunks is None:
        json_bytes = json.dumps(document, separators=(",", ":")).encode("utf-8")
        chunks = [(b"JSON", json_bytes)]
        if binary is not None:
            chunks.append((b"BIN" + bytes([0]), binary))
    body = b"".join(_chunk(kind, payload) for kind, payload in chunks)
    total = 12 + len(body)
    return struct.pack("<4sII", b"glTF", 2, total) + body


def make_skinned_document() -> dict:
    return {
        "asset": {"version": "2.0"},
        "scene": 0,
        "scenes": [{"nodes": [0]}],
        "nodes": [{"name": "Armature", "children": [1]}, {"name": "Hips"}],
        "meshes": [{
            "name": "Body",
            "primitives": [{
                "attributes": {
                    "POSITION": 0,
                    "NORMAL": 0,
                    "TEXCOORD_0": 1,
                    "JOINTS_0": 2,
                    "WEIGHTS_0": 3,
                    "JOINTS_1": 8,
                },
                "indices": 4,
                "targets": [{"POSITION": 9}],
                "mode": 4,
            }]
        }],
        "accessors": [
            {"count": 3, "type": "VEC3", "componentType": 5126, "min": [-1, 0, 0], "max": [1, 2, 0]},
            {"count": 3, "type": "VEC2", "componentType": 5126, "min": [-0.1, 0], "max": [1.1, 1]},
            {"count": 3, "type": "VEC4", "componentType": 5123},
            {"count": 3, "type": "VEC4", "componentType": 5126},
            {"count": 3, "type": "SCALAR", "componentType": 5123},
            {"count": 1, "type": "MAT4", "componentType": 5126},
            {"count": 2, "type": "SCALAR", "componentType": 5126, "min": [0.0], "max": [1.25]},
            {"count": 2, "type": "VEC4", "componentType": 5126},
            {"count": 3, "type": "VEC4", "componentType": 5123},
            {"count": 3, "type": "VEC3", "componentType": 5126},
        ],
        "skins": [{"name": "Humanoid", "joints": [1], "skeleton": 0, "inverseBindMatrices": 5}],
        "animations": [{
            "name": "Idle",
            "samplers": [{"input": 6, "output": 7, "interpolation": "LINEAR"}],
            "channels": [{"sampler": 0, "target": {"node": 1, "path": "rotation"}}],
        }],
        "materials": [{"name": "Skin", "pbrMetallicRoughness": {"metallicFactor": 0, "roughnessFactor": 0.7}}],
    }


class AssetForensicAuditTests(unittest.TestCase):
    def test_glb_v2_json_and_binary_chunks_are_returned(self):
        document = {"asset": {"version": "2.0"}}
        binary = bytes([1, 2, 3, 4])
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "source.glb"
            path.write_bytes(make_glb(document, binary=binary))
            parsed, payload = read_gltf(path)
        self.assertEqual("2.0", parsed["asset"]["version"])
        self.assertEqual(binary, payload)

    def test_glb_declared_file_length_must_match_actual_bytes(self):
        data = make_glb({"asset": {"version": "2.0"}})
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "truncated.glb"
            path.write_bytes(data[:-4])
            with self.assertRaisesRegex(ValueError, "does not match file length"):
                read_gltf(path)

    def test_glb_chunk_must_fit_inside_declared_container(self):
        json_payload = b"{}  "
        body = struct.pack("<I4s", 256, b"JSON") + json_payload
        data = struct.pack("<4sII", b"glTF", 2, 12 + len(body)) + body
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "overflow.glb"
            path.write_bytes(data)
            with self.assertRaisesRegex(ValueError, "chunk exceeds"):
                read_gltf(path)

    def test_glb_json_chunk_must_be_first(self):
        data = make_glb({"asset": {"version": "2.0"}}, chunks=[
            (b"BIN" + bytes([0]), bytes([0, 0, 0, 0])),
            (b"JSON", b'{"asset":{"version":"2.0"}}'),
        ])
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "wrong-order.glb"
            path.write_bytes(data)
            with self.assertRaisesRegex(ValueError, "first GLB chunk must be JSON"):
                read_gltf(path)

    def test_glb_rejects_duplicate_json_chunks(self):
        data = make_glb({"asset": {"version": "2.0"}}, chunks=[
            (b"JSON", b'{"asset":{"version":"2.0"}}'),
            (b"JSON", b'{"asset":{"version":"2.0"}}'),
        ])
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "duplicate-json.glb"
            path.write_bytes(data)
            with self.assertRaisesRegex(ValueError, "multiple JSON chunks"):
                read_gltf(path)

    def test_static_inventory_reports_skin_bind_pose_joints_and_animation_targets(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "skinned.glb"
            path.write_bytes(make_glb(make_skinned_document()))
            models = []
            inspect_gltf(path, "skinned.glb", {}, models)
        self.assertEqual(1, len(models))
        record = models[0]
        self.assertEqual(1, record["triangleCount"])
        self.assertEqual(1, record["skinCount"])
        self.assertEqual(["Hips"], record["skinDetails"][0]["jointNodeNames"])
        self.assertTrue(record["skinDetails"][0]["inverseBindMatricesCountMatchesJoints"])
        self.assertEqual(["0"], record["primitiveSkinAttributes"][0]["pairedInfluenceSets"])
        self.assertEqual(["1"], record["primitiveSkinAttributes"][0]["missingWeightSets"])
        self.assertEqual(1, len(record["skinningIssues"]))
        self.assertEqual(1.25, record["animationDetails"][0]["samplers"][0]["durationSeconds"])
        self.assertEqual("Hips", record["animationDetails"][0]["channels"][0]["nodeName"])
        self.assertEqual(1, record["morphTargetCountsByMesh"][0])
        self.assertTrue(record["uvIssues"])

    def test_parse_failure_is_recorded_as_failure_not_as_an_approved_model(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "bad.glb"
            path.write_bytes(b"not a glTF document")
            models = []
            inspect_gltf(path, "bad.glb", {}, models)
        self.assertEqual("PARSE_FAILED", models[0]["status"])
        self.assertNotIn("runtimeApproved", models[0])

    def test_archive_member_paths_reject_traversal_and_absolute_paths(self):
        self.assertTrue(safe_member_name("Characters/Scout/body.glb"))
        self.assertFalse(safe_member_name("../outside.glb"))
        self.assertFalse(safe_member_name("C:/outside.glb"))
        self.assertFalse(safe_member_name("/outside.glb"))


def make_webp_glb():
    image_module = webp_converter.Image
    if image_module is None:
        raise RuntimeError("Pillow unavailable")
    image_bytes = io.BytesIO()
    image_module.new("RGB", (8, 4), (63, 91, 127)).save(image_bytes, format="WEBP", quality=95)
    webp = image_bytes.getvalue()
    document = {
        "asset": {"version": "2.0"},
        "buffers": [{"byteLength": len(webp)}],
        "bufferViews": [{"buffer": 0, "byteOffset": 0, "byteLength": len(webp)}],
        "images": [{"name": "BaseColor", "mimeType": "image/webp", "bufferView": 0}],
        "textures": [{"extensions": {"EXT_texture_webp": {"source": 0}}}],
        "materials": [{"pbrMetallicRoughness": {"baseColorTexture": {"index": 0}}}],
        "meshes": [{"primitives": [{"attributes": {"POSITION": 0}, "mode": 4}]}],
        "nodes": [{"name": "Body", "mesh": 0, "translation": [0.0, 0.91, 0.0]}],
        "extensionsUsed": ["EXT_texture_webp"],
        "extensionsRequired": ["EXT_texture_webp"],
    }
    json_bytes = json.dumps(document, separators=(",", ":")).encode("utf-8")
    json_bytes += b" " * ((-len(json_bytes)) % 4)
    binary = webp + bytes((0,)) * ((-len(webp)) % 4)
    total = 12 + 8 + len(json_bytes) + 8 + len(binary)
    payload = struct.pack("<4sII", b"glTF", 2, total)
    payload += struct.pack("<I4s", len(json_bytes), b"JSON") + json_bytes
    payload += struct.pack("<I4s", len(binary), b"BIN" + bytes((0,))) + binary
    return document, webp, payload


@unittest.skipIf(webp_converter.Image is None, "Pillow unavailable in this test environment")
class GLBWebPCompatibilityTests(unittest.TestCase):
    def test_webp_texture_derivative_removes_extension_and_preserves_source_geometry(self):
        original_document, original_webp, source_bytes = make_webp_glb()
        with tempfile.TemporaryDirectory() as temporary:
            source = Path(temporary) / "source.glb"
            output = Path(temporary) / "derived.glb"
            source.write_bytes(source_bytes)
            source_hash = webp_converter._sha(source.read_bytes())
            result = webp_converter.convert_webp_to_png(source, output)
            derived, derived_bin = webp_converter._read_glb(output)

            self.assertEqual(source_hash, webp_converter._sha(source.read_bytes()))
            self.assertEqual(original_document["meshes"], derived["meshes"])
            self.assertEqual(original_document["nodes"], derived["nodes"])
            self.assertNotIn("EXT_texture_webp", derived.get("extensionsUsed", []))
            self.assertNotIn("EXT_texture_webp", derived.get("extensionsRequired", []))
            self.assertEqual("image/png", derived["images"][0]["mimeType"])
            self.assertEqual(0, derived["textures"][0]["source"])
            self.assertEqual("image/png", derived["images"][0]["mimeType"])
            png_bytes = webp_converter._view_bytes(derived, derived_bin, derived["images"][0], 0)
            with webp_converter.Image.open(io.BytesIO(png_bytes)) as decoded:
                self.assertEqual((8, 4), decoded.size)
                self.assertEqual("PNG", decoded.format)
            self.assertEqual(source_hash, result["sourceSha256"])
            self.assertFalse(result["runtimeApproved"])
            self.assertEqual(0, result["skinCount"])
            self.assertEqual(0, result["animationCount"])

    def test_webp_derivative_refuses_to_overwrite_immutable_source(self):
        _, _, source_bytes = make_webp_glb()
        with tempfile.TemporaryDirectory() as temporary:
            source = Path(temporary) / "source.glb"
            source.write_bytes(source_bytes)
            with self.assertRaisesRegex(ValueError, "source and output must differ"):
                webp_converter.convert_webp_to_png(source, source)

    def test_webp_derivative_refuses_ambiguous_texture_sources(self):
        document, _, source_bytes = make_webp_glb()
        document["textures"][0]["source"] = 0
        json_bytes = json.dumps(document, separators=(",", ":")).encode("utf-8")
        json_bytes += b" " * ((-len(json_bytes)) % 4)
        bin_chunk = source_bytes[12 + 8 + struct.unpack_from("<I", source_bytes, 12)[0] + 8:]
        total = 12 + 8 + len(json_bytes) + 8 + len(bin_chunk)
        malformed = struct.pack("<4sII", b"glTF", 2, total)
        malformed += struct.pack("<I4s", len(json_bytes), b"JSON") + json_bytes
        malformed += struct.pack("<I4s", len(bin_chunk), b"BIN" + bytes((0,))) + bin_chunk
        with tempfile.TemporaryDirectory() as temporary:
            source = Path(temporary) / "ambiguous.glb"
            output = Path(temporary) / "output.glb"
            source.write_bytes(malformed)
            with self.assertRaisesRegex(ValueError, "ambiguous"):
                webp_converter.convert_webp_to_png(source, output)


if __name__ == "__main__":
    unittest.main()
