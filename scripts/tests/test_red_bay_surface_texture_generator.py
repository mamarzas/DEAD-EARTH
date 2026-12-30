from __future__ import annotations

import math
import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
GENERATOR = ROOT / "Assets/Editor/RedBaySurfaceTextureGenerator.cs"
REALISM = ROOT / "Assets/Editor/RedBayRealismAssetBuilder.cs"
WORLD = ROOT / "Assets/Editor/RedBayOpenWorldBuilder.cs"
AUDIT = ROOT / "Assets/Editor/RedBayOpenWorldAudit.cs"


def _u32(value: int) -> int:
    return value & 0xFFFFFFFF


def _hash01(x: int, y: int, seed: int) -> float:
    h = _u32(_u32(x) * 0x8DA6B343) ^ _u32(_u32(y) * 0xD8163841) ^ _u32(_u32(seed) * 0xCB1AB31F)
    h = _u32(h ^ (h >> 16))
    h = _u32(h * 0x7FEB352D)
    h = _u32(h ^ (h >> 15))
    h = _u32(h * 0x846CA68B)
    h = _u32(h ^ (h >> 16))
    return (h & 0x00FFFFFF) / 16777215.0


def _fade(t: float) -> float:
    return t * t * t * (t * (t * 6.0 - 15.0) + 10.0)


def _wrap(value: int, period: int) -> int:
    result = value % period
    return result + period if result < 0 else result


def _value_noise(u: float, v: float, px: int, py: int, seed: int) -> float:
    x = (u - math.floor(u)) * px
    y = (v - math.floor(v)) * py
    x0, y0 = math.floor(x), math.floor(y)
    tx, ty = _fade(x - x0), _fade(y - y0)
    a = _hash01(_wrap(x0, px), _wrap(y0, py), seed)
    b = _hash01(_wrap(x0 + 1, px), _wrap(y0, py), seed)
    c = _hash01(_wrap(x0, px), _wrap(y0 + 1, py), seed)
    d = _hash01(_wrap(x0 + 1, px), _wrap(y0 + 1, py), seed)
    ab = a + (b - a) * tx
    cd = c + (d - c) * tx
    return ab + (cd - ab) * ty


class RedBaySurfaceTextureGeneratorTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.generator = GENERATOR.read_text(encoding="utf-8")
        cls.realism = REALISM.read_text(encoding="utf-8")
        cls.world = WORLD.read_text(encoding="utf-8")
        cls.audit = AUDIT.read_text(encoding="utf-8")

    def test_periodic_value_noise_wraps_exactly_in_both_uv_axes(self):
        for u, v, px, py, seed in (
            (0.137, 0.891, 4, 3, 17),
            (0.992, 0.003, 139, 127, 48),
            (-0.25, 1.73, 11, 117, 71),
            (2.125, -3.375, 64, 32, 99),
        ):
            baseline = _value_noise(u, v, px, py, seed)
            self.assertAlmostEqual(baseline, _value_noise(u + 1.0, v, px, py, seed), places=12)
            self.assertAlmostEqual(baseline, _value_noise(u, v + 1.0, px, py, seed), places=13)

    def test_quintic_fade_has_zero_first_and_second_derivatives_at_cell_edges(self):
        derivative = lambda t: 30.0 * t * t * (t - 1.0) * (t - 1.0)
        second = lambda t: 60.0 * t * (2.0 * t * t - 3.0 * t + 1.0)
        for endpoint in (0.0, 1.0):
            self.assertAlmostEqual(derivative(endpoint), 0.0, places=14)
            self.assertAlmostEqual(second(endpoint), 0.0, places=14)
        self.assertIn("6f - 15f) + 10f", self.generator)
        self.assertIn("private static float Fade(float t)", self.generator)

    def test_generator_uses_integer_periods_and_wrapped_sampling_not_perlin(self):
        self.assertIn("periodX << octave", self.generator)
        self.assertIn("periodY << octave", self.generator)
        self.assertIn("Wrap(x0, periodX)", self.generator)
        self.assertIn("Wrap(x0 + 1, periodX)", self.generator)
        self.assertIn("Repeat01(u)", self.generator)
        self.assertNotIn("Mathf.PerlinNoise", self.generator)

    def test_packed_channels_follow_urp_and_terrain_layer_contracts(self):
        self.assertIn("new Color32(metalByte, aoByte, heightByte, smoothByte)", self.generator)
        self.assertIn('material.SetTexture("_MetallicGlossMap", maskMap)', self.realism)
        self.assertIn('material.SetTexture("_OcclusionMap", aoMap)', self.realism)
        self.assertIn('material.SetTexture("_BumpMap", normalMap)', self.realism)
        self.assertIn("diffuseTexture = diffuse", self.world)
        self.assertIn("normalMapTexture = normal", self.world)
        self.assertIn("maskMapTexture = mask", self.world)

    def test_architecture_materials_use_versioned_maps_and_preserve_legacy_backup(self):
        self.assertIn('TextureV2Root = TextureRoot + "/PBR_V2"', self.realism)
        self.assertIn('LegacyBackupRoot = Root + "/LegacyMaterialBackups"', self.realism)
        self.assertIn("AssetDatabase.CopyAsset(materialPath, backupPath)", self.realism)
        self.assertIn('Contains("/PBR_V2/")', self.realism)
        self.assertIn("TextureSize = 1024", self.realism)
        for surface in (
            "SaltPlaster", "WeatheredTimber", "OxideSteel", "SaltConcrete",
            "TerracottaTile", "WetCanvas", "SmokedGlass", "WetCaspianSilt",
            "SaltCrustEfflorescence", "RiverBiofilmStone",
        ):
            self.assertIn('CreateSurface("' + surface + '"', self.realism)

    def test_terrain_layers_use_shared_512px_generator_and_filtering(self):
        self.assertIn("RedBaySurfaceTextureGenerator.Generate(", self.world)
        self.assertIn("LayerNames[seed]", self.world)
        self.assertIn("GetTerrainMaps(baseColor, seed).BaseColor", self.world)
        self.assertIn("GetTerrainMaps(LayerColors[seed], seed).Normal", self.world)
        self.assertIn("GetTerrainMaps(LayerColors[layer], layer).Mask", self.world)
        self.assertIn("512);", self.world)
        self.assertIn("FilterMode.Trilinear", self.world)
        self.assertIn("TextureWrapMode.Repeat", self.world)
        self.assertIn("importer.mipmapEnabled = true", self.world)
        self.assertIn("importer.anisoLevel = normalMap ? 8 : 4", self.world)

    def test_caspian_salt_and_river_biofilm_are_bounded_periodic_material_terms(self):
        self.assertIn("public float SaltDeposit", self.generator)
        self.assertIn("public float Biofilm", self.generator)
        self.assertIn("float saltDeposit = Mathf.SmoothStep", self.generator)
        self.assertIn("float biofilm = Mathf.SmoothStep", self.generator)
        self.assertIn("1f - damp * 0.72f", self.generator)
        self.assertIn('lower.Contains("saltcrust")', self.generator)
        self.assertIn('lower.Contains("biofilm")', self.generator)
        self.assertIn('lower.Contains("wetsilt")', self.generator)
        self.assertNotIn("UnityEngine.Random", self.generator)
        self.assertNotIn("Mathf.PerlinNoise", self.generator)

    def test_editor_audit_requires_dedicated_ao_and_versioned_periodic_maps(self):
        self.assertIn('material.GetTexture("_OcclusionMap")', self.audit)
        self.assertIn('Contains("/PBR_V2/")', self.audit)
        self.assertIn("TextureWrapMode.Repeat", self.audit)
        self.assertIn("FilterMode.Trilinear", self.audit)
        self.assertIn("importer.mipmapEnabled", self.audit)


if __name__ == "__main__":
    unittest.main()
