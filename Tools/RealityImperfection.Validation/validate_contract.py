from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[2]
BAKER = (ROOT / "Assets/Editor/RealityImperfectionBaker.cs").read_text(encoding="utf-8")
CONTROLLER = (ROOT / "Assets/Scripts/World/RealityImperfectionController.cs").read_text(encoding="utf-8")
SHADER = (ROOT / "Assets/Shaders/RealityImperfectionLit.shader").read_text(encoding="utf-8")
DOCS = (ROOT / "Documentation/REALITY_IMPERFECTION_LAYER.md").read_text(encoding="utf-8")


class RealityImperfectionContractTests(unittest.TestCase):
    def test_baker_is_non_destructive(self):
        self.assertIn("Object.Instantiate(source)", BAKER)
        self.assertIn("AssetDatabase.CreateAsset(baked, assetPath)", BAKER)
        self.assertIn("filter.sharedMesh = baked", BAKER)
        self.assertIn("creaseAccumulation", BAKER)

    def test_vertex_channel_contract_is_complete(self):
        for token in ("grime", "moss", "edgeWear", "waterReceptivity"):
            self.assertIn(token, BAKER)
        for channel in ("bakedMasks.r", "bakedMasks.g", "bakedMasks.b", "bakedMasks.a"):
            self.assertIn(channel, SHADER)

    def test_weather_inputs_are_bounded_and_published_globally(self):
        self.assertIn("Mathf.Clamp01", CONTROLLER)
        for token in ("_RealityRain", "_RealityWetness", "_RealityWind", "Shader.SetGlobalFloat"):
            self.assertIn(token, CONTROLLER + SHADER)

    def test_per_object_variation_and_surface_response_exist(self):
        for token in ("HashObject", "input.positionOS.y", "_DirtColor", "_MossColor", "_WearColor",
                      "_UseVertexMasks", "pooledWater", "surfaceData.smoothness"):
            self.assertIn(token, SHADER)

    def test_mobile_shader_budget_guards(self):
        lowered = SHADER.lower()
        for forbidden in ("grabpass", "geometry shader", "tessellation", "computebuffer"):
            self.assertNotIn(forbidden, lowered)
        for pass_name in ('name "forward"', 'name "shadowcaster"', 'name "depthonly"'):
            self.assertIn(pass_name, lowered)

    def test_documented_boundaries_match_implementation(self):
        for phrase in ("does not detect concave basins", "does not rewrite skinned meshes",
                       "does not compile URP shaders", "target-device performance remain unverified"):
            self.assertIn(phrase, DOCS)


if __name__ == "__main__":
    unittest.main(verbosity=2)
