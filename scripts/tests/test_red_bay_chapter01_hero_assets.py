import json
import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
BUILDER = ROOT / "Assets" / "Editor" / "RedBayChapter01HeroAssetBuilder.cs"
MANIFEST = ROOT / "Documentation" / "Production" / "RED_BAY_CHAPTER01_HERO_ASSETS_2026-12-24.json"


class RedBayChapter01HeroAssetTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.builder = BUILDER.read_text(encoding="utf-8")
        cls.manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))

    def test_three_chapter_01_hero_prefabs_are_authored(self):
        for prefab in (
            "DE_RB_HoldingAnnex_PF",
            "DE_RB_RiverCaveMouth_PF",
            "DE_RB_EchoTraceRecorder_PF",
        ):
            self.assertIn(prefab, self.builder)

    def test_custom_mesh_pipeline_replaces_primitive_placeholders(self):
        self.assertIn("CreateMeshAsset", self.builder)
        self.assertIn("BuildArchRingMesh", self.builder)
        self.assertIn("AddTube", self.builder)
        self.assertIn("AddQuad", self.builder)
        self.assertNotIn("GameObject.CreatePrimitive", self.builder)
        self.assertNotIn("PrimitiveType.", self.builder)

    def test_meshes_have_uv_normals_and_tangents(self):
        self.assertIn("mesh.SetUVs(0,uv)", self.builder)
        self.assertIn("mesh.RecalculateNormals()", self.builder)
        self.assertIn("mesh.RecalculateTangents()", self.builder)

    def test_materials_are_urp_lit_with_generated_base_and_normal_maps(self):
        self.assertIn("Universal Render Pipeline/Lit", self.builder)
        self.assertIn("_BaseMap", self.builder)
        self.assertIn("_BumpMap", self.builder)
        self.assertIn("TextureImporterType.NormalMap", self.builder)

    def test_lod_and_collision_are_explicit(self):
        self.assertIn("root.AddComponent<LODGroup>()", self.builder)
        self.assertIn("new LOD(.42f,highRenderers)", self.builder)
        self.assertIn("new LOD(.08f,lowRenderers)", self.builder)
        self.assertIn("go.AddComponent<MeshCollider>()", self.builder)
        self.assertIn("go.AddComponent<BoxCollider>()", self.builder)

    def test_cave_has_walkthrough_mesh_collider_not_blocking_envelope(self):
        cave = self.builder.split("private static void BuildRiverCaveMouth()", 1)[1]
        cave = cave.split("private static Mesh BuildArchRingMesh", 1)[0]
        self.assertIn("BuildArchRingMesh", cave)
        self.assertIn('Materials["Limestone"], true, false', cave)
        self.assertNotIn("root.AddComponent<BoxCollider>", cave)

    def test_asset_locations_match_chapter_01_objectives(self):
        placements = {item["id"]: item["placement"] for item in self.manifest["assets"]}
        self.assertEqual(placements["holding_annex"], {"x": 8, "y": 0, "z": 164})
        self.assertEqual(placements["river_cave_mouth"], {"x": 0, "y": 0, "z": 224})
        self.assertEqual(placements["echo_trace_recorder"], {"x": 2, "y": 0, "z": 176})

    def test_manifest_does_not_claim_baked_or_runtime_ready_assets(self):
        self.assertFalse(self.manifest["builder"]["unity_editor_bake_completed"])
        self.assertFalse(self.manifest["builder"]["runtime_ready"])
        self.assertFalse(self.manifest["source_model_pipeline"]["unity_editor_executed"])
        self.assertFalse(self.manifest["source_model_pipeline"]["prefab_assets_baked"])
        self.assertFalse(self.manifest["source_model_pipeline"]["scene_instances_saved"])
        self.assertEqual(self.manifest["status"], "source_geometry_committed_unity_import_pending")


if __name__ == "__main__":
    unittest.main()
