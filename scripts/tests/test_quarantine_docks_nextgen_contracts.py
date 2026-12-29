from __future__ import annotations

import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def read(relative: str) -> str:
    return (ROOT / relative).read_text(encoding="utf-8")


class QuarantineDocksNextGenScenarioContracts(unittest.TestCase):
    def test_scenario_resource_has_versioned_two_wave_encounter(self):
        path = ROOT / "Assets/Resources/Encounters/QuarantineDocksEncounterLab.json"
        self.assertTrue(path.is_file(), "The canonical encounter must be authored as a checked-in Resource.")
        data = json.loads(path.read_text(encoding="utf-8"))
        self.assertEqual(1, data["schemaVersion"])
        self.assertEqual("qd-encounter-lab-v2", data["scenarioId"])
        waves = data["waves"]
        self.assertGreaterEqual(len(waves), 2)
        triggers = [wave["trigger"] for wave in waves]
        self.assertIn("on_start", triggers)
        self.assertIn("detainee_released", triggers)

    def test_all_wave_spawns_have_unique_patrol_and_profile_ids(self):
        data = json.loads(read("Assets/Resources/Encounters/QuarantineDocksEncounterLab.json"))
        profiles = {profile["id"]: profile for profile in data["profiles"]}
        patrol_ids = []
        profile_ids = []
        for wave in data["waves"]:
            self.assertTrue(wave["id"])
            self.assertGreater(len(wave["hostiles"]), 0)
            for hostile in wave["hostiles"]:
                patrol_ids.append(hostile["patrolId"])
                profile_ids.append(hostile["profileId"])
                self.assertIn(hostile["profileId"], profiles)
                self.assertIn(hostile["model"], ("Sentry", "Warden"))
                for point_name in ("spawn", "patrolEnd"):
                    point = hostile[point_name]
                    self.assertTrue(all(isinstance(point[k], (int, float)) for k in ("x", "y", "z")))
        self.assertEqual(len(patrol_ids), len(set(patrol_ids)))
        self.assertEqual(len(profile_ids), len(set(profile_ids)))

    def test_each_encounter_profile_uses_shared_squad_and_command_but_unique_identity(self):
        data = json.loads(read("Assets/Resources/Encounters/QuarantineDocksEncounterLab.json"))
        profiles = data["profiles"]
        self.assertGreaterEqual(len(profiles), 6)
        self.assertEqual(len(profiles), len({p["id"] for p in profiles}))
        self.assertTrue(all(p["squadId"] == "qd-perimeter" for p in profiles))
        self.assertTrue(all(p["commandGroupId"] == "quarantine-ops" for p in profiles))
        self.assertEqual(1, sum(bool(p["isCommander"]) for p in profiles))
        for profile in profiles:
            self.assertTrue(profile["callSign"])
            self.assertTrue(profile["displayNameEn"])
            self.assertTrue(profile["displayNameFa"])
            self.assertTrue(profile["contactEn"])
            self.assertTrue(profile["contactFa"])
            self.assertTrue(profile["suspiciousEn"])
            self.assertTrue(profile["suspiciousFa"])

    def test_all_world_positions_are_inside_the_authored_220_by_180_metre_blockout(self):
        data = json.loads(read("Assets/Resources/Encounters/QuarantineDocksEncounterLab.json"))
        points = [
            data["playerSpawn"],
            data["signalRelay"],
            data["detainee"],
            data["extraction"],
        ]
        for wave in data["waves"]:
            for hostile in wave["hostiles"]:
                points.extend((hostile["spawn"], hostile["patrolEnd"]))
        for point in points:
            self.assertLessEqual(abs(float(point["x"])), 110.0)
            self.assertLessEqual(abs(float(point["z"])), 90.0)

    def test_runtime_consumes_resource_profiles_and_shared_squad_intel(self):
        runtime = read("Assets/Scripts/Encounters/QuarantineDocksEncounterLab.cs")
        self.assertIn('Resources.Load<TextAsset>("Encounters/QuarantineDocksEncounterLab")', runtime)
        self.assertIn("scenario.profiles", runtime)
        self.assertIn("scenario.FindProfile", runtime)
        self.assertIn("profile.squadId", runtime)
        self.assertIn("profile.commandGroupId", runtime)
        self.assertRegex(runtime, r"\.Enemy\([^;]+profile")
        self.assertIn("CalloutRaised +=", runtime)
        scenario = read("Assets/Scripts/Encounters/QuarantineDocksEncounterScenario.cs")
        self.assertIn("sharedSquadId", scenario)
        self.assertIn("sharedCommandGroupId", scenario)
        self.assertIn("detainee_released", runtime)
        self.assertIn("HashSet<string>", runtime)

    def test_runtime_validates_every_scenario_spawn_and_patrol_path_before_play(self):
        runtime = read("Assets/Scripts/Encounters/QuarantineDocksEncounterLab.cs")
        self.assertIn("ValidateScenarioNavigation", runtime)
        self.assertIn("NavMesh.CalculatePath", runtime)
        self.assertIn("NavMeshPathStatus.PathComplete", runtime)
        self.assertIn("path.status != NavMeshPathStatus.PathComplete", runtime)

    def test_encounter_is_not_added_to_campaign_or_build_settings(self):
        builder = read("Assets/Editor/QuarantineDocksEncounterLabBuilder.cs")
        self.assertNotIn("EditorBuildSettings.scenes", builder)
        self.assertNotIn("CampaignMissionSceneCatalog", builder)
        self.assertIn("Chapter02_QuarantineDocks_Blockout.unity", builder)
        self.assertIn("Chapter02_QuarantineDocks_EncounterLab.unity", builder)


class CharacterMobileTierContracts(unittest.TestCase):
    FAMILIES = ("Blaze", "Crow", "Cypher", "Marlowe", "Medix", "Shadow")

    def test_six_mobile_lod_payloads_and_stable_sidecars_are_admitted(self):
        manifest = json.loads(read("Documentation/Production/CharacterMobileTierAdmission.json"))
        records = {record["model"]: record for record in manifest["mobileTiers"]}
        self.assertEqual(set(self.FAMILIES), set(records))
        for family in self.FAMILIES:
            with self.subTest(family=family):
                source = ROOT / f"Assets/Resources/Models/{family}.bytes"
                mobile = ROOT / f"Assets/Resources/Models/{family}Mobile.bytes"
                self.assertTrue(source.is_file())
                self.assertTrue(mobile.is_file())
                self.assertTrue(Path(str(mobile) + ".meta").is_file())
                facts = records[family]
                self.assertGreater(facts["vertexReduction"], 0.35)
                self.assertGreater(facts["byteReduction"], 0.30)
                self.assertEqual(18, facts["animationClips"])
                self.assertEqual(216, facts["animationChannels"])
                sidecar = Path(str(mobile) + ".meta").read_text(encoding="utf-8")
                self.assertRegex(sidecar, r"(?m)^guid: [0-9a-f]{32}$")

    def test_mobile_tiers_are_reported_separately_from_unique_base_families(self):
        audit = read("scripts/audit_character_runtime_admission.py")
        self.assertIn("baseFamilyCount", audit)
        self.assertIn("mobileTierCount", audit)
        self.assertIn("runtimeResolvableTierCount", audit)
        self.assertIn("not_a_new_base_family", audit)
        self.assertIn("FieldModels", audit)

    def test_lod_pairs_preserve_hierarchy_and_animation_contract(self):
        audit = read("scripts/audit_character_runtime_admission.py")
        for token in ("node_names", "node_children", "animation_names", "animation_channel_signature"):
            with self.subTest(token=token):
                self.assertIn(token, audit)
        self.assertIn("glTF", audit)
        self.assertIn("vertexReduction", audit)
        self.assertIn("byteReduction", audit)


class MobileRuntimeBudgetContracts(unittest.TestCase):
    def test_editor_audit_reports_android_source_size_max_size_format_and_mipmap_policy(self):
        audit = read("Assets/Editor/QuarantineDocksMobileBudgetAudit.cs")
        for token in (
            "GetSourceTextureWidthAndHeight",
            'GetPlatformTextureSettings("Android")',
            "android.maxTextureSize",
            "mipmapEnabled",
            "androidEffectiveWidth",
            "androidEffectiveHeight",
        ):
            with self.subTest(token=token):
                self.assertIn(token, audit)

    def test_mobile_governor_uses_frame_timing_and_android_thermal_status_without_fake_defaults(self):
        governor = read("Assets/Scripts/Performance/MobileRuntimeBudgetGovernor.cs")
        for token in (
            "FrameTimingManager.IsFeatureEnabled",
            "FrameTimingManager.CaptureFrameTimings",
            "FrameTimingManager.GetLatestTimings",
            "cpuMainThreadFrameTime",
            "gpuFrameTime",
            "getCurrentThermalStatus",
            "SDK_INT",
            "NOT_AVAILABLE",
            "minimumSamplesForDecision",
            "recoveryHoldSeconds",
            "baselineLodBias",
            "baselineShadowDistance",
            "RestoreBaseline",
        ):
            with self.subTest(token=token):
                self.assertIn(token, governor)

    def test_mobile_governor_is_installed_only_by_the_existing_mobile_bootstrap(self):
        root = read("Assets/Scripts/UI/FieldUI.cs")
        governor = read("Assets/Scripts/Performance/MobileRuntimeBudgetGovernor.cs")
        self.assertIn("Application.isMobilePlatform", root)
        self.assertIn("AddComponent<MobileRuntimeBudgetGovernor>", root)
        self.assertIn("QualitySettings.lodBias", governor)
        self.assertIn("QualitySettings.shadowDistance", governor)
        self.assertIn("OnDisable", governor)

    def test_runtime_budget_has_no_unbounded_history_or_per_frame_json_work(self):
        governor = read("Assets/Scripts/Performance/MobileRuntimeBudgetGovernor.cs")
        self.assertIn("const int SampleCapacity", governor)
        self.assertIn("FrameTiming[]", governor)
        self.assertIn("SaveReport", governor)
        self.assertIn("reportWriteIntervalSeconds", governor)
        self.assertIn("Array.Sort", governor)

    def test_python_mobile_estimator_accounts_for_mipmaps_and_effective_android_dimensions(self):
        source = read("scripts/audit_quarantine_docks_mobile.py")
        self.assertIn("androidEffectiveWidth", source)
        self.assertIn("androidEffectiveHeight", source)
        self.assertIn("mipmaps", source)
        self.assertIn("math.ceil", source)
        self.assertIn("DEVICE_PROFILE_REQUIRED", source)


if __name__ == "__main__":
    unittest.main()

    def test_scenario_contains_a_sustained_high_alert_interdiction_wave(self):
        data = json.loads(read("Assets/Resources/Encounters/QuarantineDocksEncounterLab.json"))
        self.assertEqual(2, data["schemaVersion"])
        self.assertEqual("qd-encounter-lab-v3", data["scenarioId"])
        self.assertEqual(66.0, data["highAlertThreshold"])
        self.assertEqual(3.0, data["highAlertHoldSeconds"])

        waves = {wave["trigger"]: wave for wave in data["waves"]}
        self.assertEqual({"on_start", "detainee_released", "high_alert"}, set(waves))
        interdiction = waves["high_alert"]
        self.assertEqual("wave-high-alert-interdiction", interdiction["id"])
        self.assertEqual(2, len(interdiction["hostiles"]))

        profiles = {profile["id"]: profile for profile in data["profiles"]}
        self.assertEqual(8, len(profiles))
        for hostile in interdiction["hostiles"]:
            profile = profiles[hostile["profileId"]]
            self.assertEqual("qd-perimeter", profile["squadId"])
            self.assertEqual("quarantine-ops", profile["commandGroupId"])
            self.assertFalse(profile["isCommander"])
            self.assertIn(hostile["model"], ("Sentry", "Warden"))
            for point_name in ("spawn", "patrolEnd"):
                point = hostile[point_name]
                self.assertTrue(all(isinstance(point[k], (int, float)) for k in ("x", "y", "z")))
                self.assertLessEqual(abs(float(point["x"])), 110.0)
                self.assertLessEqual(abs(float(point["z"])), 90.0)

    def test_high_alert_interdiction_adds_only_two_new_enemy_identities(self):
        data = json.loads(read("Assets/Resources/Encounters/QuarantineDocksEncounterLab.json"))
        profiles = data["profiles"]
        patrol_ids = [
            hostile["patrolId"]
            for wave in data["waves"]
            for hostile in wave["hostiles"]
        ]
        profile_ids = [
            hostile["profileId"]
            for wave in data["waves"]
            for hostile in wave["hostiles"]
        ]
        self.assertEqual(8, len(profiles))
        self.assertEqual(8, len(set(profile["id"] for profile in profiles)))
        self.assertEqual(8, len(patrol_ids))
        self.assertEqual(8, len(set(patrol_ids)))
        self.assertEqual(8, len(profile_ids))
        self.assertEqual(8, len(set(profile_ids)))

