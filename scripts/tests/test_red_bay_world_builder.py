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

    def test_understory_ecology_fills_forest_floor_without_spreading_reeds(self):
        self.assertIn('float forestX = Mathf.SmoothStep(-55f, 35f, wx)', self.builder)
        self.assertIn('float forestZ = Mathf.SmoothStep(45f, 115f, wz)', self.builder)
        self.assertIn('float forestFloor = forest * slopeMask * (1f - route)', self.builder)
        self.assertIn('float grassDensity = 3.0f * forestFloor * macroPatch', self.builder)
        self.assertIn('float fernMoisture = .16f + .84f * riparianMask', self.builder)
        self.assertIn('float riverBankMask = wz >= 292f', self.builder)
        self.assertIn('float wetlandBankMask = Mathf.SmoothStep(38f, 46f, riverDistance)', self.builder)
        self.assertIn('float floodplainZ = Mathf.SmoothStep(315f, 355f, wz)', self.builder)
        self.assertIn('crossingClearance', self.builder)
        self.assertIn('pumpHouseClearance', self.builder)
        self.assertIn('DT_Caspian_River_Reed.png', self.builder)
        self.assertIn('DT_Floodplain_Sedge.png', self.builder)
        self.assertIn('data.SetDetailLayer(0, 0, 3, sedges)', self.builder)
        self.assertNotIn('forest * slopeMask * riverMask', self.builder)

        def smoothstep(edge0, edge1, value):
            t = max(0.0, min(1.0, (value - edge0) / (edge1 - edge0)))
            return t * t * (3.0 - 2.0 * t)

        def sample(wx, wz, slope, river_distance, route=0.0,
                   macro_patch=0.70, local_patch=0.80,
                   crossing_distance=100.0, pump_distance=100.0):
            forest_x = smoothstep(-55.0, 35.0, wx) * (1.0 - smoothstep(395.0, 465.0, wx))
            forest_z = smoothstep(45.0, 115.0, wz) * (1.0 - smoothstep(850.0, 950.0, wz))
            forest = forest_x * forest_z
            slope_mask = 1.0 - smoothstep(26.0, 42.0, slope)
            floor_mask = forest * slope_mask * (1.0 - route)
            riparian = 1.0 - smoothstep(14.0, 86.0, river_distance) if wz >= 292.0 else 0.0
            reed_bank = (
                smoothstep(9.0, 18.0, river_distance)
                * (1.0 - smoothstep(24.0, 38.0, river_distance))
                if wz >= 292.0 else 0.0
            )
            grass = round(3.0 * floor_mask * macro_patch * (1.0 - riparian * 0.18))
            fern = round(2.6 * floor_mask * (0.16 + 0.84 * riparian) * (0.35 + 0.65 * local_patch))
            reed = round(2.2 * floor_mask * reed_bank * (0.25 + 0.75 * local_patch))

            floodplain_z = smoothstep(315.0, 355.0, wz) * (1.0 - smoothstep(590.0, 650.0, wz))
            wetland_slope = 1.0 - smoothstep(18.0, 30.0, slope)
            wetland_bank = (
                smoothstep(38.0, 46.0, river_distance)
                * (1.0 - smoothstep(56.0, 76.0, river_distance))
            )
            crossing_clearance = smoothstep(9.0, 18.0, crossing_distance)
            pump_clearance = smoothstep(8.0, 15.0, pump_distance)
            wetland_floor = (
                forest_x * floodplain_z * wetland_slope * wetland_bank
                * (1.0 - route) * min(crossing_clearance, pump_clearance)
            )
            sedge = round(2.0 * wetland_floor * (0.40 + 0.60 * local_patch))
            return grass, fern, reed, sedge

        far_from_river = sample(120.0, 500.0, 12.0, 120.0)
        on_near_bank = sample(120.0, 500.0, 12.0, 15.0)
        on_outer_wet_bank = sample(120.0, 500.0, 12.0, 45.0)
        outside_floodplain = sample(120.0, 200.0, 12.0, 45.0)
        active_channel = sample(120.0, 500.0, 12.0, 5.0)
        on_steep_slope = sample(120.0, 500.0, 48.0, 45.0)
        on_route = sample(120.0, 500.0, 12.0, 45.0, route=1.0)
        crossing_clear = sample(120.0, 500.0, 12.0, 45.0, crossing_distance=7.0)
        pump_clear = sample(120.0, 500.0, 12.0, 45.0, pump_distance=6.0)

        self.assertGreater(far_from_river[0], 0, "Forest-floor grass must exist away from streams.")
        self.assertGreater(on_near_bank[2], 0, "Near-channel reeds must occupy only the shallow bank.")
        self.assertEqual(0, on_near_bank[3], "Sedge starts on the higher outer bank, not the channel edge.")
        self.assertGreater(on_outer_wet_bank[3], 0, "The Flooded Valley upper bank must receive wetland sedge.")
        self.assertEqual(0, on_outer_wet_bank[2], "The tall reed belt must not fill the entire floodplain.")

        # The near-channel reed and higher-bank sedge response curves must never
        # be active in the same 2 m density cell at the same river distance.
        for distance in range(0, 101):
            sample_result = sample(120.0, 500.0, 12.0, float(distance))
            self.assertEqual(0, sample_result[2] * sample_result[3],
                             f"Reed and sedge density overlap at lateral distance {distance} m.")
        self.assertEqual(0, outside_floodplain[3], "Sedge must remain inside the authored floodplain envelope.")
        self.assertEqual(0, active_channel[2] + active_channel[3], "The active channel must remain clear.")
        self.assertEqual(0, on_steep_slope[0] + on_steep_slope[1] + on_steep_slope[2] + on_steep_slope[3])
        self.assertEqual(0, on_route[0] + on_route[1] + on_route[2] + on_route[3])
        self.assertEqual(0, crossing_clear[3], "Keep the crossing approach clear.")
        self.assertEqual(0, pump_clear[3], "Keep pump-house access clear.")

    def test_open_world_route_uses_versioned_morphology_and_distinct_grade_profiles(self):
        self.assertIn("RedBayTerrainMorphology.ReloadAndValidate();", self.builder)
        self.assertIn("RedBayTerrainMorphology.EvaluateLandformRelief(wx, wz)", self.builder)
        self.assertIn("RedBayTerrainMorphology.SampleMainMissionGrade(wz)", self.builder)
        self.assertIn("RedBayTerrainMorphology.SampleWestCoveGrade(wz)", self.builder)
        self.assertIn("RedBayTerrainMorphology.SampleWesternFlankGrade(wz)", self.builder)
        self.assertIn("RedBayTerrainMorphology.SampleEasternFlankGrade(wz)", self.builder)
        self.assertIn("RedBayTerrainMorphology.SampleNorthRidgeGrade(wz)", self.builder)
        self.assertIn("h = Mathf.Lerp(h, routeHeight, route);", self.builder)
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
        self.assertIn("RouteInfluence(samplePoint", self.audit)
        self.assertIn("routeMask >= .15f", self.audit)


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
        self.assertIn("h = Mathf.Lerp(h, 2.05f + detail * .55f, southCoast * .92f);", self.builder)
        self.assertIn('"sea_local_height_m": 2.05', (ROOT / "Documentation" / "Production" / "RED_BAY_TERRAIN_MORPHOLOGY_V1.json").read_text(encoding="utf-8"))
        self.assertIn("float path = Mathf.Max(", self.builder)
        self.assertIn("float w2 = Mathf.Max(forest * .72f, path * .68f)", self.builder)

    def test_relay_hut_is_aligned_to_the_authored_relay_objective(self):
        self.assertIn('id="RelayServiceHut", x=3f, z=73f', self.builder)
        landing_data = json.loads((ROOT / "Assets" / "Resources" / "Landing.json").read_text(encoding="utf-8"))
        relay = next(target for target in landing_data["targets"] if target["id"] == "shore.reach_relay")
        self.assertEqual((relay["x"], relay["z"]), (3, 73))

    def test_player_entry_anchor_matches_runtime_spawn_source(self):
        quiet_landing = (ROOT / "Assets" / "Scripts" / "Story" / "QuietLanding.cs").read_text(encoding="utf-8")
        # Player entry is anchored to the terrain surface to prevent spawn
        # penetration/floating when the generated island mesh has local height.
        self.assertIn("Instantiate(ajax,ResolveGroundPosition(new Vector3(0,.02f,0)),Quaternion.identity)", quiet_landing)

    def test_west_cove_is_reachable_from_the_chapter_route(self):
        self.assertIn("new Vector2(-9f, 91f), new Vector2(-155f, 125f)", self.builder)
        self.assertIn("new Vector2(-155f, 125f), new Vector2(-350f, 150f)", self.builder)

if __name__ == "__main__":
    unittest.main()
