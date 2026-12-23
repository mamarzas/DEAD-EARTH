from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BUILDER = ROOT / "Assets/Editor/RedBayCaspianVesselPackInstaller.cs"
META = ROOT / "Assets/Editor/RedBayCaspianVesselPackInstaller.cs.meta"
DOC = ROOT / "Documentation/Production/RED_BAY_CASPIAN_VESSEL_ASSET_PACK_2026-12-23_FA.md"
MANIFEST = ROOT / "Documentation/Production/RED_BAY_CASPIAN_VESSEL_ASSET_PACK_2026-12-23.json"

EXPECTED_ROOTS = {
    "MODULE_RB_Hull_Repair_Plates_And_Scupper_Details",
    "MODULE_RB_Marine_Diesel_Detailed_Inline4",
    "MODULE_RB_Wheelhouse_Helm_Station",
    "PROP_RB_Admiralty_Anchor_Heavy",
    "PROP_RB_FishCrate_Stackable_A",
    "PROP_RB_FishCrate_Stackable_B",
    "PROP_RB_Hemp_Rope_Coil_Heavy",
    "PROP_RB_Lifebuoy_Safety_Ring",
    "PROP_RB_Marine_Searchlight_Deck",
    "PROP_RB_Oxide_FuelDrum_200L",
    "PROP_RB_Transom_Boarding_Ladder",
    "PROP_RB_Trawl_Net_Panel_Modular",
    "PROP_RB_Weathered_Mooring_Buoy",
}


class RedBayCaspianVesselPackTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.builder = BUILDER.read_text(encoding="utf-8")
        cls.manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
        cls.docs = DOC.read_text(encoding="utf-8")

    def test_delivery_sources_and_meta_exist(self):
        self.assertTrue(META.is_file())
        self.assertTrue(DOC.is_file())

    def test_unity_meta_guid_is_32_hex_and_unique_form(self):
        meta = META.read_text(encoding="utf-8")
        match = re.search(r"^guid: ([0-9a-f]{32})$", meta, re.M)
        self.assertIsNotNone(match)

    def test_source_import_is_explicit_and_non_destructive(self):
        self.assertIn("Import Caspian Vessel GLB Source", self.builder)
        self.assertIn("EditorUtility.OpenFilePanel", self.builder)
        self.assertIn("File.Copy(from, to", self.builder)
        self.assertIn("Source exists", self.builder)
        self.assertIn("AssetDatabase.ImportAsset", self.builder)

    def test_prefab_builder_separates_modules_and_props(self):
        self.assertIn('StartsWith("MODULE_RB_"', self.builder)
        self.assertIn('StartsWith("PROP_RB_"', self.builder)
        self.assertIn("PrefabUtility.SaveAsPrefabAsset", self.builder)
        self.assertIn("Build Caspian Vessel Prefab Library", self.builder)

    def test_envelope_colliders_are_limited_to_standalone_props(self):
        self.assertIn("if (prop && clone.GetComponentsInChildren<Collider>(true).Length==0)", self.builder)
        self.assertIn("AddEnvelope(stage)", self.builder)
        self.assertIn("structural modules intentionally remain visual-only", self.builder)

    def test_existing_prefabs_are_preserved(self):
        self.assertIn("AssetDatabase.LoadAssetAtPath<GameObject>(path) != null", self.builder)
        self.assertIn("preserved++", self.builder)

    def test_scene_and_gameplay_data_are_not_touched(self):
        self.assertNotIn("EditorSceneManager", self.builder)
        self.assertNotIn("OpenScene(", self.builder)
        self.assertNotIn("SaveScene(", self.builder)
        self.assertNotIn("SceneManager", self.builder)
        self.assertIn("No mission scenes, gameplay", self.builder)

    def test_lod_is_not_fabricated_and_report_marks_pending(self):
        self.assertIn('"lods_generated": false', self.builder)
        self.assertFalse(self.manifest["unity_integration"]["lod_generated"])
        self.assertFalse(self.manifest["unity_integration"]["runtime_ready"])

    def test_manifest_tracks_all_thirteen_modular_roots(self):
        roots = {item["name"] for item in self.manifest["modular_roots"]}
        self.assertEqual(EXPECTED_ROOTS, roots)
        self.assertEqual(13, self.manifest["reported_counts"]["modular_roots"])

    def test_no_gameplay_changes_claimed(self):
        self.assertFalse(self.manifest["gameplay_changes"])
        self.assertIn("هیچ Mission", self.docs)


if __name__ == "__main__":
    unittest.main()
