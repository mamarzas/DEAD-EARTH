from __future__ import annotations

import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORKFLOW = ROOT / ".github/workflows/vendor-redbay-hero-asset.yml"
PIPELINE = ROOT / "Assets/Editor/RedBayHeroAssetPipeline.cs"
META = ROOT / "Assets/Editor/RedBayHeroAssetPipeline.cs.meta"
DOC = ROOT / "Documentation/Production/RED_BAY_CASPIAN_HERO_IMPORT_2026-12-23_FA.md"

SOURCE_PATH = "Assets/ArtSource/RedBay/Generated/DE_RB_CaspianFishingSkiff_Hero_Tripo.glb"
PREFAB_PATH = "Assets/Generated/RedBayHero/Prefabs/DE_RB_CaspianFishingSkiff_Hero.prefab"


class RedBayHeroAssetPipelineTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.workflow = WORKFLOW.read_text(encoding="utf-8")
        cls.pipeline = PIPELINE.read_text(encoding="utf-8")
        cls.meta = META.read_text(encoding="utf-8")
        cls.doc = DOC.read_text(encoding="utf-8")

    def test_delivery_sources_exist(self):
        self.assertTrue(WORKFLOW.is_file())
        self.assertTrue(PIPELINE.is_file())
        self.assertTrue(META.is_file())
        self.assertTrue(DOC.is_file())

    def test_vendor_workflow_is_branch_scoped_and_manual_after_merge(self):
        self.assertIn("workflow_dispatch:", self.workflow)
        self.assertIn("production/red-bay-prop-pack-2026-12-23", self.workflow)
        self.assertIn("- main", self.workflow)
        self.assertIn("contents: write", self.workflow)
        self.assertIn("curl --fail --location --retry 3", self.workflow)

    def test_vendor_workflow_validates_glb_v2_and_records_provenance(self):
        for token in (
            'magic != b"glTF"',
            "version != 2",
            "declared_length != len(data)",
            "0x4E4F534A",
            'asset", {}).get("version") != "2.0"',
            "hashlib.sha256(data).hexdigest()",
            "estimated_triangles",
            "generation_job_id",
        ):
            self.assertIn(token, self.workflow)

    def test_source_is_outside_resources_and_has_fixed_destination(self):
        self.assertIn(SOURCE_PATH, self.workflow)
        self.assertIn("Assets/ArtSource/RedBay/Generated/", self.doc)
        self.assertNotIn("Assets/Resources/RedBay", self.workflow)

    def test_editor_pipeline_uses_gltfast_imported_gameobject(self):
        self.assertIn("AssetDatabase.ImportAsset(SourcePath", self.pipeline)
        self.assertIn("AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath)", self.pipeline)
        self.assertIn("AssetDatabase.LoadAllAssetsAtPath(SourcePath)", self.pipeline)

    def test_mesh_audit_covers_topology_surface_and_bounds(self):
        for token in (
            "MeshFilter",
            "SkinnedMeshRenderer",
            "GetIndexCount",
            "MissingUvMeshes",
            "MissingNormalMeshes",
            "GetTexturePropertyNames",
            "renderer.bounds",
        ):
            self.assertIn(token, self.pipeline)

    def test_wrapper_is_non_destructive_and_preserves_import_transform(self):
        self.assertIn("DE_RB_CaspianFishingSkiff_Hero.prefab", self.pipeline)
        self.assertIn("if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)", self.pipeline)
        self.assertIn("artSource.transform.SetParent(wrapper.transform, true)", self.pipeline)
        self.assertIn("PrefabUtility.SaveAsPrefabAsset(wrapper, PrefabPath)", self.pipeline)

    def test_pipeline_does_not_fake_lods_or_collision(self):
        self.assertNotIn("AddComponent<LODGroup>", self.pipeline)
        self.assertNotIn("AddComponent<MeshCollider>", self.pipeline)
        self.assertNotIn("AddComponent<BoxCollider>", self.pipeline)
        self.assertIn("No LODGroup or Collider was fabricated", self.pipeline)

    def test_meta_guid_is_valid_and_document_marks_unverified_gates(self):
        guids = re.findall(r"^guid: ([0-9a-f]{32})$", self.meta, re.MULTILINE)
        self.assertEqual(1, len(guids))
        self.assertIn("Unity Editor import remains to be verified", self.doc)
        self.assertIn("AAA approval: not granted", self.doc)
        self.assertIn("Android", self.doc)


if __name__ == "__main__":
    unittest.main()
