import io
import json
import struct
import unittest

from PIL import Image

from transcode_polyhaven_webp_glbs import TranscodeError, parse_glb, transcode_glb


def build_glb(document, binary):
    document["buffers"][0]["byteLength"] = len(binary)
    json_chunk = json.dumps(document, separators=(",", ":")).encode("utf-8")
    json_chunk += b" " * ((-len(json_chunk)) % 4)
    padded_bin = binary + b"\x00" * ((-len(binary)) % 4)
    chunks = (
        struct.pack("<II", len(json_chunk), 0x4E4F534A) + json_chunk
        + struct.pack("<II", len(padded_bin), 0x004E4942) + padded_bin
    )
    return b"glTF" + struct.pack("<II", 2, 12 + len(chunks)) + chunks


def make_webp():
    image = Image.new("RGBA", (4, 3))
    pixels = [
        (x * 50, y * 70, (x + y) * 25, 255 if x < 3 else 96)
        for y in range(3) for x in range(4)
    ]
    image.putdata(pixels)
    stream = io.BytesIO()
    image.save(stream, format="WEBP", lossless=True)
    return stream.getvalue(), pixels


class WebpGlbTranscodeTests(unittest.TestCase):
    def fixture(self):
        webp, pixels = make_webp()
        geometry = b"GEOMDATA1234"
        offset = (len(geometry) + 3) & ~3
        binary = geometry + b"\x00" * (offset - len(geometry)) + webp
        document = {
            "asset": {"version": "2.0"},
            "buffers": [{"byteLength": len(binary)}],
            "bufferViews": [
                {"buffer": 0, "byteOffset": 0, "byteLength": len(geometry)},
                {"buffer": 0, "byteOffset": offset, "byteLength": len(webp)},
            ],
            "images": [{"bufferView": 1, "mimeType": "image/webp"}],
            "textures": [{"extensions": {"EXT_texture_webp": {"source": 0}}}],
            "extensionsUsed": ["EXT_texture_webp"],
            "extensionsRequired": ["EXT_texture_webp"],
        }
        return build_glb(document, binary), geometry, pixels

    def test_webp_becomes_embedded_png_and_texture_source_is_core(self):
        source, geometry, expected_pixels = self.fixture()
        converted, image_reports, remaining, material_extensions = transcode_glb(source, "fixture")
        document, binary, _ = parse_glb(converted, "fixture")
        self.assertNotIn("EXT_texture_webp", document.get("extensionsUsed", []))
        self.assertNotIn("EXT_texture_webp", document.get("extensionsRequired", []))
        self.assertEqual(document["textures"][0]["source"], 0)
        self.assertNotIn("extensions", document["textures"][0])
        self.assertEqual(document["images"][0]["mimeType"], "image/png")
        self.assertEqual(remaining, [])
        self.assertEqual(material_extensions, [])
        self.assertEqual(binary[:len(geometry)], geometry)
        view = document["bufferViews"][document["images"][0]["bufferView"]]
        start, size = view.get("byteOffset", 0), view["byteLength"]
        with Image.open(io.BytesIO(binary[start:start + size])) as output:
            self.assertEqual(output.format, "PNG")
            self.assertEqual(output.size, (4, 3))
            self.assertEqual(
                [output.getpixel((x, y)) for y in range(output.height) for x in range(output.width)],
                expected_pixels,
            )
        self.assertEqual(image_reports[0]["targetFormat"], "PNG")

    def test_source_bytes_are_not_modified(self):
        source, _, _ = self.fixture()
        original = bytes(source)
        transcode_glb(source, "fixture")
        self.assertEqual(source, original)

    def test_external_image_uri_is_rejected(self):
        source, _, _ = self.fixture()
        document, binary, _ = parse_glb(source, "fixture")
        document["images"][0] = {"uri": "https://example.invalid/texture.webp", "mimeType": "image/webp"}
        with self.assertRaises(TranscodeError):
            transcode_glb(build_glb(document, binary), "fixture")

    def test_malformed_webp_is_rejected(self):
        source, _, _ = self.fixture()
        document, binary, _ = parse_glb(source, "fixture")
        view = document["bufferViews"][1]
        start, size = view["byteOffset"], view["byteLength"]
        binary = binary[:start] + b"bad-webp".ljust(size, b"!") + binary[start + size:]
        with self.assertRaises(TranscodeError):
            transcode_glb(build_glb(document, binary), "fixture")

    def test_non_webp_material_extensions_are_preserved_exactly(self):
        source, _, _ = self.fixture()
        document, binary, _ = parse_glb(source, "fixture")
        extension = {"KHR_materials_specular": {"specularFactor": 0.4}}
        document["materials"] = [{"extensions": extension}]
        document["extensionsUsed"] = ["EXT_texture_webp", "KHR_materials_specular"]
        prepared, _, remaining, material_extensions = transcode_glb(
            build_glb(document, binary), "fixture"
        )
        result, _, _ = parse_glb(prepared, "fixture prepared")
        self.assertEqual(result["materials"][0]["extensions"], extension)
        self.assertEqual(remaining, ["KHR_materials_specular"])
        self.assertEqual(material_extensions, ["KHR_materials_specular"])


if __name__ == "__main__":
    unittest.main()
