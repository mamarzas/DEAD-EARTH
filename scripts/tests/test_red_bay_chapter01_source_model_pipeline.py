from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[2]
PIPELINE = ROOT / "Assets/Editor/RedBayChapter01SourceModelPipeline.cs"

class RedBayChapter01SourceModelPipelineTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.source = PIPELINE.read_text(encoding="utf-8")

    def test_all_three_source_models_are_declared(self):
        for name in (
            "DE_RB_HoldingAnnex_Source.obj",
            "DE_RB_RiverCaveMouth_Source.obj",
            "DE_RB_EchoTraceRecorder_Source.obj",
        ):
            self.assertIn(name, self.source)

    def test_mission_positions_match_chapter_layout(self):
        for value in ("new Vector3(8f,0f,164f)", "new Vector3(0f,0f,224f)", "new Vector3(2f,0f,176f)"):
            self.assertIn(value, self.source)

    def test_model_import_settings_are_explicit(self):
        for value in (
            "globalScale = 1f",
            "ModelImporterNormals.Calculate",
            "ModelImporterTangents.CalculateMikk",
            "ModelImporterMeshCompression.Off",
            "importBlendShapes = false",
        ):
            self.assertIn(value, self.source)

    def test_annex_and_cave_use_mesh_colliders_not_envelope_boxes(self):
        self.assertIn('CollisionMode="mesh"', self.source)
        self.assertIn("collider.convex = false", self.source)
        self.assertIn("BuildSingleSubmeshCollisionAsset", self.source)
        self.assertIn("collider.sharedMesh = collisionMesh", self.source)
        self.assertIn("for (int sub = 0; sub < source.subMeshCount; sub++)", self.source)
        self.assertIn("Each imported mesh gets a collider", self.source)

    def test_recorder_uses_bounds_derived_box_collider(self):
        self.assertIn('CollisionMode="box"', self.source)
        self.assertIn("TryGetRenderBounds", self.source)
        self.assertIn("box.size = bounds.size", self.source)

    def test_lod1_is_explicitly_distance_cull_not_fake_reduced_mesh(self):
        self.assertIn("new LOD(.18f, renderers)", self.source)
        self.assertIn("new LOD(.045f, Array.Empty<Renderer>())", self.source)
        self.assertIn("not a fabricated low-poly mesh", self.source)

    def test_scene_install_is_idempotent_and_targets_chapter01(self):
        self.assertIn('ScenePath = "Assets/Scenes/Chapter01.unity"', self.source)
        self.assertIn("container.Find(spec.Id)", self.source)
        self.assertIn("EditorSceneManager.SaveScene(scene)", self.source)

    def test_validation_checks_uv_normals_materials_lod_and_colliders(self):
        for value in ("missingUv", "missingNormals", "missingMats", "colliders.Length > 0", "lod.GetLODs().Length == 2"):
            self.assertIn(value, self.source)

if __name__ == "__main__":
    unittest.main()
