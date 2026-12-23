from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MANIFEST = ROOT / "Documentation/Production/RED_BAY_CASPIAN_HERO_R06_QUALITY_DELIVERY_2026-12-23.json"
DOC = ROOT / "Documentation/Production/RED_BAY_CASPIAN_HERO_R06_QUALITY_DELIVERY_2026-12-23_FA.md"
IMPORTER = ROOT / "Assets/Editor/RedBayHeroAssetPipeline.cs"
EXPECTED_GLB = "Assets/ArtSource/RedBay/Generated/DE_RB_CaspianFishingSkiff_Hero_3DJutsu_R06.glb"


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

    def test_r06_provenance_and_asset_path(self):
        self.assertEqual("DE-RB-VEH-007", self.manifest["asset_id"])
        self.assertEqual(6, self.manifest["source"]["revision"])
        self.assertEqual(EXPECTED_GLB, self.manifest["delivery"]["path"])
        self.assertIn(EXPECTED_GLB, self.importer)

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

    def test_editor_pipeline_targets_r06_and_does_not_fabricate_lod_or_collision(self):
        self.assertIn("Validate Red Bay R06 Hero GLB", self.importer)
        self.assertIn("Create Red Bay R06 Hero Prefab Wrapper", self.importer)
        self.assertIn("No LODGroup or Collider was fabricated", self.importer)

    def test_document_explains_remaining_production_gates(self):
        self.assertIn("LOD1", self.doc)
        self.assertIn("Collider", self.doc)
        self.assertIn("Android", self.doc)
        self.assertIn("photogrammetry", self.doc.lower())


if __name__ == "__main__":
    unittest.main()
