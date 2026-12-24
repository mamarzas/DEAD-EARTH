from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BUILDER = ROOT / "Assets/Editor/CaspianVesselAssetPackBuilder.cs"
DOC = ROOT / "Documentation/Production/CASPIAN_VESSEL_ASSET_FAMILY_2026-12-23_FA.md"
MANIFEST = ROOT / "Documentation/Production/CASPIAN_VESSEL_ASSET_FAMILY_MANIFEST_2026-12-23.json"

EXPECTED_PROPS = {
    "MarineDieselEngine", "DeckWinchAssembly", "NetDrumFrame", "CaspianFishCrate",
    "WeatheredMooringBuoy", "HempRopeCoil", "CaspianAnchorAndChain", "OxideFuelDrum",
    "TornFishingNetSection", "DeckLadder", "MooringCleat", "DeckHatch",
    "RubberHullFender", "MarineLantern", "WovenFishBasket", "WreckedHullPlateSet",
    "DeckSeat", "CaspianNetFloatBundle",
}


class CaspianVesselAssetFamilyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.builder = BUILDER.read_text(encoding="utf-8")
        cls.manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))

    def test_delivery_sources_exist(self):
        self.assertTrue(DOC.is_file())
        self.assertEqual(18, len(self.manifest["props"]))

    def test_exact_18_modular_source_roots_are_declared(self):
        declared = set(re.findall(r'"ASSET_PROP_([A-Za-z0-9]+)"', self.builder))
        self.assertEqual(EXPECTED_PROPS, declared)

    def test_hero_source_and_glb_path_are_explicit(self):
        self.assertIn("ASSET_CaspianFishingVesselWreck", self.builder)
        self.assertIn("Assets/ArtSource/RedBay/CaspianFishingVesselAssetFamily.glb", self.builder)
        self.assertIn("AssetDatabase.LoadAssetAtPath<GameObject>", self.builder)
        self.assertIn("AssetDatabase.ImportAsset", self.builder)

    def test_prefab_extraction_is_idempotent_and_confirms_overwrite(self):
        self.assertIn("FindExistingOutputs()", self.builder)
        self.assertIn("EditorUtility.DisplayDialog", self.builder)
        self.assertIn("PrefabUtility.SaveAsPrefabAsset", self.builder)

    def test_hero_and_prop_colliders_are_structural_not_scene_logic(self):
        self.assertIn("AddHeroHullCollider", self.builder)
        self.assertIn("MeshCollider", self.builder)
        self.assertIn("AddBoundsCollider", self.builder)
        self.assertIn("BoxCollider", self.builder)

    def test_uv_material_and_geometry_validation_exists(self):
        self.assertIn("filter.sharedMesh.uv", self.builder)
        self.assertIn("renderer.sharedMaterials", self.builder)
        self.assertIn("private static void ValidatePrefab", self.builder)
        self.assertIn("Validate Caspian Vessel Asset Family", self.builder)

    def test_builder_does_not_open_or_save_gameplay_scenes(self):
        forbidden = (
            "EditorSceneManager", "OpenScene(", "SaveScene(",
            "Assets/Scenes/", "Landing.json", "NavMesh",
        )
        for token in forbidden:
            self.assertNotIn(token, self.builder)

    def test_source_and_runtime_limitations_are_not_overclaimed(self):
        self.assertFalse(self.manifest["delivery"]["unity_editor_bake_completed"])
        self.assertFalse(self.manifest["delivery"]["runtime_ready"])
        self.assertFalse(self.manifest["delivery"]["lod_authoring_complete"])
        self.assertFalse(self.manifest["authoring_project"]["glb_binary_in_repository"])
        self.assertFalse(self.manifest["gameplay_scene_changes"])


if __name__ == "__main__":
    unittest.main()
