from __future__ import annotations

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MANIFEST = ROOT / "Documentation/Production/RED_BAY_CASPIAN_HERO_R06_QUALITY_DELIVERY_2026-12-23.json"
DOC = ROOT / "Documentation/Production/RED_BAY_CASPIAN_HERO_R06_QUALITY_DELIVERY_2026-12-23_FA.md"
IMPORTER = ROOT / "Assets/Editor/RedBayHeroAssetPipeline.cs"
EXPECTED_R06 = "Assets/ArtSource/RedBay/Generated/DE_RB_CaspianFishingSkiff_Hero_3DJutsu_R06.glb"
LEGACY_TRIPO = "Assets/ArtSource/RedBay/Generated/DE_RB_CaspianFishingSkiff_Hero_Tripo.glb"


class RedBayCaspianR06Tests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
        cls.doc = DOC.read_text(encoding="utf-8")
        cls.importer = IMPORTER.read_text(encoding="utf-8")

    def test_delivery_sources_exist(self):
        self.assertTrue(MANIFEST.is_file())
        self.assertTrue(DOC.is_file())
        self.assertTrue(IMPORTER.is_file())

    def test_r06_provenance_and_pending_repository_transfer_are_explicit(self):
        self.assertEqual("DE-RB-VEH-007", self.manifest["asset_id"])
        self.assertEqual(6, self.manifest["source"]["revision"])
        self.assertEqual(EXPECTED_R06, self.manifest["delivery"]["intended_repository_path"])
        self.assertEqual("pending_manual_binary_transfer", self.manifest["delivery"]["repository_status"])
        self.assertIsNone(self.manifest["delivery"]["sha256"])
        self.assertEqual("not_yet_downloaded_and_validated_in_repository",
                         self.manifest["geometry"]["glb_validation"]["state"])

    def test_mesh_quality_audit_is_recorded(self):
        geo = self.manifest["geometry"]["blender_audit"]
        self.assertEqual(22, geo["mesh_objects"])
        self.assertEqual(19, geo["static_merged_lod0_modules"])
        self.assertGreaterEqual(geo["triangles"], 200000)
        self.assertEqual(0, geo["uv_missing_meshes"])
        self.assertEqual(0, geo["material_missing_meshes"])

    def test_pbr_texture_coverage_is_explicit(self):
        pbr = self.manifest["pbr"]
        self.assertEqual(12, pbr["material_families"])
        self.assertEqual(36, pbr["packed_images"])
        self.assertEqual({"baseColor", "roughness", "tangentNormal"}, set(pbr["channels"]))
        self.assertEqual(512, pbr["resolution_px"]["min"])
        self.assertEqual(1024, pbr["resolution_px"]["max"])

    def test_runtime_gates_are_not_falsely_marked_complete(self):
        unity = self.manifest["unity"]
        self.assertFalse(unity["source_import_verified"])
        self.assertFalse(unity["prefab_bake_verified"])
        self.assertFalse(unity["lod1_baked"])
        self.assertFalse(unity["lod2_baked"])
        self.assertFalse(unity["lodgroup_created"])
        self.assertFalse(unity["collision_baked"])
        self.assertFalse(unity["android_device_profiled"])
        self.assertFalse(self.manifest["release_boundary"]["runtime_ready"])

    def test_editor_pipeline_prefers_r06_and_has_safe_legacy_fallback(self):
        pipeline = self.manifest["unity"]["import_pipeline"]
        self.assertEqual(EXPECTED_R06, pipeline["preferred_source"])
        self.assertEqual(LEGACY_TRIPO, pipeline["legacy_fallback"])
        self.assertIn("PreferredR06SourcePath", self.importer)
        self.assertIn("LegacyTripoFallbackPath", self.importer)
        self.assertIn("LoadAllAssetsAtPath(activeSourcePath)", self.importer)
        self.assertNotIn("LoadAllAssetsAtPath(SourcePath)", self.importer)
        self.assertIn("No LODGroup or Collider was fabricated", self.importer)

    def test_document_explains_remaining_production_gates(self):
        self.assertIn("LOD1", self.doc)
        self.assertIn("Collider", self.doc)
        self.assertIn("Android", self.doc)
        self.assertIn("هنوز به GitHub منتقل نشده", self.doc)


if __name__ == "__main__":
    unittest.main()
