import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Assets/Editor/RedBayCaspianTrawlerAssetPackBuilder.cs"
MANIFEST = ROOT / "Documentation/Production/RED_BAY_CASPIAN_TRAWLER_MULTI_ASSET_PACK_2026-12-23.json"
DOC = ROOT / "Documentation/Production/RED_BAY_CASPIAN_TRAWLER_MULTI_ASSET_PACK_2026-12-23_FA.md"
META = ROOT / "Assets/Editor/RedBayCaspianTrawlerAssetPackBuilder.cs.meta"


class RedBayCaspianTrawlerAssetPackTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.source = SOURCE.read_text(encoding="utf-8")
        cls.manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
        cls.doc = DOC.read_text(encoding="utf-8")

    def test_editor_only_builder_and_expected_menus(self):
        self.assertTrue(self.source.lstrip().startswith("#if UNITY_EDITOR"))
        self.assertIn("#endif", self.source)
        self.assertIn("Build Caspian Trawler Asset Pack", self.source)
        self.assertIn("Validate Caspian Trawler Asset Pack", self.source)

    def test_source_glb_path_matches_manifest(self):
        expected = self.manifest["target_unity"]["source_glb_path"]
        self.assertIn(expected, self.source)
        self.assertIn("com.unity.cloud.gltfast 6.21.0", self.doc)

    def test_sixteen_prefab_families_are_declared(self):
        self.assertEqual(16, len(self.manifest["asset_families"]))
        ids = re.findall(r'Id\s*=\s*"([A-Za-z0-9]+)"', self.source)
        self.assertEqual(16, len(ids))
        self.assertEqual(set(ids), set(self.manifest["asset_families"]))

    def test_family_prefix_contracts_exist(self):
        required = [
            "RB_HERO_", "RB_ENGINE_M650_", "RB_PROP_CaspianFishCrate_A_",
            "RB_PROP_CaspianFishCrate_B_", "RB_PROP_OxideFuelDrum_",
            "RB_PROP_WeatheredBuoy_", "RB_PROP_LifeRing_", "RB_PROP_FenderTire_",
            "RB_NET_", "RB_PROP_HempRopeCoil_", "RB_PROP_Anchor_",
            "RB_PROP_Console_", "RB_PROP_SortingTable_", "RB_PROP_CrabPot_",
            "RB_PROP_ToolChest_", "RB_PROP_WorkLamp_"
        ]
        for prefix in required:
            with self.subTest(prefix=prefix):
                self.assertIn(prefix, self.source)

    def test_mobile_mesh_consolidation_is_chunked_and_keeps_lods(self):
        self.assertIn("CombineStaticMeshes(root, spec.Id)", self.source)
        self.assertIn("maxVerticesPerChunk = 40000", self.source)
        self.assertIn("IndexFormat.UInt16", self.source)
        self.assertIn('Contains("_LOD0")', self.source)
        self.assertIn('Contains("_LOD1")', self.source)
        self.assertIn('Contains("_LOD2")', self.source)
        self.assertIn('"RB04_"', self.source)
        self.assertIn('r.name.StartsWith("COMBINED_"', self.source)

    def test_hero_lod_group_and_colliders_are_structurally_built(self):
        self.assertIn("ConfigureHeroLods", self.source)
        self.assertIn("new LOD(0.62f, lod0)", self.source)
        self.assertIn("new LOD(0.25f, lod1)", self.source)
        self.assertIn("MeshCollider", self.source)
        self.assertIn("BoxCollider", self.source)

    def test_wheelhouse_collider_uses_already_recentered_bounds(self):
        self.assertIn("cabinCollider.center = root.transform.InverseTransformPoint(b.center);", self.source)
        self.assertNotIn("InverseTransformPoint(b.center) - pivotOffset", self.source)

    def test_authored_collision_proxies_are_imported_per_asset(self):
        self.assertIn("AddCollisionProxies(sourceRoot, root, spec, rootWorldToLocal)", self.source)
        for proxy in [
            "RB_COL_Trawler_Deck", "RB_COL_Trawler_Wheelhouse",
            "RB_COL_MarineDiesel_M650", "RB_COL_CaspianFishCrate_A",
            "RB_COL_CaspianFishCrate_B", "RB_COL_OxideFuelDrum",
            "RB_COL_StocklessAnchor", "RB_COL_MarineSteeringConsole",
            "RB_COL_FishSortingTable", "RB_COL_CaspianCrabPot",
            "RB_COL_SalvageToolChest", "RB_COL_MarineWorkLamp",
        ]:
            with self.subTest(proxy=proxy):
                self.assertIn(proxy, self.source)
        self.assertIn("triangleCount <= 255", self.source)
        self.assertIn("root.GetComponentsInChildren<Collider>(true).Length > 0", self.source)

    def test_bounds_transform_all_eight_aabb_corners(self):
        self.assertIn("for (int x = -1; x <= 1; x += 2)", self.source)
        self.assertIn("for (int y = -1; y <= 1; y += 2)", self.source)
        self.assertIn("for (int z = -1; z <= 1; z += 2)", self.source)
        self.assertIn("root.InverseTransformPoint(corner)", self.source)

    def test_no_gameplay_or_mission_scene_mutation_apis(self):
        forbidden = [
            "EditorSceneManager.OpenScene", "EditorSceneManager.SaveScene",
            "EditorBuildSettings.scenes", "SceneManager.LoadScene",
            "NavMeshBuilder", "PlayerPrefs", "Resources.Load"
        ]
        for token in forbidden:
            with self.subTest(token=token):
                self.assertNotIn(token, self.source)

    def test_builder_is_non_destructive_for_existing_prefabs(self):
        self.assertIn("PRESERVED |", self.source)
        self.assertIn("preserved++", self.source)
        self.assertIn("AssetDatabase.LoadAssetAtPath<GameObject>(path)", self.source)
        self.assertIn("continue;", self.source)

    def test_manifest_truthfully_marks_unfinished_binary_and_unity_steps(self):
        target = self.manifest["target_unity"]
        self.assertFalse(self.manifest["source_export"]["glb"]["committed_to_repository"])
        self.assertFalse(target["unity_import_bake_completed"])
        self.assertFalse(target["prefabs_generated"])
        self.assertFalse(target["runtime_ready"])
        self.assertFalse(target["android_profile_completed"])

    def test_documentation_states_quality_and_validation_boundary(self):
        for phrase in [
            "photogrammetry", "Unity Editor bake", "هیچ Scene مأموریت",
            "16 Prefab هدف", "4.25 MB"
        ]:
            with self.subTest(phrase=phrase):
                self.assertIn(phrase, self.doc)

    def test_editor_meta_guid_is_well_formed(self):
        meta = META.read_text(encoding="utf-8")
        match = re.search(r"^guid:\s*([0-9a-f]{32})$", meta, re.MULTILINE)
        self.assertIsNotNone(match)
        self.assertEqual(32, len(match.group(1)))


if __name__ == "__main__":
    unittest.main()
