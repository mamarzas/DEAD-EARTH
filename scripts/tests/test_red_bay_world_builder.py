import json
import math
import pathlib
import unittest


ROOT = pathlib.Path(__file__).resolve().parents[2]
BUILDER = ROOT / "Assets" / "Editor" / "RedBayOpenWorldBuilder.cs"
LANDING = ROOT / "Assets" / "Scripts" / "World" / "LandingIsland.cs"
NAV_BOOTSTRAP = ROOT / "Assets" / "Scripts" / "World" / "RedBayNavMeshBootstrap.cs"
AUDIT = ROOT / "Assets" / "Editor" / "RedBayOpenWorldAudit.cs"
WATER_SHADER = ROOT / "Assets" / "Resources" / "Shaders" / "RedBayWater.shader"
WEATHER_SCRIPT = ROOT / "Assets" / "Scripts" / "World" / "RedBayWeatherController.cs"


class RedBayWorldBuilderTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.builder = BUILDER.read_text(encoding="utf-8")
        cls.landing = LANDING.read_text(encoding="utf-8")
        cls.nav = NAV_BOOTSTRAP.read_text(encoding="utf-8")
        cls.audit = AUDIT.read_text(encoding="utf-8")
        cls.shader = WATER_SHADER.read_text(encoding="utf-8")
        cls.weather = WEATHER_SCRIPT.read_text(encoding="utf-8")

    def test_tree_prefabs_have_three_distinct_broadleaf_variants(self):
        self.assertIn("CreateTreePrefab(0)", self.builder)
        self.assertIn("CreateTreePrefab(1)", self.builder)
        self.assertIn("CreateTreePrefab(2)", self.builder)
        self.assertIn("prototypeIndex = random.Next(0, prototypes.Length)", self.builder)
        self.assertIn("static void AddPrimitive(", self.builder)

    def test_legacy_01_01_floor_and_terrain_hole_are_retired(self):
        self.assertNotIn("ApplyLegacyCorridorHoles(data);", self.builder)
        self.assertNotIn("data.SetHoles(0, 0, holes);", self.builder)
        self.assertNotIn("FloorLegacy", self.landing)
        self.assertNotIn("RedBayVista.Build", self.landing)
        self.assertNotIn("new Vector3(36,.5f,288)", self.landing)
        self.assertIn("continuous 1 km Terrain", self.landing)

    def test_world_builder_installs_production_realism_and_prop_libraries(self):
        self.assertIn("RedBayRealismAssetBuilder.BuildForOpenWorld(terrain)", self.builder)
        self.assertIn("RedBayPropPackBuilder.BuildAll()", self.builder)
        self.assertIn("InstantiateOpenWorldDetailPass(root.transform)", self.builder)
        self.assertIn("AddWorldArchitecture(root.transform, data, terrainNavExclusions)", self.builder)
        self.assertIn("AddPropPackDressing(root.transform, data)", self.builder)
        self.assertIn("BuildOutpostLOD1(outpost)", self.builder)
        self.assertIn("new LOD(.38f,lod0)", self.builder)
        self.assertIn("new LOD(.08f,new Renderer[] { lodRenderer })", self.builder)
        self.assertIn("silhouette.triangles.Length / 3", self.builder)
        self.assertIn("boxes.Count", self.builder)
        self.assertIn("ArchitecturePlacements", self.builder)
        self.assertIn("PropPlacements", self.builder)

    def test_tree_variants_are_mesh_built_not_primitive_spheres(self):
        start = self.builder.index("static GameObject CreateTreePrefab(int variant)")
        end = self.builder.index("static void AddTerrainDetails", start)
        tree_builder = self.builder[start:end]
        self.assertIn("BuildTreeStructureMesh(variant)", tree_builder)
        self.assertIn("BuildTreeCanopyMesh(variant)", tree_builder)
        self.assertIn("AddTaperedSegment", tree_builder)
        self.assertIn("AddEllipsoid", tree_builder)
        self.assertNotIn("PrimitiveType.Sphere", tree_builder)

    def test_01_01_uses_editor_authored_full_world_navigation(self):
        self.assertIn("usesBakedOpenWorldNavigation", self.landing)
        self.assertIn("openWorldNavigation.Activate()", self.landing)
        self.assertIn("public bool HasNavMeshData", self.nav)
        self.assertIn("public bool IsActive", self.nav)
        self.assertIn("BuildNavigationSource(data, terrainNavExclusions)", self.builder)
        self.assertIn("NavMeshBuilder.BuildNavMeshData", self.builder)

    def test_01_01_exposes_full_world_bounds_without_scaling_legacy_objectives(self):
        self.assertIn("expandedRedBayWorld ? 1024f : 36f", self.landing)
        self.assertIn("expandedRedBayWorld ? 1024f : 288f", self.landing)
        self.assertIn("public Vector3 MapPosition(Vector3 legacyPosition)", self.landing)
        self.assertIn("return scaledMission ? worldProfile.MapPosition(legacyPosition) : legacyPosition;", self.landing)

    def test_outpost_is_authored_once_and_included_in_navmesh(self):
        self.assertIn("AddCommunicationsOutpost(root.transform, data)", self.builder)
        self.assertIn("sources.AddRange(outpostSources)", self.builder)
        self.assertIn("area = walkable ? 0 : 1", self.builder)
        self.assertIn("Red Bay - Abandoned Communications Outpost", self.builder)
        self.assertIn("authoredOutpost", self.landing)
        self.assertIn("ownsIndustrialOutpost", self.landing)

    def test_terrain_uses_diffuse_normal_and_linear_mask_maps(self):
        self.assertIn("diffuseTexture = diffuse", self.builder)
        self.assertIn("normalMapTexture = normal", self.builder)
        self.assertIn("maskMapTexture = mask", self.builder)
        self.assertIn("MakeNormalTile(i)", self.builder)
        self.assertIn("MakeMaskTile(i)", self.builder)
        self.assertIn("importer.sRGBTexture = !normalMap && !linearData", self.builder)

    def test_understory_is_sparse_and_mask_driven(self):
        self.assertIn("AddTerrainDetails(data)", self.builder)
        self.assertIn("DT_Caspian_Grass.png", self.builder)
        self.assertIn("DT_Hyrcanian_Fern.png", self.builder)
        self.assertIn("data.SetDetailLayer(0, 0, 0, grass)", self.builder)
        self.assertIn("data.SetDetailLayer(0, 0, 1, ferns)", self.builder)
        self.assertIn("terrain.detailObjectDistance = 78f", self.builder)

    def test_open_world_route_remains_sculpted_into_terrain(self):
        self.assertRegex(
            self.builder,
            r"routeHeight\s*=\s*Mathf\.Lerp\(2\.35f,\s*30f,\s*Mathf\.InverseLerp\(288f,\s*825f,\s*wz\)\)",
        )
        self.assertIn("Build + Install Red Bay into Chapter 01", self.builder)
        self.assertIn("new Vector2(0f, -15f)", self.builder)

    def test_river_crossing_is_aligned_to_the_authored_landmark(self):
        center_x = 118 + math.sin(455 * 0.008) * 55 + math.sin(455 * 0.021) * 13
        self.assertAlmostEqual(center_x, 90.0, delta=1.0)
        self.assertIn("static void CreateRiver(", self.builder)
        self.assertIn("CreateRiver(root, data, water);", self.builder)

    def test_water_is_vertex_animated_and_avoids_unnecessary_shadows(self):
        self.assertIn('Shader "DeadEarth/RedBay/AnimatedWater"', self.shader)
        self.assertIn("positionWS.y += wave;", self.shader)
        self.assertIn("CreateWaterGrid(root, water", self.builder)
        self.assertIn("renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;", self.builder)

    def test_rain_is_local_to_the_camera_and_particle_count_is_capped(self):
        self.assertIn("main.maxParticles = 560;", self.builder)
        self.assertIn("cachedTarget = Camera.main.transform;", self.weather)
        self.assertIn("rain.transform.position = cachedTarget.position + Vector3.up * rainHeight;", self.weather)
        self.assertIn("RenderSettings.fogDensity = Mathf.Clamp", self.weather)

    def test_production_audit_covers_terrain_and_navigation(self):
        self.assertIn("GetHoles", self.audit)
        self.assertIn("treePrototypes", self.audit)
        self.assertIn("detailPrototypes", self.audit)
        self.assertIn("Full-world baked NavMesh", self.audit)
        self.assertIn("RED_BAY_WORLD_AUDIT.md", self.audit)


    def test_obsolete_small_terrain_builder_is_removed(self):
        legacy_builder = ROOT / "Assets" / "Editor" / "RedBayTerrainBuilder.cs"
        self.assertFalse(legacy_builder.exists())
        self.assertIn(
            'MenuItem("DEAD-EARTH/World/Build + Install Red Bay into Chapter 01")',
            self.builder
        )

    def test_southern_beach_is_connected_to_the_sea_and_starts_above_water(self):
        self.assertIn("float southCoast = 1f - Mathf.SmoothStep(-60f, 55f, wz)", self.builder)
        self.assertIn("new Vector2(0f, -150f)", self.builder)
        self.assertIn("new Vector2(1300f, 180f)", self.builder)
        self.assertIn('Caspian Sea | southern landing shelf', self.builder)
        self.assertIn("Mathf.Lerp(2.35f, 30f", self.builder)
        self.assertIn("float path = Mathf.Max(", self.builder)
        self.assertIn("float w2 = Mathf.Max(forest * .72f, path * .68f)", self.builder)

    def test_relay_hut_is_aligned_to_the_authored_relay_objective(self):
        self.assertIn('id="RelayServiceHut", x=3f, z=73f', self.builder)
        landing_data = json.loads((ROOT / "Assets" / "Resources" / "Landing.json").read_text(encoding="utf-8"))
        relay = next(target for target in landing_data["targets"] if target["id"] == "shore.reach_relay")
        self.assertEqual((relay["x"], relay["z"]), (3, 73))

    def test_player_entry_anchor_is_ground_resolved_before_runtime_spawn(self):
        quiet_landing = (ROOT / "Assets" / "Scripts" / "Story" / "QuietLanding.cs").read_text(encoding="utf-8")
        spawn = "player=Instantiate(ajax,ResolveGroundPosition(new Vector3(0,.02f,0)),Quaternion.identity);"
        self.assertIn(spawn, quiet_landing)

        resolver_start = quiet_landing.index("Vector3 ResolveGroundPosition(Vector3 candidate)")
        resolver_end = quiet_landing.index("void SpawnAdaptiveFieldSupplies()", resolver_start)
        resolver = quiet_landing[resolver_start:resolver_end]
        self.assertIn("Physics.Raycast(candidate + Vector3.up * 3f, Vector3.down", resolver)
        self.assertIn("return ground.point + Vector3.up * .02f;", resolver)
        self.assertIn("const float caveStartHeight = 1.05f;", resolver)
        self.assertIn("const float caveGrade = .021875f;", resolver)

    def test_mission_objective_targets_are_resolved_by_stable_ids(self):
        quiet_landing = (ROOT / "Assets" / "Scripts" / "Story" / "QuietLanding.cs").read_text(encoding="utf-8")
        self.assertIn("Dictionary<string, GameObject> objectiveObjects", quiet_landing)
        self.assertIn("objectiveObjects.Add(p.id, item)", quiet_landing)
        self.assertIn("FindObjectiveObject(Target.id)", quiet_landing)
        self.assertIn("visibleObjectiveIds.Contains(target.id)", quiet_landing)
        self.assertIn("CampaignContent.Missions", quiet_landing)
        self.assertNotRegex(quiet_landing, r"\\bindex\\s*(?:==|>=|<=)")

        spawn_loop_start = quiet_landing.index("foreach (var p in level.targets)")
        spawn_loop = quiet_landing[spawn_loop_start:quiet_landing.index("SpawnFieldMedkitPickup();", spawn_loop_start)]
        spawn_call = spawn_loop.index("island.Models.Spawn(modelKey,transform)")
        for guard in (
            "if (p == null)",
            "if (string.IsNullOrWhiteSpace(p.id))",
            "if (objectiveObjects.ContainsKey(p.id))",
            "if (string.IsNullOrWhiteSpace(p.model))",
        ):
            self.assertLess(spawn_loop.index(guard), spawn_call)
        self.assertIn("if (!item)", spawn_loop)
        self.assertIn("The duplicate model was not spawned.", spawn_loop)

    def test_west_cove_is_reachable_from_the_chapter_route(self):
        self.assertIn("new Vector2(-9f, 91f), new Vector2(-155f, 125f)", self.builder)
        self.assertIn("new Vector2(-155f, 125f), new Vector2(-350f, 150f)", self.builder)

if __name__ == "__main__":
    unittest.main()
