import pathlib
import re
import unittest


ROOT = pathlib.Path(__file__).resolve().parents[2]
BUILDER = ROOT / "Assets" / "Editor" / "RedBayRealismAssetBuilder.cs"
WORLD_BUILDER = ROOT / "Assets" / "Editor" / "RedBayOpenWorldBuilder.cs"


class RedBayRealismUpgradeTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.builder = BUILDER.read_text(encoding="utf-8")
        cls.world_builder = WORLD_BUILDER.read_text(encoding="utf-8")

    def test_eight_story_buildings_are_declared(self):
        expected = {
            "CaspianFisherHouse", "FishingNetShed", "QuarantineCheckpointOffice",
            "RelayServiceHut", "FieldClinic", "ForestRangerShelter",
            "CoastalMaintenanceWarehouse", "WaterPumpHouse",
        }
        for building_id in expected:
            self.assertIn('Id="' + building_id + '"', self.builder)
        self.assertEqual(8, self.builder.count("new BuildingSpec { Id="))

    def test_enterable_buildings_have_walkable_steps_and_no_sealed_foundation(self):
        self.assertIn('AddBox(root,"Entry | lower stone step"', self.builder)
        self.assertIn('AddBox(root,"Entry | upper stone step"', self.builder)
        self.assertIn('new Vector3(s.Width+0.5f,0.34f,s.Depth+0.5f),concrete,false)', self.builder)
        self.assertIn('partName.StartsWith("Entry |"', self.world_builder)

    def test_landmarks_reuse_shared_pbr_surface_library(self):
        self.assertIn('GetSurfaceMaterial("SaltConcrete")', self.world_builder)
        self.assertIn('GetSurfaceMaterial("OxideSteel")', self.world_builder)
        self.assertIn('GetSurfaceMaterial("WeatheredTimber")', self.world_builder)
        self.assertIn('public static Material GetSurfaceMaterial(string id)', self.builder)

    def test_story_buildings_receive_two_level_lod_silhouettes(self):
        self.assertIn("BuildArchitectureLODPass()", self.builder)
        self.assertIn("new LOD(.42f,lod0)", self.builder)
        self.assertIn("new LOD(.08f,lod1)", self.builder)
        self.assertIn('new GameObject("LOD1 | silhouette proxy")', self.builder)
        self.assertIn("DestroyImmediate(collider)", self.builder)

    def test_shared_urp_materials_have_complete_pbr_maps(self):
        self.assertIn('material.SetTexture("_BaseMap", baseMap)', self.builder)
        self.assertIn('material.SetTexture("_BumpMap", normalMap)', self.builder)
        self.assertIn('material.SetTexture("_MetallicGlossMap", maskMap)', self.builder)
        for surface in (
            "SaltPlaster", "WeatheredTimber", "OxideSteel", "SaltConcrete",
            "TerracottaTile", "WetCanvas", "SmokedGlass",
        ):
            self.assertIn('CreateSurface("' + surface + '"', self.builder)
        self.assertIn("TextureSize = 1024", self.builder)
        self.assertIn("_BaseMap", self.builder)
        self.assertIn("_BumpMap", self.builder)
        self.assertIn("_MetallicGlossMap", self.builder)
        self.assertIn("Universal Render Pipeline/Lit", self.builder)

    def test_caspian_and_river_pbr_surfaces_are_bound_to_story_locations(self):
        for surface in ("WetCaspianSilt", "SaltCrustEfflorescence", "RiverBiofilmStone"):
            self.assertIn('CreateSurface("' + surface + '"', self.builder)
            self.assertIn('GetSurfaceMaterial("' + surface + '")', self.world_builder)
        self.assertIn('"Culvert pipe"', self.world_builder)
        self.assertIn('"Broken hull"', self.world_builder)
        self.assertIn('"Wet Hyrcanian Footpath"', self.world_builder)

    def test_detail_pass_has_exactly_500_deterministic_placements(self):
        counts = [int(v) for v in re.findall(r"Count=(\d+)", self.builder)]
        self.assertEqual([110, 90, 150, 65, 85], counts)
        self.assertEqual(500, sum(counts))
        self.assertIn("DetailTarget = 500", self.builder)
        self.assertIn("random=new System.Random(20261223)", self.builder)
        self.assertIn("SectorSize = 24f", self.builder)
        self.assertIn("IsClearDetailPoint(x,z)", self.builder)

    def test_open_world_builder_can_force_refresh_and_install_detail_pass(self):
        self.assertIn("BuildForOpenWorld(Terrain terrain)", self.builder)
        self.assertIn("BuildEnvironmentalDetailPass(terrain, forceDetailRebuild)", self.builder)
        self.assertIn("InstantiateOpenWorldDetailPass(Transform worldRoot)", self.builder)
        self.assertIn("RED BAY | 500-point Environmental Detail Pass", self.builder)
        self.assertIn("AssetDatabase.DeleteAsset(DressingPrefabPath)", self.builder)

    def test_detail_meshes_are_visual_only_and_sector_combined(self):
        start = self.builder.index("private static void BuildEnvironmentalDetailPass")
        end = self.builder.index("private static bool IsClearDetailPoint", start)
        dressing = self.builder[start:end]
        self.assertNotIn("AddComponent<Collider>", dressing)
        self.assertNotIn("MeshCollider", dressing)
        self.assertNotIn("NavMesh", dressing)
        self.assertIn("CombineMeshes", dressing)
        self.assertIn("SetStaticEditorFlags", dressing)

    def test_clearance_is_narrow_and_protects_story_locations(self):
        for marker in (
            "Mathf.Abs(x)<=11.5f && z>=-5.25f && z<=283.25f",
            "118f+Mathf.Sin(z*0.008f)*55f+Mathf.Sin(z*0.021f)*13f",
            "new Vector2(-350f,150f)",
            "new Vector2(365f,825f)",
            "new Vector2(90f,455f)",
            "new Vector2(285f,670f)",
            "new Vector2(-10f,130f)",
            "new Vector2(42f,310f)",
            "new Vector2(405f,850f)",
            "LoadMissionClearancePoints()",
            "Assets/Resources/Landing.json",
            "MissionClearancePoints",
        ):
            self.assertIn(marker, self.builder)

    def test_vfx_bank_is_small_bounded_and_explicit(self):
        expected = {
            "RainPuddleImpact", "ShallowWaterSplash", "MudFootstepPuff",
            "WetLeafGust", "CoastalDustPuff", "ConcreteImpactDust",
            "MetalImpactSparks", "RelayElectricalArc", "GeneratorSteamLeak",
            "SignalFlareSmoke", "WreckDistantSmoke",
        }
        declared = set(re.findall(r'Id="([A-Za-z]+)"', self.builder))
        self.assertTrue(expected.issubset(declared))
        self.assertIn("main.maxParticles=spec.MaxParticles", self.builder)
        self.assertIn("MaxParticles=160", self.builder)
        self.assertIn("main.playOnAwake=false", self.builder)


if __name__ == "__main__":
    unittest.main()
