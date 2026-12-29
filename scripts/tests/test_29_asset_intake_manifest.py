import json
import pathlib
import re
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
MANIFEST_PATH = ROOT / "Documentation" / "Production" / "ASSET_INTAKE_29_SKETCHFAB_2026-12-27.json"


class AssetIntake29ManifestTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manifest = json.loads(MANIFEST_PATH.read_text(encoding="utf-8"))
        cls.assets = cls.manifest["assets"]

    def test_exactly_29_distinct_top_level_source_packages_are_recorded(self):
        names = [item["file"] for item in self.assets]
        self.assertEqual(29, len(names))
        self.assertEqual(29, len(set(names)))

    def test_all_package_sha256_values_are_well_formed_and_unique(self):
        hashes = [item["sha256"] for item in self.assets]
        self.assertTrue(all(re.fullmatch(r"[0-9a-f]{64}", value) for value in hashes))
        self.assertEqual(29, len(set(hashes)))

    def test_manifest_source_bytes_match_verified_intake_inventory_total(self):
        self.assertEqual(
            1_642_106_429,
            sum(item["bytes"] for item in self.assets),
        )

    def test_manifest_preserves_source_only_and_non_promotion_boundary(self):
        self.assertEqual(
            "DESTINATION_LFS_TRANSFER_VERIFIED; 29_OF_29_OBJECTS_HYDRATE_AND_SHA256_MATCH",
            self.manifest["transferStatus"],
        )
        self.assertEqual("AssetStaging/SourceAssets/", self.manifest["sourcePath"])
        self.assertEqual(29, self.manifest["destinationLfsVerification"]["objectsHydrated"])
        self.assertEqual(29, self.manifest["forensicAudit"]["modelPreviewsRendered"])
        self.assertIn("Do not replace", " ".join(self.manifest["globalRules"]))
        self.assertIn(
            "Unity Editor import/compilation",
            " ".join(self.manifest["globalRules"]),
        )

    def test_every_asset_has_a_type_role_technical_and_rights_record(self):
        for item in self.assets:
            with self.subTest(asset=item["file"]):
                self.assertTrue(item.get("category"))
                self.assertTrue(item.get("role"))
                self.assertIsInstance(item.get("technical"), dict)
                self.assertIsInstance(item.get("license"), dict)
                self.assertTrue(item["license"].get("status"))


if __name__ == "__main__":
    unittest.main()
