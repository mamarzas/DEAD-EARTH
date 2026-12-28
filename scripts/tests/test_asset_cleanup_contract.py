import json
import pathlib
import re
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]


class RepositoryCleanupContractTests(unittest.TestCase):
    def test_duplicate_and_bulk_intake_roots_are_absent(self):
        for relative in ("DEAD-EARTH", "IMPORT_EXTRACTED", "SourceIntake"):
            with self.subTest(path=relative):
                self.assertFalse((ROOT / relative).exists())

    def test_retired_low_poly_quarantine_is_absent(self):
        self.assertFalse((ROOT / "ArtSource" / "Quarantine" / "LowPolyWeaponCandidates").exists())

    def test_legacy_red_bay_builder_is_absent_and_current_builder_exists(self):
        self.assertFalse((ROOT / "Assets" / "Editor" / "RedBayTerrainBuilder.cs").exists())
        self.assertTrue((ROOT / "Assets" / "Editor" / "RedBayOpenWorldBuilder.cs").is_file())

    def test_all_campaign_weapon_visual_references_resolve_to_glb_payloads(self):
        expected = {
            "ViperSMG": "q-guns50-submachinegun-1",
            "Breach12": "q-guns50-shotgun-1",
            "SentinelAR": "q-guns50-assaultrifle2-1",
            "Longwatch": "q-guns50-sniperrifle-1",
        }
        weapons = ROOT / "Assets" / "Resources" / "Weapons"
        models = ROOT / "Assets" / "Resources" / "Models" / "Imported" / "Weapons"
        for weapon_id, model_key in expected.items():
            with self.subTest(weapon=weapon_id):
                text = (weapons / f"{weapon_id}.asset").read_text(encoding="utf-8")
                self.assertRegex(
                    text,
                    r"(?m)^\s*visualModelName:\s*" + re.escape(model_key) + r"\s*$",
                    msg=f"{weapon_id} lost its assigned visual model key",
                )
                payload = models / f"{model_key}.glb"
                self.assertTrue(payload.is_file(), f"Missing runtime model: {payload}")
                self.assertEqual(payload.read_bytes()[:4], b"glTF")

    def test_red_bay_generated_sfx_installer_pins_match_the_source_archive(self):
        installer = (ROOT / "Assets" / "Editor" / "RedBayGeneratedSfxInstaller.cs").read_text(encoding="utf-8")
        pattern = (
            r'new SfxSpec\\(\\s*"([^"]+)",\\s*"([^"]+)",\\s*"([^"]+)",'
            r'\\s*"([^"]+)",\\s*"([0-9a-f]+)",\\s*[0-9.]+f\\s*\\)'
        )
        specs = re.findall(pattern, installer)
        expected_hashes = {
            "DE_EchoTrace_Pulse.wav": "3dddd41bed84fcb4e95c12f5262723cd8bbb3e2fb710323a379e15365db2c0b8",
            "DE_ThreeImpulse_Signal.wav": "fdb376ae2fd8a0d214a40c1292763e24e2ce7d5b80720ac95ee1dc44b03c10d8",
            "DE_Radio_CarrierLost.wav": "2a4171d7a27a5db2564eba614961be0b5f4152e8a9c396605b831a46548c464e",
            "DE_Evidence_Seal.wav": "55173751700994aab29d2d3a94ef82b38e1f9f59e84f3a7423f2b0f924ba4d3c",
            "DE_Quarantine_Gate.wav": "e2ce659f92e1f23460f918145b5876032536dcdcca3965ca75d36d48eced6dcb",
            "DE_Relay_PowerOn.wav": "e36baf1b36a20a111bd68bf9041cb85cf16da0ac77259bdc8201be84f26ec958",
        }
        self.assertEqual(len(specs), 6, "The installer must pin all six Red Bay SFX masters.")
        manifest_path = ROOT / "Assets" / "Resources" / "Audio" / "DEAD-EARTH_AUDIO" / "audio_manifest.json"
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        entries = {item["id"]: item for item in manifest["entries"]}
        for event_id, filename, resources_path, bus, digest in specs:
            with self.subTest(asset=filename):
                self.assertEqual(len(digest), 64, f"Malformed SHA-256 pin for {filename}")
                self.assertEqual(digest, expected_hashes[filename], f"Source archive checksum drift for {filename}")
                self.assertIn(event_id, entries)
                self.assertEqual(entries[event_id]["resourcesPath"], resources_path)
                self.assertEqual(entries[event_id]["bus"], bus)

    def test_runtime_loader_uses_the_imported_weapon_resource_path(self):
        source = (ROOT / "Assets" / "Scripts" / "World" / "FieldModels.cs").read_text(encoding="utf-8")
        self.assertIn('Resources.Load<GameObject>("Models/Imported/Weapons/" + name)', source)

    def test_destructive_red_bay_builders_use_the_fail_closed_editor_guard(self):
        guard = ROOT / "Assets" / "Editor" / "EditorDestructiveOperationGuard.cs"
        self.assertTrue(guard.is_file())
        guard_source = guard.read_text(encoding="utf-8")
        self.assertIn("DEAD_EARTH_DISABLE_DESTRUCTIVE_EDITOR_OPERATIONS", guard_source)
        for relative in (
            "Assets/Editor/RedBayOpenWorldBuilder.cs",
            "Assets/Editor/RedBayRealismAssetBuilder.cs",
            "Assets/Editor/RedBayChapter01HeroAssetBuilder.cs",
            "Assets/Editor/ShoreLandingArtPassBuilder.cs",
        ):
            with self.subTest(path=relative):
                builder = (ROOT / relative).read_text(encoding="utf-8")
                self.assertIn("EditorDestructiveOperationGuard.Confirm", builder)

    def test_scene_installers_offer_to_save_modified_scenes_before_opening_chapter01(self):
        for relative in (
            "Assets/Editor/RedBayOpenWorldBuilder.cs",
            "Assets/Editor/ShoreLandingArtPassBuilder.cs",
        ):
            with self.subTest(path=relative):
                builder = (ROOT / relative).read_text(encoding="utf-8")
                self.assertIn("EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()", builder)

    def test_red_bay_detail_pass_install_confirms_scene_and_prefab_replacement(self):
        builder = (ROOT / "Assets" / "Editor" / "RedBayRealismAssetBuilder.cs").read_text(encoding="utf-8")
        start = builder.index("public static void InstallDetailPassIntoChapter01()")
        end = builder.index("private static void BuildSurfaceLibrary()", start)
        install = builder[start:end]
        self.assertIn("EditorDestructiveOperationGuard.Confirm", install)
        self.assertIn("SaveCurrentModifiedScenesIfUserWantsTo()", install)
        self.assertIn("scenePath, DressingPrefabPath, worldPrefabPath", install)
        self.assertLess(install.index("EditorDestructiveOperationGuard.Confirm"),
                        install.index("EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single)"))
        self.assertIn("PrefabUtility.SaveAsPrefabAsset(world, worldPrefabPath)", install)

    def test_reality_mask_baker_confirms_scene_mesh_assignments(self):
        builder = (ROOT / "Assets" / "Editor" / "RealityImperfectionBaker.cs").read_text(encoding="utf-8")
        self.assertIn("EditorDestructiveOperationGuard.Confirm", builder)
        self.assertIn("affectedPaths.ToArray()", builder)
        self.assertIn("Source meshes remain unchanged", builder)

    def test_chapter02_blockout_confirms_scene_and_material_replacement(self):
        builder = (ROOT / "Assets" / "Editor" / "QuarantineDocksBlockoutBuilder.cs").read_text(encoding="utf-8")
        self.assertIn("EditorDestructiveOperationGuard.Confirm", builder)
        self.assertIn("OutputScene, MaterialFolder", builder)
        self.assertIn("SaveCurrentModifiedScenesIfUserWantsTo()", builder)

    def test_campaign_scene_builder_preserves_existing_scenes_and_enables_disabled_missions(self):
        builder = (ROOT / "Assets" / "Editor" / "CampaignMissionSceneBuilder.cs").read_text(encoding="utf-8")
        self.assertIn("EditorDestructiveOperationGuard.Confirm", builder)
        self.assertIn("Existing scene contents are never overwritten", builder)
        self.assertIn("if (mission.id != \"01-01\" && !File.Exists(scenePath))", builder)
        self.assertIn("if (!buildScenes[index].enabled)", builder)
        self.assertIn("new EditorBuildSettingsScene(scenePath, true)", builder)
        self.assertIn("EditorBuildSettings.scenes = buildScenes.ToArray()", builder)
        self.assertIn("Build Settings contains duplicate canonical campaign scene entries", builder)
        self.assertNotIn("EditorBuildSettings.scenes = new[]", builder)



    def test_red_bay_hero_validation_confirms_model_importer_metadata_refresh(self):
        builder = (ROOT / "Assets" / "Editor" / "RedBayHeroAssetPipeline.cs").read_text(encoding="utf-8")
        start = builder.index("public static void ValidateSource()")
        end = builder.index('[MenuItem("DEAD-EARTH/Production/Create Red Bay Hero Prefab Wrapper")]', start)
        method = builder[start:end]
        self.assertIn("EditorDestructiveOperationGuard.Confirm", method)
        self.assertIn("activeSourcePath, activeSourcePath + \".meta\"", method)
        self.assertLess(method.index("EditorDestructiveOperationGuard.Confirm"),
                        method.index("AssetDatabase.ImportAsset"))

    def test_ajax_rig_candidate_import_and_prefab_replacement_is_confirmed(self):
        builder = (ROOT / "Assets" / "Editor" / "AjaxRiggedCandidateTools.cs").read_text(encoding="utf-8")
        self.assertIn("EditorDestructiveOperationGuard.Confirm", builder)
        self.assertIn("modelPath, SourcePrefabPath, CandidatePrefabPath, ControllerPath", builder)
        self.assertIn("The active Ajax prefab is read-only", builder)

    def test_zombie_walk_import_confirms_isolated_source_assets_and_preview_scene(self):
        builder = (ROOT / "Assets" / "Editor" / "ZombieWalkTestImporter.cs").read_text(encoding="utf-8")
        self.assertIn("EditorDestructiveOperationGuard.Confirm", builder)
        self.assertIn("SaveCurrentModifiedScenesIfUserWantsTo()", builder)
        self.assertIn("AssetRoot, ModelPath, DiffusePath, NormalPath", builder)
        self.assertIn("ControllerPath, PrefabPath, ScenePath", builder)

    def test_chapter01_source_model_pipeline_confirms_generated_prefab_and_scene_overwrites(self):
        builder = (ROOT / "Assets" / "Editor" / "RedBayChapter01SourceModelPipeline.cs").read_text(encoding="utf-8")
        self.assertIn("EditorDestructiveOperationGuard.Confirm", builder)
        self.assertIn("BuildAffectedPaths(true)", builder)
        self.assertIn("BuildAffectedPaths(false)", builder)
        self.assertIn("InstallIntoChapterSceneInternal()", builder)
        self.assertIn("SaveCurrentModifiedScenesIfUserWantsTo()", builder)
        self.assertIn("collision.Clear()", builder)

    def test_all_remaining_asset_creation_entrypoints_are_confirmed(self):
        cases = {
            "Assets/Editor/RedBayPropPackBuilder.cs": (
                "EditorDestructiveOperationGuard.Confirm",
                "PrefabRoot, MeshRoot, MaterialRoot",
            ),
            "Assets/Editor/RedBayModularPropKitImporter.cs": (
                "EditorDestructiveOperationGuard.Confirm",
                "outputs.ToArray()",
            ),
            "Assets/Editor/CharacterModelPrefabBuilder.cs": (
                "EditorDestructiveOperationGuard.Confirm",
                "missingPrefabPaths.ToArray()",
            ),
            "Assets/Editor/RedBayHeroAssetPipeline.cs": (
                "EditorDestructiveOperationGuard.Confirm",
                "activeSourcePath, PrefabFolder, PrefabPath",
            ),
            "Assets/Editor/PhysiologicalAudioPackInstaller.cs": (
                "EditorDestructiveOperationGuard.Confirm",
                "affectedPaths.ToArray()",
            ),
            "Assets/Editor/RedBayGeneratedSfxInstaller.cs": (
                "EditorDestructiveOperationGuard.Confirm",
                "affectedPaths.ToArray()",
            ),
            "Assets/Editor/DeadEarthAssetBatchBuilder.cs": (
                "EditorDestructiveOperationGuard.Confirm",
                "IconRoot, MusicRoot, SfxRoot",
            ),
        }
        for relative, expected in cases.items():
            with self.subTest(path=relative):
                builder = (ROOT / relative).read_text(encoding="utf-8")
                for token in expected:
                    self.assertIn(token, builder)

    def test_hero_rebuild_does_not_delete_generated_assets_before_central_confirmation(self):
        builder = (ROOT / "Assets" / "Editor" / "RedBayChapter01HeroAssetBuilder.cs").read_text(encoding="utf-8")
        start = builder.index("public static void RebuildAll()")
        end = builder.index('[MenuItem("DEAD-EARTH/Production/Validate Chapter 01 Hero Assets")]', start)
        rebuild = builder[start:end]
        self.assertLess(rebuild.index("EditorDestructiveOperationGuard.Confirm"),
                        rebuild.index("AssetDatabase.DeleteAsset(Root)"))
        self.assertIn("BuildAll();", rebuild)

    def test_actor_embodiment_injection_confirms_and_groups_scene_undo(self):
        builder = (ROOT / "Assets" / "Editor" / "ActorEmbodimentTools.cs").read_text(encoding="utf-8")
        self.assertIn("EditorDestructiveOperationGuard.Confirm", builder)
        self.assertIn("SaveCurrentModifiedScenesIfUserWantsTo()", builder)
        self.assertIn("Undo.IncrementCurrentGroup()", builder)
        self.assertIn("Undo.CollapseUndoOperations(undoGroup)", builder)
        self.assertIn("PrefabUtility.IsPartOfPrefabAsset(actor)", builder)

    def test_satellite_candidate_prefab_creation_is_confirmed(self):
        builder = (ROOT / "Assets" / "Editor" / "RedBayOpenWorldBuilder.cs").read_text(encoding="utf-8")
        start = builder.index("public static void BuildSatellitePanelCandidatePrefab()")
        method = builder[start:]
        self.assertIn("EditorDestructiveOperationGuard.Confirm", method)
        self.assertIn("SatellitePanelSourcePath, SatellitePanelPrefabPath", method)
        self.assertLess(method.index("EditorDestructiveOperationGuard.Confirm"),
                        method.index("AssetDatabase.ImportAsset"))

    def test_generated_audit_report_overwrites_are_confirmed(self):
        for relative in (
            "Assets/Editor/EnemyCharacterProductionPipeline.cs",
            "Assets/Editor/RedBayOpenWorldAudit.cs",
        ):
            with self.subTest(path=relative):
                builder = (ROOT / relative).read_text(encoding="utf-8")
                self.assertIn("EditorDestructiveOperationGuard.Confirm", builder)
        enemy = (ROOT / "Assets" / "Editor" / "EnemyCharacterProductionPipeline.cs").read_text(encoding="utf-8")
        self.assertLess(enemy.index("EditorDestructiveOperationGuard.Confirm"),
                        enemy.index("WriteReport(report)"))
        world = (ROOT / "Assets" / "Editor" / "RedBayOpenWorldAudit.cs").read_text(encoding="utf-8")
        self.assertLess(world.index("EditorDestructiveOperationGuard.Confirm"),
                        world.index("File.WriteAllText(ReportPath"))

    def test_git_lfs_rules_cover_large_model_and_runtime_payload_extensions(self):
        attributes = (ROOT / ".gitattributes").read_text(encoding="utf-8")
        for pattern in ("*.glb", "*.bytes", "*.fbx"):
            with self.subTest(pattern=pattern):
                line = next((entry for entry in attributes.splitlines()
                             if entry.strip().startswith(pattern)), "")
                self.assertIn("filter=lfs", line)
                self.assertIn("diff=lfs", line)
                self.assertIn("merge=lfs", line)

    def test_ci_isolates_quarantined_lfs_and_only_authorizes_android_batch_build(self):
        workflow = (ROOT / ".github" / "workflows" / "unity-ci.yml").read_text(encoding="utf-8")
        # External source packages are quarantined and are not runtime dependencies.
        self.assertNotIn("lfs: true", workflow)
        self.assertGreaterEqual(workflow.count("lfs: false"), 3)
        runtime_hydration = workflow.index('git lfs pull --include="Assets/**"')
        pointer_inventory = workflow.index("lfs_pointer_inventory.py")
        self.assertLess(runtime_hydration, pointer_inventory)
        self.assertIn("lfs_pointer_inventory.py", workflow)

        forensic = (ROOT / ".github" / "workflows" / "asset-forensic-audit.yml").read_text(encoding="utf-8")
        forensic_runtime_hydration = forensic.index('git lfs pull --include="Assets/**"')
        forensic_inventory = forensic.index("Inventory quarantined LFS pointers")
        self.assertLess(forensic_runtime_hydration, forensic_inventory)
        self.assertIn('git lfs pull --include="AssetStaging/SourceAssets/**"', forensic)
        self.assertIn("continue-on-error: true", forensic)

        unity_validation = workflow[workflow.index("unity-validation:"):]
        self.assertIn('git lfs pull --include="Assets/**"', unity_validation)
        self.assertNotIn('git lfs pull --include="AssetStaging/SourceAssets/**"', unity_validation)

        build_start = workflow.index("- name: Build Android development player")
        build_end = workflow.index("- name: Upload Android build", build_start)
        build_step = workflow[build_start:build_end]
        self.assertIn('DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS: "1"', build_step)
        repository_audit = workflow[workflow.index("repository-audit:"):workflow.index("csharp-syntax:")]
        self.assertNotIn("DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS", repository_audit)



if __name__ == "__main__":
    unittest.main()
