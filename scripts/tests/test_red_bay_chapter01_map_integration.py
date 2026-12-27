from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2]
WORLD_BUILDER = ROOT / "Assets" / "Editor" / "RedBayOpenWorldBuilder.cs"
INTEGRATION = ROOT / "Assets" / "Editor" / "RedBayChapter01MapIntegration.cs"
HERO_BUILDER = ROOT / "Assets" / "Editor" / "RedBayChapter01HeroAssetBuilder.cs"
TRACE_RUNTIME = ROOT / "Assets" / "Scripts" / "Story" / "EchoTraceInteractable.cs"
AUDIT = ROOT / "Assets" / "Editor" / "RedBayOpenWorldAudit.cs"


class RedBayChapter01MapIntegrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.world = WORLD_BUILDER.read_text(encoding="utf-8")
        cls.integration = INTEGRATION.read_text(encoding="utf-8")
        cls.hero = HERO_BUILDER.read_text(encoding="utf-8")
        cls.trace = TRACE_RUNTIME.read_text(encoding="utf-8")
        cls.audit = AUDIT.read_text(encoding="utf-8")

    def test_map_builder_installs_hero_assets_before_navmesh_bake(self):
        install = self.world.index("RedBayChapter01MapIntegration.BuildAndInstall")
        bake = self.world.index("NavMeshData navData = BakeNavMesh")
        self.assertLess(install, bake)
        self.assertIn("root.transform, data, TerrainPoint, terrainNavExclusions", self.world)

    def test_exact_canonical_chapter01_landmark_coordinates_are_used(self):
        self.assertIn('Id = "DE_RB_HoldingAnnex",\n                X = 8f, Z = 164f', self.integration)
        self.assertIn('Id = "DE_RB_RiverCaveMouth",\n                X = 0f, Z = 224f', self.integration)
        self.assertIn("sampleTerrain(terrainData, 2f, 176f)", self.integration)
        self.assertIn("new TerrainPad(10.25f,164.45f,23f,14f)", self.world)
        self.assertIn("new TerrainPad(0f,224f,24f,18f)", self.world)

    def test_only_annex_footprint_is_removed_from_terrain_navmesh(self):
        self.assertIn("ExcludeTerrain = true", self.integration)
        self.assertIn("ExcludeTerrain = false", self.integration)
        self.assertIn("terrainExclusions.Add(new Bounds", self.integration)
        self.assertIn("RaisedConcreteFoundation", self.integration)
        self.assertIn("CageConcretePad", self.integration)

    def test_cave_remains_mesh_arch_with_terrain_floor_traversal(self):
        self.assertIn("DE_RB_RiverCaveMouth", self.integration)
        self.assertIn("CollectMeshNavigationSources", self.integration)
        self.assertIn("WalkThroughLimestoneArch", self.hero)
        self.assertNotIn("ExcludeTerrain = true, ExclusionWidth = 24f", self.integration)

    def test_echo_trace_recorder_has_persistent_evidence_and_objective_binding(self):
        self.assertIn('EchoTraceDefinitionId = "echo.redbay.signal-anomaly"', self.integration)
        self.assertIn('objectiveProperty.stringValue = "forest.trace"', self.integration)
        self.assertIn('missionProperty.stringValue = "01-02"', self.integration)
        self.assertIn("requiredMissionId", self.trace)
        self.assertIn("IsAvailableForCurrentMission()", self.trace)
        self.assertIn("CampaignDirector.Instance.CompleteObjective(objectiveId)", self.trace)
        self.assertIn("TryDiscoverTrace(definition.TraceId)", self.trace)

    def test_recorder_is_staged_on_a_physically_collidable_workbench(self):
        self.assertIn("BuildEchoTraceWorkbench", self.integration)
        self.assertIn("WeatheredTimber", self.integration)
        self.assertIn("OxideSteel", self.integration)
        self.assertIn("recorderGround + Vector3.up * .84f", self.integration)

    def test_editor_audit_checks_landmarks_interactions_and_open_cave(self):
        self.assertIn("Chapter 01 hero landmark group", self.audit)
        self.assertIn("Walk-through cave arch", self.audit)
        self.assertIn("Persistent Echo Trace objective binding", self.audit)
        self.assertIn("Echo Trace field workbench", self.audit)

    def test_work_is_editor_time_and_uses_existing_prefabs_with_lods(self):
        self.assertIn("RedBayChapter01HeroAssetBuilder.BuildAll()", self.integration)
        self.assertIn("PrefabUtility.InstantiatePrefab", self.integration)
        self.assertIn("IsLod1", self.integration)
        self.assertIn("NavMeshBuildSourceShape.Mesh", self.integration)


if __name__ == "__main__":
    unittest.main()
