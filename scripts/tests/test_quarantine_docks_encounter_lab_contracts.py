import json
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts"))

from audit_quarantine_docks_mobile import (  # noqa: E402
    analyze_report,
    mip_chain_astc_bytes,
    mip_chain_rgba32_bytes,
)


def source(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


class QuarantineDocksEncounterLabContractTests(unittest.TestCase):
    def test_playable_lab_is_a_copy_and_does_not_mutate_campaign_or_build_settings(self):
        builder = source("Assets/Editor/QuarantineDocksEncounterLabBuilder.cs")
        self.assertIn("Chapter02_QuarantineDocks_Blockout.unity", builder)
        self.assertIn("Chapter02_QuarantineDocks_EncounterLab.unity", builder)
        self.assertIn("QuarantineDocks_EncounterLab_NavMesh.asset", builder)
        self.assertIn("SaveScene(scene, EncounterScenePath)", builder)
        # Build Settings may be inspected to prove isolation, but never assigned or rewritten.
        self.assertIn("GetBuildSettingsSignature", builder)
        self.assertIn("IsSceneListedInBuildSettings", builder)
        self.assertNotIn("EditorBuildSettings.scenes =", builder)
        self.assertNotIn("CampaignMissionSceneCatalog", builder)
        self.assertIn("original visual blockout file was not overwritten", builder)

    def test_encounter_builder_authors_collisions_and_bakes_a_humanoid_navmesh(self):
        builder = source("Assets/Editor/QuarantineDocksEncounterLabBuilder.cs")
        self.assertIn("EnsureStaticMeshColliders", builder)
        self.assertIn("AddComponent<MeshCollider>()", builder)
        self.assertIn("NavMeshBuilder.CollectSources", builder)
        self.assertIn("NavMeshBuilder.BuildNavMeshData", builder)
        self.assertIn("settings.agentRadius = 0.35f", builder)
        self.assertIn("settings.agentHeight = 1.87f", builder)
        self.assertIn("NavMesh.CalculateTriangulation", builder)

    def test_runtime_lab_requires_valid_navigation_and_complete_route_paths(self):
        runtime = source("Assets/Scripts/Encounters/QuarantineDocksEncounterLab.cs")
        self.assertIn("NavMesh.AddNavMeshData", runtime)
        self.assertIn("NavMesh.CalculatePath", runtime)
        self.assertIn("NavMeshPathStatus.PathComplete", runtime)
        self.assertIn("ValidateCriticalRoute", runtime)
        self.assertIn("TrySample", runtime)

    def test_runtime_lab_uses_existing_player_enemy_interaction_and_mobile_input_systems(self):
        runtime = source("Assets/Scripts/Encounters/QuarantineDocksEncounterLab.cs")
        for contract in (
            "GameRoot.Ensure()",
            "FieldActor",
            ".Player(models, audioBus, gameplayCamera)",
            ".Enemy(models, audioBus, player.transform",
            "EnemySquadCoordinator",
            "InteractionProbe",
            "MobileInputService",
            "FieldHudGraphic.IconKind.Move",
            "FieldHudGraphic.IconKind.Fire",
            "FieldHudGraphic.IconKind.Interact",
            "height - 230f",
            "height - 206f",
            "height - 118f",
            "height - 28f",
            "upper-left safe-area coordinates",
            "ReleaseMoveControl()",
            "ReleaseLookControl()",
        ):
            with self.subTest(contract=contract):
                self.assertIn(contract, runtime)

    def test_detainee_wave_commits_before_advancing_phase_and_failure_keeps_retryable_objective(self):
        runtime = source("Assets/Scripts/Encounters/QuarantineDocksEncounterLab.cs")
        start = runtime.index("internal void InteractObjective(")
        end = runtime.index("private void RefreshObjectiveState()", start)
        interaction = runtime[start:end]
        spawn = interaction.index('SpawnWave("detainee_released")')
        phase_commit = interaction.index("phase = 2;", spawn)
        self.assertLess(
            spawn, phase_commit,
            "The objective phase must not advance until the transactional reinforcement wave commits.",
        )
        self.assertIn("catch (Exception exception)", interaction)
        failure_path = interaction[interaction.index("catch (Exception exception)"):phase_commit]
        self.assertIn("return;", failure_path)
        self.assertNotIn("SetActive(false)", failure_path,
            "On spawn failure the detainee interaction must remain available for retry.")

    def test_encounter_lab_generation_contracts_are_explicit_and_fail_closed(self):
        builder = source("Assets/Editor/QuarantineDocksEncounterLabBuilder.cs")
        self.assertIn("GenerateForCIAndBuild", builder)
        self.assertIn("-deadEarthGenerateQuarantineDocksLab", builder)
        self.assertIn("-deadEarthAllowDestructiveEditorOperations", builder)
        self.assertIn("CI Encounter Lab generation is create-only", builder)
        self.assertIn("ValidateScenarioRoutes(navigation)", builder)
        self.assertIn("NavMeshPathStatus.PathComplete", builder)
        self.assertIn("BuildSettingsUnchanged", builder)
        workflow = source(".github/workflows/quarantine-docks-encounter-lab-generation.yml")
        self.assertIn("workflow_dispatch", workflow)
        self.assertIn("confirm_generation", workflow)
        self.assertIn("github.ref != 'refs/heads/main'", workflow)
        self.assertIn("UNITY_LICENSE", workflow)
        self.assertIn("GenerateForCIAndBuild", workflow)
        self.assertIn("--stage-referenced-metas", workflow)

    def test_generated_encounter_scene_reference_audit_stages_only_referenced_unity_metas(self):
        audit = source("scripts/audit_encounter_scene_references.py")
        self.assertIn("git ls-files", audit)
        self.assertIn("git add", audit)
        self.assertIn("AssetStaging", audit)
        self.assertNotIn("git add -A", audit)

    def test_ci_generation_builds_visual_blockout_before_encounter_lab_without_adding_campaign_scene(self):
        blockout = source("Assets/Editor/QuarantineDocksBlockoutBuilder.cs")
        self.assertIn("GenerateForCI()", blockout)
        self.assertIn("ExpectedPlacedModelNames.Length", blockout)
        self.assertIn("ExpectedMaterialNames.Length", blockout)
        self.assertIn("GetBuildSettingsSignature", blockout)
        lab = source("Assets/Editor/QuarantineDocksEncounterLabBuilder.cs")
        self.assertIn("-deadEarthGenerateQuarantineDocksBlockout", lab)
        self.assertIn("QuarantineDocksBlockoutBuilder.GenerateForCI()", lab)
        workflow = source(".github/workflows/quarantine-docks-encounter-lab-generation.yml")
        self.assertIn("-deadEarthGenerateQuarantineDocksBlockout", workflow)
        self.assertIn("Chapter02_QuarantineDocks_Blockout.unity", workflow)
        self.assertIn("Blockout_Ground.mat", workflow)
        self.assertIn("Packages/packages-lock.json", workflow)
        self.assertIn("mapfile -t candidates", workflow)
        self.assertIn('! -name "*.so"', workflow)
        self.assertIn("test -s Packages/packages-lock.json", workflow)

    def test_sandbox_player_and_hostiles_cannot_write_campaign_save(self):
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        runtime = source("Assets/Scripts/Encounters/QuarantineDocksEncounterLab.cs")
        self.assertIn("runtimeSaveOverride", actor)
        self.assertIn("persistCampaignState", actor)
        self.assertIn("ConfigureEncounterSandbox", actor)
        self.assertIn("ConfigureEncounterHostile", actor)
        self.assertIn("if (!persistCampaignState)", actor)
        self.assertIn("player.ConfigureEncounterSandbox", runtime)
        self.assertIn("hostile.ConfigureEncounterHostile", runtime)
        self.assertIn("campaign persistence disabled", runtime)
        self.assertIn('ConfigureEncounterSandbox(primaryWeapon, sidearm, "Airman")', runtime)

    def test_all_new_unity_scripts_and_their_folder_have_stable_meta_guids(self):
        expected = (
            "Assets/Scripts/Encounters.meta",
            "Assets/Scripts/Encounters/QuarantineDocksEncounterLab.cs.meta",
            "Assets/Scripts/Encounters/QuarantineDocksLabObjective.cs.meta",
            "Assets/Editor/QuarantineDocksEncounterLabBuilder.cs.meta",
            "Assets/Editor/QuarantineDocksMobileBudgetAudit.cs.meta",
        )
        for relative in expected:
            with self.subTest(relative=relative):
                metadata = source(relative)
                self.assertIn("fileFormatVersion: 2", metadata)
                self.assertRegex(metadata, r"(?m)^guid: [0-9a-f]{32}$")

    def test_mobile_audit_reads_real_android_overrides_and_labels_static_evidence(self):
        audit = source("Assets/Editor/QuarantineDocksMobileBudgetAudit.cs")
        self.assertIn('GetPlatformTextureSettings("Android")', audit)
        self.assertIn("android.overridden", audit)
        self.assertIn("GetIndexCount(submesh)", audit)
        self.assertIn("CountTriangles", audit)
        self.assertIn("EDITOR_STATIC_CONTENT_AUDIT_NOT_DEVICE_PROFILE", audit)
        self.assertIn("deviceProfilerCaptured", audit)
        self.assertIn("NOT_CAPTURED", audit)
        self.assertIn("measuredCpuMilliseconds = -1f", audit)
        self.assertIn("measuredGpuMilliseconds = -1f", audit)

    def test_character_gap_report_distinguishes_profiles_roles_and_real_model_families(self):
        report = source("Documentation/Production/CHARACTER_INTEGRATION_GAP_2026-12-30.md")
        self.assertIn("2 active enemy combat runtime families", report)
        self.assertIn("50 enemy presences", report)
        self.assertIn("34 role/archetype definitions", report)
        self.assertIn("not a model count", report.lower())
        self.assertIn("runtime_approved", report)
        self.assertIn("291,194", report)
        self.assertIn("zero available credits", report)

    def test_rgba32_mip_chain_is_exact_including_the_terminal_one_by_one_level(self):
        self.assertEqual(4, mip_chain_rgba32_bytes(1, 1))
        self.assertEqual(84, mip_chain_rgba32_bytes(4, 4))
        self.assertEqual(4 * (16 * 16 + 8 * 8 + 4 * 4 + 2 * 2 + 1), mip_chain_rgba32_bytes(16, 16))

    def test_mipmaps_disabled_counts_only_base_level(self):
        from audit_quarantine_docks_mobile import mip_chain_astc_bytes, mip_chain_rgba32_bytes
        self.assertEqual(4 * 4 * 4, mip_chain_rgba32_bytes(4, 4, mipmaps=False))
        self.assertEqual(64, mip_chain_astc_bytes(7, 7, 6, 6, mipmaps=False))

    def test_astc_mip_chain_counts_edge_blocks_at_every_mip_level(self):
        self.assertEqual(16, mip_chain_astc_bytes(1, 1, 6, 6))
        self.assertEqual(96, mip_chain_astc_bytes(7, 7, 6, 6))
        self.assertEqual(112, mip_chain_astc_bytes(12, 12, 6, 6))
        with self.assertRaises(ValueError):
            mip_chain_astc_bytes(256, 256, 0, 6)
        with self.assertRaises(ValueError):
            mip_chain_rgba32_bytes(0, 256)

    def test_report_does_not_infer_android_format_or_device_performance(self):
        report = {
            "sceneName": "QuarantineDocks_EncounterLab",
            "targetFramesPerSecond": 30,
            "deviceProfilerCaptured": False,
            "textures": [
                {"name": "albedo", "width": 2048, "height": 2048,
                 "androidOverride": True, "androidFormat": "ASTC_6x6"},
                {"name": "normal", "width": 1024, "height": 1024,
                 "androidOverride": False, "androidFormat": "NOT_OVERRIDDEN"},
            ],
        }
        result = analyze_report(report)
        self.assertAlmostEqual(1000.0 / 30.0, result["targetFrameBudgetMilliseconds"])
        self.assertEqual(1, result["explicitAstcTextureCount"])
        self.assertGreater(result["estimatedAstcMipBytes"], 0)
        self.assertEqual("DEVICE_PROFILE_REQUIRED", result["status"])
        self.assertFalse(result["deviceProfilerCaptured"])
        self.assertEqual(1, len(result["unknownTextureFormats"]))


if __name__ == "__main__":
    unittest.main()
