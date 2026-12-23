import json
import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]


class RedBayRealismPassTests(unittest.TestCase):
    def read(self, path):
        return (ROOT / path).read_text(encoding="utf-8")

    def test_architecture_builder_is_part_of_world_assembly(self):
        source = self.read("Assets/Editor/RedBayOpenWorldBuilder.cs")
        self.assertIn("RedBayArchitectureOverhaulBuilder.Build(root.transform, terrain, !ShoreLandingArtPassBuilder.HasGeneratedGlbSource)", source)
        self.assertLess(source.index("AddLandmarks(root.transform, data)"),
                        source.index("RedBayArchitectureOverhaulBuilder.Build(root.transform, terrain, !ShoreLandingArtPassBuilder.HasGeneratedGlbSource)"))
        self.assertLess(source.index("RedBayArchitectureOverhaulBuilder.Build(root.transform, terrain, !ShoreLandingArtPassBuilder.HasGeneratedGlbSource)"),
                        source.index("AddStormWeather(root.transform)"))

    def test_architecture_pass_rebuilds_all_major_landmarks(self):
        source = self.read("Assets/Editor/RedBayArchitectureOverhaulBuilder.cs")
        for marker in (
            "UpgradeCove", "UpgradeRadar", "UpgradeBridge", "UpgradeWatchtower",
            "UpgradeWreck", "BuildChapterCorridor", "BuildCheckpoint",
            "BuildGeneratorShed", "BuildRelayCabin", "CreateCorrugatedRoofMesh"
        ):
            self.assertIn(marker, source)

    def test_authored_glb_and_procedural_corridor_are_mutually_exclusive(self):
        world = self.read("Assets/Editor/RedBayOpenWorldBuilder.cs")
        art_pass = self.read("Assets/Editor/ShoreLandingArtPassBuilder.cs")
        architecture = self.read("Assets/Editor/RedBayArchitectureOverhaulBuilder.cs")
        self.assertIn("ShoreLandingArtPassBuilder.HasGeneratedGlbSource", world)
        self.assertIn("public static bool HasGeneratedGlbSource", art_pass)
        self.assertIn("if (buildChapterCorridor)", architecture)
        self.assertIn("skipping duplicate Chapter 01 corridor buildings", architecture)

    def test_architecture_is_deterministic_and_preserves_terrain_alignment(self):
        source = self.read("Assets/Editor/RedBayArchitectureOverhaulBuilder.cs")
        self.assertIn("terrain.SampleHeight", source)
        self.assertIn("DestroyChildrenNamed", source)
        self.assertIn("StaticEditorFlags.BatchingStatic", source)
        self.assertIn("TextureImporterType.NormalMap", source)
        self.assertIn("_METALLICSPECGLOSSMAP", source)

    def test_weapon_audio_routing_uses_weapon_id_and_keeps_fallback(self):
        source = self.read("Assets/Scripts/Combat/WeaponController.cs")
        self.assertIn('string id = "wep_" + weapon.Id.ToLowerInvariant()', source)
        self.assertIn('string shotFamily = weapon.IsSuppressed ? "suppressed" : "fire"', source)
        self.assertIn("RouteAudioSource(", source)
        self.assertIn("PlayEmptyWeaponClick()", source)

    def test_manifest_has_six_weapon_families_and_shared_dry_clicks(self):
        manifest = json.loads(self.read("Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json"))
        ids = {entry["id"] for entry in manifest["entries"]}
        weapons = ("ar4", "breach12", "k9", "longwatch", "sentinelar", "vipersmg")
        for weapon in weapons:
            for family, count in (("fire", 3), ("suppressed", 2), ("reload", 2)):
                for variant in range(1, count + 1):
                    self.assertIn(f"wep_{weapon}_{family}_{variant:02d}", ids)
        for variant in range(1, 4):
            self.assertIn(f"wep_empty_click_{variant:02d}", ids)
        pending = [entry for entry in manifest["entries"] if entry["id"].startswith("wep_")]
        self.assertEqual(len(pending), 45)
        self.assertTrue(all(entry.get("generationStatus") == "pending" for entry in pending))
        self.assertTrue(all(entry.get("productionBrief") == "Documentation/Production/RED_BAY_REALISM_AUDIO_PRODUCTION.md" for entry in pending))

    def test_audio_document_states_asset_generation_boundary(self):
        doc = self.read("Documentation/Production/RED_BAY_REALISM_AUDIO_PRODUCTION.md")
        self.assertIn("No final weapon WAVs have been generated", doc)
        self.assertIn("K9", doc)
        self.assertIn("Breach12", doc)
        self.assertIn("Longwatch", doc)


if __name__ == "__main__":
    unittest.main()
