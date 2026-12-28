from __future__ import annotations

import sys
import tempfile
import unittest
from pathlib import Path

TOOLS_DIR = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(TOOLS_DIR))
from AssetForensics.lfs_pointer_inventory import collect_inventory, parse_pointer

VALID_POINTER = (
    "version https://git-lfs.github.com/spec/v1\n"
    "oid sha256:" + ("a" * 64) + "\n"
    "size 1024\n"
).encode("ascii")


class LfsPointerInventoryTests(unittest.TestCase):
    def test_parses_valid_pointer_metadata(self):
        self.assertEqual(
            {"oid_sha256": "a" * 64, "size_bytes": 1024},
            parse_pointer(VALID_POINTER),
        )

    def test_non_pointer_binary_is_ignored(self):
        self.assertIsNone(parse_pointer(b"\x00\x01\x02binary"))

    def test_malformed_pointer_is_rejected(self):
        malformed = (
            "version https://git-lfs.github.com/spec/v1\n"
            "oid sha256:not-a-hash\nsize 12\n"
        ).encode("ascii")
        with self.assertRaises(ValueError):
            parse_pointer(malformed)

    def test_pointer_inside_quarantine_is_reported_without_failure(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            source = root / "AssetStaging/SourceAssets/model.glb"
            source.parent.mkdir(parents=True)
            source.write_bytes(VALID_POINTER)
            result = collect_inventory(root)
            self.assertEqual(1, result["pointer_count"])
            self.assertEqual([], result["errors"])
            self.assertEqual("quarantined_only", result["status"])

    def test_pointer_outside_quarantine_fails(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            model = root / "Assets/Resources/Models/model.bytes"
            model.parent.mkdir(parents=True)
            model.write_bytes(VALID_POINTER)
            result = collect_inventory(root)
            self.assertEqual(1, result["pointer_count"])
            self.assertTrue(any("outside the permitted quarantine" in e for e in result["errors"]))

    def test_require_hydrated_rejects_quarantined_pointer(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            source = root / "AssetStaging/SourceAssets/model.glb"
            source.parent.mkdir(parents=True)
            source.write_bytes(VALID_POINTER)
            result = collect_inventory(root, require_hydrated=True)
            self.assertTrue(any("still an LFS pointer" in e for e in result["errors"]))

    def test_hydrated_payload_is_accepted(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            source = root / "AssetStaging/SourceAssets/model.glb"
            source.parent.mkdir(parents=True)
            source.write_bytes(b"glTF" + b"\x00" * 128)
            result = collect_inventory(root, require_hydrated=True)
            self.assertEqual([], result["errors"])
            self.assertEqual(0, result["pointer_count"])


if __name__ == "__main__":
    unittest.main()
