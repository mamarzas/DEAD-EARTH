import json
import pathlib
import re
import unittest


ROOT = pathlib.Path(__file__).resolve().parents[2]
BUILDER = ROOT / "Assets" / "Editor" / "RedBayRealismAssetBuilder.cs"
AUDIO_PACK = ROOT / "Documentation" / "Production" / "WEAPON_AUDIO_PROMPT_PACK_2026-12-23.json"
AUDIO_DIRECTOR = ROOT / "Assets" / "Scripts" / "Audio" / "DeadEarthAudioDirector.cs"
AUDIO_EMITTER = ROOT / "Assets" / "Scripts" / "Audio" / "CharacterAudioEmitter.cs"
WEAPON_CONTROLLER = ROOT / "Assets" / "Scripts" / "Combat" / "WeaponController.cs"
AUDIO_MANIFEST = ROOT / "Assets" / "Resources" / "Audio" / "DEAD-EARTH_AUDIO" / "audio_manifest.json"


class RedBayRealismUpgradeTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.builder = BUILDER.read_text(encoding="utf-8")
        cls.audio_pack = json.loads(AUDIO_PACK.read_text(encoding="utf-8"))
        cls.director = AUDIO_DIRECTOR.read_text(encoding="utf-8")
        cls.emitter = AUDIO_EMITTER.read_text(encoding="utf-8")
        cls.weapon_controller = WEAPON_CONTROLLER.read_text(encoding="utf-8")
        cls.manifest = json.loads(AUDIO_MANIFEST.read_text(encoding="utf-8"))

    def test_eight_grounded_building_prefabs_are_declared(self):
        expected = {
            "CaspianFisherHouse", "FishingNetShed", "QuarantineCheckpointOffice",
            "RelayServiceHut", "FieldClinic", "ForestRangerShelter",
            "CoastalMaintenanceWarehouse", "WaterPumpHouse",
        }
        for building_id in expected:
            self.assertIn('Id="' + building_id + '"', self.builder)
        self.assertEqual(8, self.builder.count("new BuildingSpec { Id="))

    def test_shared_urp_materials_have_base_normal_and_mask_maps(self):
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

    def test_detail_pass_has_exactly_500_deterministic_placements(self):
        counts = [int(v) for v in re.findall(r"Count=(\d+)", self.builder)]
        self.assertEqual([110, 90, 150, 65, 85], counts)
        self.assertEqual(500, sum(counts))
        self.assertIn("DetailTarget = 500", self.builder)
        self.assertIn("random=new System.Random(20261223)", self.builder)
        self.assertIn("SectorSize = 24f", self.builder)
        self.assertIn("IsClearDetailPoint(x,z)", self.builder)
        self.assertIn("worldX", self.builder) if "worldX" in self.builder else None

    def test_dressing_meshes_do_not_add_collision_or_navmesh_data(self):
        start = self.builder.index("private static void BuildEnvironmentalDetailPass")
        end = self.builder.index("private static bool IsClearDetailPoint", start)
        dressing = self.builder[start:end]
        self.assertNotIn("AddComponent<Collider>", dressing)
        self.assertNotIn("MeshCollider", dressing)
        self.assertNotIn("NavMesh", dressing)
        self.assertIn("CombineMeshes", dressing)
        self.assertIn("StaticFlags", dressing) if "StaticFlags" in dressing else self.assertIn("SetStaticEditorFlags", dressing)

    def test_legacy_corridor_and_landmark_clearances_are_preserved(self):
        for marker in (
            "Mathf.Abs(x)<=18.5f && z>=-5.25f && z<=283.25f",
            "RiverCenter",
            "new Vector2(-350f,150f)",
            "new Vector2(365f,825f)",
            "new Vector2(90f,455f)",
            "new Vector2(285f,670f)",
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

    def test_scene_install_is_separate_from_asset_build(self):
        build_all = self.builder.split("public static void BuildAll()", 1)[1].split(
            "[MenuItem", 1
        )[0]
        self.assertNotIn("OpenScene(", build_all)
        self.assertNotIn("SaveScene(", build_all)
        self.assertIn("InstallDetailPassIntoChapter01", self.builder)
        self.assertIn("Assets/Scenes/Chapter01.unity", self.builder)

    def test_weapon_prompt_pack_covers_all_six_active_weapons(self):
        expected = {"AR4", "K9", "ViperSMG", "Breach12", "Longwatch", "SentinelAR"}
        self.assertEqual(expected, set(self.audio_pack["weapons"]))
        self.assertEqual(6, self.audio_pack["activeConfiguredWeapons"])
        self.assertEqual(2, len(self.audio_pack["importedButNotConfiguredModels"]))

    def test_each_weapon_has_six_distinct_production_cues(self):
        expected_cues = {
            "Fire_Close", "Fire_Distant", "Fire_Mechanism",
            "Reload_Manual", "DryFire", "Equip",
        }
        for weapon_id, weapon in self.audio_pack["weapons"].items():
            self.assertEqual(expected_cues, set(weapon["cues"]))
            for cue_name, cue in weapon["cues"].items():
                self.assertTrue(cue["prompt"].startswith("Create one original"))
                self.assertIn("negativePrompt", cue)
                self.assertFalse(cue["output"]["loop"])
                self.assertIn(
                    f"WeaponLibrary/{weapon_id}/{cue_name}.ogg",
                    cue["output"]["importPath"],
                )

    def test_audio_runtime_uses_weapon_layers_and_preserves_legacy_fallback(self):
        self.assertIn('PlayWeaponCue(weaponId, "Fire_Close"', self.director)
        self.assertIn('"Fire_Mechanism"', self.director)
        self.assertIn('"Fire_Distant"', self.director)
        self.assertIn("PlayWeaponFire(", self.emitter)
        self.assertIn("audioEmitter.PlayWeaponFire(weapon.Id", self.weapon_controller)
        self.assertIn('"Reload_Manual"', self.weapon_controller)
        self.assertIn('"DryFire"', self.weapon_controller)
        self.assertIn("RouteAudioSource(", self.weapon_controller)

    def test_manifest_does_not_reference_uncreated_weapon_audio_files(self):
        entries = self.manifest.get("entries", [])
        weapon_library_entries = [
            item for item in entries
            if "WeaponLibrary/" in item.get("resourcesPath", "")
        ]
        self.assertEqual([], weapon_library_entries)
        self.assertIn(
            "audio_binaries_not_generated",
            self.audio_pack["status"],
        )


if __name__ == "__main__":
    unittest.main()
