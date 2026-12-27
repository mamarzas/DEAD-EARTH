import json
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2]
WORLD_BUILDER = ROOT / "Assets" / "Editor" / "RedBayOpenWorldBuilder.cs"
MAP_INTEGRATION = ROOT / "Assets" / "Editor" / "RedBayChapter01MapIntegration.cs"
MISSION_RUNTIME = ROOT / "Assets" / "Scripts" / "World" / "RedBayChapter01MissionHeroAssets.cs"
LANDING_ISLAND = ROOT / "Assets" / "Scripts" / "World" / "LandingIsland.cs"
QUIET_LANDING = ROOT / "Assets" / "Scripts" / "Story" / "QuietLanding.cs"
HERO_BUILDER = ROOT / "Assets" / "Editor" / "RedBayChapter01HeroAssetBuilder.cs"
AUDIT = ROOT / "Assets" / "Editor" / "RedBayOpenWorldAudit.cs"
MISSION_LAYOUTS = ROOT / "Assets" / "Resources" / "Campaign" / "MissionLayouts.json"
WORLD_PROFILES = ROOT / "Assets" / "Resources" / "Campaign" / "MissionWorldProfiles.json"


class RedBayChapter01MapIntegrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.world = WORLD_BUILDER.read_text(encoding="utf-8")
        cls.integration = MAP_INTEGRATION.read_text(encoding="utf-8")
        cls.runtime = MISSION_RUNTIME.read_text(encoding="utf-8")
        cls.landing = LANDING_ISLAND.read_text(encoding="utf-8")
        cls.quiet = QUIET_LANDING.read_text(encoding="utf-8")
        cls.hero = HERO_BUILDER.read_text(encoding="utf-8")
        cls.audit = AUDIT.read_text(encoding="utf-8")
        cls.layouts = json.loads(MISSION_LAYOUTS.read_text(encoding="utf-8"))
        cls.profiles = json.loads(WORLD_PROFILES.read_text(encoding="utf-8"))

    def _layout(self, mission_id):
        return next(x for x in self.layouts["layouts"] if x["missionId"] == mission_id)

    def _profile(self, mission_id):
        return next(x for x in self.profiles["profiles"] if x["missionId"] == mission_id)

    def _target(self, mission_id, objective_id):
        targets = self._layout(mission_id)["data"]["targets"]
        return next(x for x in targets if x["id"] == objective_id)

    def _map_position(self, mission_id, objective_id):
        target = self._target(mission_id, objective_id)
        profile = self._profile(mission_id)
        return (
            target["x"] / 36.0 * profile["widthMeters"],
            target["z"] / 288.0 * profile["lengthMeters"],
        )

    def test_map_builder_installs_hero_assets_before_full_world_navmesh_bake(self):
        install = self.world.index("RedBayChapter01MapIntegration.BuildAndInstall")
        bake = self.world.index("NavMeshData navData = BakeNavMesh")
        self.assertLess(install, bake)
        self.assertIn("root.transform, data, TerrainPoint, terrainNavExclusions", self.world)

    def test_master_map_keeps_authoritative_story_landmarks(self):
        self.assertIn('Id = "DE_RB_HoldingAnnex",\n                X = 8f, Z = 164f', self.integration)
        self.assertIn('Id = "DE_RB_RiverCaveMouth",\n                X = 0f, Z = 224f', self.integration)
        self.assertIn("sampleTerrain(terrainData, 2f, 176f)", self.integration)
        self.assertIn("new TerrainPad(10.25f,164.45f,23f,14f)", self.world)
        self.assertIn("new TerrainPad(0f,224f,24f,18f)", self.world)

    def test_mission_0102_hero_instances_follow_scaled_objective_coordinates(self):
        annex = self._map_position("01-02", "forest.free_eldraski")
        trace = self._map_position("01-02", "forest.trace")
        self.assertAlmostEqual(annex[0], 244.444444, places=5)
        self.assertAlmostEqual(annex[1], 622.743056, places=5)
        self.assertAlmostEqual(trace[0], 0.0, places=6)
        self.assertAlmostEqual(trace[1], 785.069444, places=5)
        self.assertIn('"forest.free_eldraski"', self.runtime)
        self.assertIn('"forest.trace"', self.runtime)
        self.assertIn('case "01-02":', self.runtime)

    def test_mission_0103_cave_follows_the_scaled_cave_objective(self):
        cave = self._map_position("01-03", "escape.cave")
        self.assertAlmostEqual(cave[0], -144.444444, places=5)
        self.assertAlmostEqual(cave[1], 562.5, places=5)
        self.assertIn('"escape.cave"', self.runtime)
        self.assertIn('case "01-03":', self.runtime)

    def test_scaled_mission_assets_are_installed_before_navmesh_build(self):
        install = self.landing.index("RedBayChapter01MissionHeroAssets.Install")
        bake = self.landing.index("NavMeshBuilder.UpdateNavMeshDataAsync")
        self.assertLess(install, bake)
        self.assertIn("CampaignMissionWorldBlockout.Build", self.landing)

    def test_objective_pads_grade_the_actual_mission_terrain(self):
        self.assertIn("MissionPadBlend(x, z, annexPad", self.landing)
        self.assertIn("MissionPadBlend(x, z, tracePad", self.landing)
        self.assertIn("MissionPadBlend(x, z, cavePad", self.landing)
        self.assertIn("Mathf.Lerp((noise - .5f) * 1.4f, 0f, padBlend)", self.landing)

    def test_navmesh_uses_lod0_hero_geometry_and_keeps_cave_floor_walkable(self):
        self.assertIn("CollectNavigationSources", self.runtime)
        self.assertIn("IsLod1", self.runtime)
        self.assertIn("RaisedConcreteFoundation", self.runtime)
        self.assertIn("CageConcretePad", self.runtime)
        self.assertIn("area = walkableFoundation ? 0 : 1", self.runtime)
        self.assertIn("area = walkableFoundation ? 0 : 1", self.integration)
        self.assertIn("ExcludeTerrain = false", self.integration)
        self.assertIn("WalkThroughLimestoneArch", self.hero)

    def test_existing_quiet_landing_owns_trace_tune_reconstruct_and_archive_flow(self):
        self.assertIn('interactedObjectiveId=="forest.trace"', self.quiet)
        self.assertIn("Trace();", self.quiet)
        self.assertIn("void Trace()", self.quiet)
        self.assertIn("void Reconstruct()", self.quiet)
        self.assertIn("Save.TryDiscoverTrace(Clip.TraceId)", self.quiet)
        self.assertIn('Director.DiscoverEvidence(Clip.TraceId)', self.quiet)
        self.assertNotIn("EchoTraceInteractable", self.runtime)
        self.assertNotIn("CompleteObjective(objectiveId)", self.runtime)

    def test_editor_builder_exports_four_offline_runtime_prefabs(self):
        for prefab in (
            "DE_RB_HoldingAnnex_PF",
            "DE_RB_RiverCaveMouth_PF",
            "DE_RB_EchoTraceRecorder_PF",
            "DE_RB_EchoTraceWorkbench_PF",
        ):
            self.assertIn(prefab, self.integration)
        self.assertIn("AssetDatabase.CopyAsset", self.integration)
        self.assertIn("Assets/Resources/Environment/RedBay/HeroPrefabs", self.integration)
        self.assertIn("Resources.Load<GameObject>", self.runtime)

    def test_editor_audit_checks_map_landmarks_and_resource_prefab_exports(self):
        self.assertIn("Chapter 01 hero landmark group", self.audit)
        self.assertIn("Walk-through cave arch", self.audit)
        self.assertIn("Echo Trace recorder physical bounds", self.audit)
        self.assertIn("Echo Trace field workbench", self.audit)
        self.assertIn("Mission runtime hero prefab export", self.audit)

    def test_workbench_and_recorder_are_physically_staged_as_a_single_evidence_station(self):
        self.assertIn("BuildEchoTraceWorkbenchPrefab", self.integration)
        self.assertIn("WeatheredTimber", self.integration)
        self.assertIn("OxideSteel", self.integration)
        self.assertIn("recorderGround + Vector3.up * .84f", self.integration)
        self.assertIn("collider.size = new Vector3(.12f, .235f, .05f)", self.integration)

    def test_chapter01_master_map_uses_authored_lods_and_existing_mesh_assets(self):
        self.assertIn("RedBayChapter01HeroAssetBuilder.BuildAll()", self.integration)
        self.assertIn("PrefabUtility.InstantiatePrefab", self.integration)
        self.assertIn("CollectMeshNavigationSources", self.integration)
        self.assertIn("NavMeshBuildSourceShape.Mesh", self.integration)


if __name__ == "__main__":
    unittest.main()
