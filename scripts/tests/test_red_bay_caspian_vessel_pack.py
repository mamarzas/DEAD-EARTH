import json
import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
BUILDER = ROOT / "Assets/Editor/RedBayCaspianVesselImporter.cs"
DOC = ROOT / "Documentation/Production/RED_BAY_CASPIAN_VESSEL_PACK_2026-12-23_FA.md"
MANIFEST = ROOT / "Documentation/Production/RED_BAY_CASPIAN_VESSEL_PACK_MANIFEST_2026-12-23.json"

MODULES = [
    "PROP_RB_FishCrate_Stackable_A", "PROP_RB_FishCrate_Stackable_B",
    "PROP_RB_Hemp_Rope_Coil_Heavy", "PROP_RB_Oxide_FuelDrum_200L",
    "PROP_RB_Weathered_Mooring_Buoy", "PROP_RB_Admiralty_Anchor_Heavy",
    "PROP_RB_Lifebuoy_Safety_Ring", "PROP_RB_Trawl_Net_Panel_Modular",
    "MODULE_RB_Marine_Diesel_Detailed_Inline4", "MODULE_RB_Wheelhouse_Helm_Station",
    "PROP_RB_Marine_Searchlight_Deck", "MODULE_RB_Hull_Repair_Plates_And_Scupper_Details",
    "PROP_RB_Transom_Boarding_Ladder",
]


class RedBayCaspianVesselPackTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.builder = BUILDER.read_text(encoding="utf-8")
        cls.doc = DOC.read_text(encoding="utf-8")
        cls.manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))

    def test_importer_is_editor_only_and_has_stable_menus(self):
        self.assertIn("#if UNITY_EDITOR", self.builder)
        self.assertIn("Import Caspian Fishing Vessel GLB...", self.builder)
        self.assertIn("Validate Caspian Vessel Prefabs", self.builder)
        self.assertIn("Rebuild Caspian Vessel Prefabs", self.builder)

    def test_thirteen_named_modules_are_extractable(self):
        self.assertEqual(len(MODULES), 13)
        for module in MODULES:
            self.assertIn('"' + module + '"', self.builder)
            self.assertIn(module, self.manifest["modules"])

    def test_uses_existing_gltfast_import_pipeline(self):
        self.assertIn("AssetDatabase.ImportAsset(SourcePath", self.builder)
        self.assertIn("AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath)", self.builder)
        self.assertIn("com.unity.cloud.gltfast 6.21.0", self.doc)

    def test_outputs_are_saved_as_independent_prefabs(self):
        self.assertIn("PrefabUtility.SaveAsPrefabAsset", self.builder)
        self.assertIn("ModulePrefabPath(moduleName)", self.builder)
        self.assertIn("DE_RB_CaspianFishingSkiff_R02.prefab", self.builder)

    def test_module_pivots_and_bounds_colliders_are_built(self):
        self.assertIn("AddCenteredBoundsCollider(module)", self.builder)
        self.assertIn("root.transform.InverseTransformPoint(worldBounds.center)", self.builder)
        self.assertIn("collider.size = worldBounds.size * 1.02f", self.builder)

    def test_no_fake_lods_or_mission_scene_modifications(self):
        self.assertNotIn("AddComponent<LODGroup>", self.builder)
        self.assertNotIn("EditorSceneManager", self.builder)
        self.assertNotIn("OpenScene", self.builder)
        self.assertNotIn("SaveScene", self.builder)
        self.assertIn("does not open or save mission scenes", self.doc)

    def test_manifest_marks_unity_bake_as_pending(self):
        out = self.manifest["outputs"]
        self.assertFalse(out["glb_checked_into_repository"])
        self.assertFalse(out["unity_prefab_bake_completed"])
        self.assertFalse(out["unity_validation_passed"])
        self.assertFalse(out["runtime_ready"])


if __name__ == "__main__":
    unittest.main()
