from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PIPELINE = ROOT / "Assets/Editor/RedBayHeroAssetPipeline.cs"
META = ROOT / "Assets/Editor/RedBayHeroAssetPipeline.cs.meta"
DOC = ROOT / "Documentation/Production/RED_BAY_CASPIAN_HERO_IMPORT_2026-12-23_FA.md"
SOURCE = ROOT / "Assets/ArtSource/RedBay/Generated/DE_RB_CaspianFishingSkiff_Hero_Tripo.glb"

class RedBayHeroAssetPipelineTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.pipeline = PIPELINE.read_text(encoding="utf-8")
        cls.meta = META.read_text(encoding="utf-8")
        cls.doc = DOC.read_text(encoding="utf-8")

    def test_hero_source_and_editor_pipeline_are_staged(self):
        self.assertTrue(PIPELINE.is_file())
        self.assertTrue(META.is_file())
        self.assertTrue(DOC.is_file())
        self.assertTrue(SOURCE.is_file())
        self.assertGreater(SOURCE.stat().st_size, 1_000_000)

    def test_pipeline_prefers_r06_and_keeps_tripo_fallback(self):
        self.assertIn("PreferredR06SourcePath", self.pipeline)
        self.assertIn("LegacyTripoFallbackPath", self.pipeline)
        self.assertIn("DE_RB_CaspianFishingSkiff_Hero.prefab", self.pipeline)
        self.assertIn("AssetDatabase.ImportAsset(activeSourcePath", self.pipeline)
        self.assertIn("AssetDatabase.LoadAssetAtPath<GameObject>(activeSourcePath)", self.pipeline)

    def test_import_audit_checks_geometry_and_materials(self):
        for token in ("MeshFilter", "SkinnedMeshRenderer", "GetIndexCount",
                      "MissingUvMeshes", "MissingNormalMeshes", "renderer.bounds"):
            self.assertIn(token, self.pipeline)

    def test_pipeline_does_not_fabricate_lods_or_collision(self):
        self.assertNotIn("AddComponent<LODGroup>", self.pipeline)
        self.assertNotIn("AddComponent<MeshCollider>", self.pipeline)
        self.assertNotIn("AddComponent<BoxCollider>", self.pipeline)
        self.assertIn("No LODGroup or Collider was fabricated", self.pipeline)

    def test_meta_guid_and_release_boundary_are_explicit(self):
        guids = re.findall(r"^guid: ([0-9a-f]{32})$", self.meta, re.MULTILINE)
        self.assertEqual(1, len(guids))
        self.assertIn("Unity Editor import remains to be verified", self.doc)
        self.assertIn("AAA approval: not granted", self.doc)
        self.assertIn("Android", self.doc)

if __name__ == "__main__":
    unittest.main()
