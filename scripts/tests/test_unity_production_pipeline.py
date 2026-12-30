import pathlib
import unittest


ROOT = pathlib.Path(__file__).resolve().parents[2]
WORKFLOW = ROOT / ".github" / "workflows" / "unity-ci.yml"
FIELD_BUILD = ROOT / "Assets" / "Editor" / "FieldBuild.cs"
URP_BOOTSTRAPPER = ROOT / "Assets" / "Editor" / "DeadEarthUrpProjectBootstrapper.cs"
OPEN_WORLD_BUILDER = ROOT / "Assets" / "Editor" / "RedBayOpenWorldBuilder.cs"


class UnityProductionPipelineTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.workflow = WORKFLOW.read_text(encoding="utf-8")
        cls.field_build = FIELD_BUILD.read_text(encoding="utf-8")
        cls.urp_bootstrapper = URP_BOOTSTRAPPER.read_text(encoding="utf-8")
        cls.open_world_builder = OPEN_WORLD_BUILDER.read_text(encoding="utf-8")

    def test_unity_validation_is_explicitly_gated_to_manual_non_main_dispatch(self):
        self.assertIn("github.event_name == 'workflow_dispatch'", self.workflow)
        self.assertIn("inputs.run_unity_validation == true", self.workflow)
        self.assertIn("github.ref != 'refs/heads/main'", self.workflow)

    def test_license_secrets_fail_closed_before_editor_or_asset_changes(self):
        preflight = self.workflow.index("Require Unity license secrets before starting Editor work")
        checkout = self.workflow.index("      - name: Checkout", self.workflow.index("  unity-validation:"))
        self.assertLess(preflight, checkout)
        preflight_block = self.workflow[preflight:checkout]
        for secret in ("UNITY_LICENSE", "UNITY_SERIAL", "UNITY_EMAIL", "UNITY_PASSWORD"):
            self.assertIn(secret, preflight_block)
        self.assertIn("UNITY_LICENSE (Personal) or UNITY_SERIAL (Pro/Plus)", preflight_block)
        self.assertIn("Unity Personal license file path", preflight_block)
        self.assertIn("Unity Professional/Plus serial activation path", preflight_block)

        # Both Unity build and test-runner containers must receive the selected
        # activation path. The job-level environment feeds the preflight shell.
        self.assertEqual(
            self.workflow.count("UNITY_SERIAL: ${{ secrets.UNITY_SERIAL }}"),
            3,
        )

    def test_unity_67_uses_gameci_image_generation_four_for_tests_and_android(self):
        self.assertEqual(self.workflow.count('containerRegistryImageVersion: "4"'), 2)
        self.assertIn("unityVersion: 6000.7.1f1", self.workflow)

    def test_android_build_executes_the_canonical_red_bay_generation_pipeline(self):
        self.assertIn(
            "buildMethod: DeadEarth.Editor.FieldBuild.ProductionDevelopment",
            self.workflow,
        )
        start = self.field_build.index("public static void ProductionDevelopment()")
        end = self.field_build.index(
            '[MenuItem("DEAD-EARTH/Build development APK")]', start
        )
        production_entry = self.field_build[start:end]
        self.assertIn("RedBayOpenWorldBuilder.BuildAndInstallChapter01()", production_entry)
        self.assertIn("RedBayOpenWorldAudit", self.open_world_builder)
        self.assertIn("File.GetLastWriteTimeUtc(auditPath)", production_entry)
        self.assertIn('audit.Contains("- FAIL: 0")', production_entry)
        self.assertIn("Build(false);", production_entry)

    def test_missing_urp_pipeline_has_an_explicit_batch_authorization_path(self):
        self.assertIn("Application.isBatchMode", self.urp_bootstrapper)
        self.assertIn("EditorDestructiveOperationGuard.Confirm", self.urp_bootstrapper)
        self.assertIn("ShowBlockingError", self.urp_bootstrapper)

    def test_batch_world_generation_does_not_wait_for_an_interactive_scene_prompt(self):
        self.assertIn(
            "if (!Application.isBatchMode &&",
            self.open_world_builder,
        )
        self.assertIn("DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS", self.field_build)

    def test_android_quality_tiers_preserve_canonical_urp_features_and_ssao(self):
        prepare_start = self.field_build.index("private static void PrepareAndroidSettings()")
        prepare_end = self.field_build.index(
            '[MenuItem("DEAD-EARTH/Production/Build audited Red Bay Android development APK")]',
            prepare_start,
        )
        prepare = self.field_build[prepare_start:prepare_end]
        self.assertIn("DeadEarthUrpProjectBootstrapper.EnsureProjectPipelineForBuild()", prepare)
        self.assertIn("UnityEngine.Object.Instantiate(canonicalPipeline)", prepare)
        self.assertIn("EditorUtility.CopySerialized(baseline, tier)", prepare)
        self.assertIn("tier.supportsHDR = true", prepare)
        self.assertIn("tier.supportsCameraDepthTexture = true", prepare)
        self.assertIn("tier.useSRPBatcher = true", prepare)
        self.assertIn("tier.rendererDataList", prepare)
        self.assertIn("feature is ScreenSpaceAmbientOcclusion && feature.isActive", prepare)
        self.assertNotIn("supportsHDR=false", prepare)
        self.assertNotIn("supportsCameraDepthTexture=false", prepare)

    def test_android_pipeline_reaudits_after_player_settings_and_build(self):
        production_start = self.field_build.index("public static void ProductionDevelopment()")
        production_end = self.field_build.index(
            '[MenuItem("DEAD-EARTH/Build development APK")]', production_start
        )
        production = self.field_build[production_start:production_end]
        self.assertIn("Build(false);", production)
        self.assertIn("string finalAudit = RedBayOpenWorldAudit.Run();", production)
        self.assertIn('finalAudit.Contains("- FAIL: 0")', production)

    def test_editmode_and_playmode_run_after_generated_world_and_navmesh(self):
        build_position = self.workflow.index("Build Android development player")
        tests_position = self.workflow.index("Run Unity EditMode and PlayMode tests")
        self.assertLess(build_position, tests_position)
        self.assertIn("testMode: all", self.workflow)
        self.assertIn("BuildNavigationSource(data, terrainNavExclusions)", self.open_world_builder)

    def test_editor_metadata_and_quarantine_boundaries_are_preserved(self):
        self.assertIn("python scripts/audit_unity_structure.py", self.workflow)
        self.assertIn("python scripts/validate_repo.py --strict-production", self.workflow)
        self.assertIn("find Assets -type f -name '*.meta' -print0", self.workflow)
        self.assertIn("Assets/Generated/RedBayRealism", self.workflow)
        self.assertIn("Assets/Generated/RedBayPropPack", self.workflow)
        self.assertIn("Assets/Generated/RedBayChapter01Source", self.workflow)
        self.assertIn("Assets/Generated/RedBaySatellitePanelCandidate", self.workflow)
        self.assertIn("Assets/Resources/World/RedBay", self.workflow)
        self.assertIn("Quarantined external source assets must never be promoted", self.workflow)
        self.assertIn("AssetStaging/SourceAssets", self.workflow)


if __name__ == "__main__":
    unittest.main()
