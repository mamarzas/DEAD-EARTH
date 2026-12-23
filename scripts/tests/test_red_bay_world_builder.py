import math
import pathlib
import unittest


ROOT = pathlib.Path(__file__).resolve().parents[2]
BUILDER = ROOT / "Assets" / "Editor" / "RedBayOpenWorldBuilder.cs"
WATER_SHADER = ROOT / "Assets" / "Resources" / "Shaders" / "RedBayWater.shader"
WEATHER_SCRIPT = ROOT / "Assets" / "Scripts" / "World" / "RedBayWeatherController.cs"


class RedBayWorldBuilderTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.builder = BUILDER.read_text(encoding="utf-8")
        cls.shader = WATER_SHADER.read_text(encoding="utf-8")
        cls.weather = WEATHER_SCRIPT.read_text(encoding="utf-8")

    def test_all_tree_primitive_calls_have_a_local_helper(self):
        self.assertIn("static void AddPrimitive(", self.builder)
        self.assertGreaterEqual(self.builder.count("AddPrimitive(root.transform"), 4)

    def test_legacy_chapter_corridor_is_preserved(self):
        self.assertIn("ApplyLegacyCorridorHoles(data);", self.builder)
        self.assertIn("data.SetHoles(0, 0, holes);", self.builder)
        self.assertRegex(
            self.builder,
            r"Mathf\.Abs\(worldX\)\s*<=\s*18\.5f\s*&&\s*worldZ\s*>=\s*-5\.25f",
        )
        self.assertIn("mesh.SetTriangles(triangles, 0);", self.builder)

    def test_open_world_route_meets_the_existing_corridor(self):
        self.assertRegex(
            self.builder,
            r"routeHeight\s*=\s*Mathf\.Lerp\(\.45f,\s*30f,\s*Mathf\.InverseLerp\(288f,\s*825f,\s*wz\)\)",
        )
        self.assertIn("Build + Install Red Bay into Chapter 01", self.builder)

    def test_expanded_world_opens_only_the_legacy_perimeter(self):
        landing = (ROOT / "Assets" / "Scripts" / "World" / "LandingIsland.cs").read_text(encoding="utf-8")
        self.assertIn('GameObject.Find("RED BAY | 1 km Open World")', landing)
        self.assertIn("if (!expandedRedBayWorld)", landing)
        self.assertIn("Box(new Vector3(0,-.25f,139),new Vector3(36,.5f,288),0);", landing)

    def test_river_crossing_is_aligned_to_the_authored_landmark(self):
        center_x = 118 + math.sin(455 * 0.008) * 55 + math.sin(455 * 0.021) * 13
        self.assertAlmostEqual(center_x, 90.0, delta=1.0)
        self.assertIn("static void CreateRiver(", self.builder)
        self.assertIn("CreateRiver(root, data, water);", self.builder)

    def test_water_is_vertex_animated_and_uses_a_bounded_mesh(self):
        self.assertIn('Shader "DeadEarth/RedBay/AnimatedWater"', self.shader)
        self.assertIn("positionWS.y += wave;", self.shader)
        self.assertIn("CreateWaterGrid(root, water", self.builder)
        self.assertIn("renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;", self.builder)

    def test_rain_is_local_to_the_camera_and_particle_count_is_capped(self):
        self.assertIn("main.maxParticles = 560;", self.builder)
        self.assertIn("cachedTarget = Camera.main.transform;", self.weather)
        self.assertIn("rain.transform.position = cachedTarget.position + Vector3.up * rainHeight;", self.weather)
        self.assertIn("RenderSettings.fogDensity = Mathf.Clamp", self.weather)


if __name__ == "__main__":
    unittest.main()
