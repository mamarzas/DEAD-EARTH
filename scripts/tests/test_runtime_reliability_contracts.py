import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def source(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


class RuntimeReliabilityContractTests(unittest.TestCase):
    def test_ai_world_memory_and_actor_stress_subscribe_to_one_canonical_acoustic_stream(self):
        for relative in (
            "Assets/Scripts/Combat/EnemyCombatBrain.cs",
            "Assets/Scripts/World/WorldConsequenceRuntime.cs",
            "Assets/Scripts/Characters/ActorEnvironmentProbe.cs",
        ):
            with self.subTest(path=relative):
                content = source(relative)
                self.assertIn("AcousticStimulusBus.Emitted +=", content)
                self.assertIn("AcousticStimulusBus.Emitted -=", content)
                self.assertNotIn("PerceptionNoiseBus.Emitted", content)
                self.assertNotIn("CombatNoiseBus.AcousticEmitted", content)
                self.assertNotIn("CombatNoiseBus.NoiseEmitted", content)

    def test_unified_consequence_strength_preserves_per_source_calibration(self):
        runtime = source("Assets/Scripts/World/WorldConsequenceRuntime.cs")
        self.assertIn("stimulus.Origin == AcousticStimulusOrigin.CharacterPerception", runtime)
        self.assertIn("? 45f : 55f", runtime)
        self.assertIn("WorldConsequenceSignalKind.NoiseHeard, \"noise\", strength, false", runtime)

    def test_legacy_noise_facades_forward_through_one_canonical_validation_path(self):
        canonical = source("Assets/Scripts/Audio/AcousticStimulusBus.cs")
        self.assertIn("MaximumAudibleRadiusMeters = 150f", canonical)
        self.assertIn("public static bool TryEmit(", canonical)
        for relative in (
            "Assets/Scripts/Characters/PerceptionNoiseBus.cs",
            "Assets/Scripts/Combat/CombatNoiseBus.cs",
        ):
            with self.subTest(path=relative):
                content = source(relative)
                self.assertIn("AcousticStimulusBus.TryEmit(", content)
                self.assertNotIn("Mathf.Clamp(radius", content)
                self.assertNotIn("Mathf.Clamp(audibleRadius", content)

        tests = source("Assets/Tests/EditMode/RuntimeReliabilityRegressionTests.cs")
        self.assertIn("LegacyPerceptionAndCombatAdaptersPublishExactlyOneCanonicalStimulus", tests)

    def test_perception_compatibility_bus_is_only_a_canonical_adapter(self):
        bus = source("Assets/Scripts/Characters/PerceptionNoiseBus.cs")
        self.assertIn("AcousticStimulusBus.TryEmit(", bus)
        self.assertIn("Emitted?.Invoke(new Stimulus(", bus)
        self.assertNotIn("Mathf.Clamp(radius", bus)
        self.assertNotIn("IsFinite(", bus)

    def test_combat_compatibility_bus_is_only_a_canonical_adapter(self):
        bus = source("Assets/Scripts/Combat/CombatNoiseBus.cs")
        self.assertIn("AcousticStimulusBus.TryEmit(", bus)
        self.assertIn("NoiseEmitted?.Invoke", bus)
        self.assertIn("AcousticEmitted?.Invoke", bus)
        self.assertNotIn("Mathf.Clamp(audibleRadius", bus)
        self.assertNotIn("IsFinite(", bus)

    def test_settings_debounce_uses_realtime_and_flushes_on_destroy(self):
        settings = source("Assets/Scripts/Settings/GameSettingsService.cs")
        self.assertIn("WaitForSecondsRealtime(0.35f)", settings)
        self.assertIn("pendingSaveRoutine = StartCoroutine(SaveAfterRealtimeDelay())", settings)
        tail = settings[settings.index("private void OnDestroy()"):]
        self.assertIn("Save();", tail)
        self.assertLess(tail.index("Save();"), tail.index("Instance = null"))

    def test_enemy_patrol_ids_are_deduplicated(self):
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        self.assertIn("Array.IndexOf(ids, enemyPatrolId) >= 0", actor)
        self.assertIn("Array.IndexOf(ids, enemyPatrolId)", actor)

    def test_settings_owner_flushes_dirty_values_when_component_is_disabled(self):
        settings = source("Assets/Scripts/Settings/GameSettingsService.cs")
        self.assertIn("private bool settingsDirty;", settings)
        schedule_start = settings.index("private void ScheduleSave()")
        schedule_end = settings.index("public void SaveAndApply()", schedule_start)
        schedule = settings[schedule_start:schedule_end]
        self.assertIn("if (!Application.isPlaying || !isActiveAndEnabled)", schedule)
        self.assertIn("Save();", schedule)
        start = settings.index("private void OnDisable()")
        end = settings.index("private void OnDestroy()", start)
        disable = settings[start:end]
        self.assertIn("if (Instance == this && settingsDirty)", disable)
        self.assertIn("Save();", disable)
        self.assertIn("stream.Flush(true)", settings)
        playmode = source("Assets/Tests/PlayMode/LandingIntegration.cs")
        self.assertIn("DirtySettingsFlushWhenServiceComponentIsDisabled", playmode)

    def test_settings_pause_persistence_has_an_end_to_end_playmode_test(self):
        tests = source("Assets/Tests/PlayMode/LandingIntegration.cs")
        self.assertIn("SettingsChangesPersistWhileTheGameIsPaused", tests)
        self.assertIn("WaitForSecondsRealtime(0.55f)", tests)
        self.assertIn("dead-earth-settings.json", tests)

    def test_save_schema_golden_fixtures_are_real_versioned_files_with_incremental_fields(self):
        for version in range(1, 7):
            relative = "Assets/Tests/Fixtures/SaveSchema/v" + str(version) + ".json"
            with self.subTest(version=version):
                path = ROOT / relative
                self.assertTrue(path.is_file(), "Missing committed fixture: " + relative)
                data = json.loads(path.read_text(encoding="utf-8"))
                self.assertEqual(version, data["schemaVersion"])
                self.assertEqual(["forest.map"], data["campaignObjectiveIds"])
                self.assertEqual(["patrol.alpha"], data["clearedPatrolIds"])
                self.assertEqual(["medkit"], data["inventoryItemIds"])
                self.assertEqual([2], data["inventoryQuantities"])
                self.assertEqual(version >= 3, "unlockedWeaponIds" in data)
                self.assertEqual(version >= 4, "worldMemory" in data)
                self.assertEqual(version >= 5, "worldConsequences" in data)
                self.assertEqual(version >= 6, "hasSurvivalState" in data)

    def test_acoustic_and_save_migration_editmode_regressions_are_registered(self):
        tests = source("Assets/Tests/EditMode/RuntimeReliabilityRegressionTests.cs")
        self.assertIn("CanonicalBusRejectsNonFiniteAndNonPositiveStimuli", tests)
        self.assertIn("CanonicalBusClampsEveryValidStimulusToTheSharedHearingBudget", tests)
        self.assertIn("GoldenSchemaFixturesMigrateToCurrentVersionWithoutLosingExistingProgress", tests)
        self.assertIn("MismatchedInventoryArraysAreSafelyTruncatedToTheCommonLength", tests)
        self.assertIn("FutureAndInvalidSchemasAreRejected", tests)

    def test_save_immediate_marks_direct_mutations_dirty_without_prior_debounce(self):
        save = source("Assets/Scripts/Save/AdventureSaveSystem.cs")
        start = save.index("public void SaveImmediate()")
        end = save.index("public static void SaveCurrentImmediate()", start)
        immediate = save[start:end]
        self.assertIn("if (NewerSavePresent) return;", immediate)
        self.assertIn("saveDirty = true;", immediate)
        self.assertIn("saveRevision++;", immediate)
        self.assertIn("FlushPendingSave();", immediate)
        self.assertLess(immediate.index("saveDirty = true;"),
                        immediate.index("FlushPendingSave();"))

    def test_campaign_save_owner_flushes_dirty_revisions_when_disabled_without_duplicate_snapshot(self):
        save = source("Assets/Scripts/Save/AdventureSaveSystem.cs")
        self.assertIn("bool saveDirty;", save)
        self.assertIn("long saveRevision;", save)
        self.assertIn("latestQueuedSaveRevision == saveRevision", save)
        start = save.index("void FlushPendingSave()")
        end = save.index("void QueueSaveSnapshot()", start)
        flush = save[start:end]
        self.assertIn("pendingSaveWrite.IsCompleted", flush)
        self.assertIn("WaitForPendingSaveWrite()", flush)
        self.assertIn("if (saveDirty)", flush)

        disable_start = save.index("void OnDisable()")
        destroy_start = save.index("void OnDestroy()", disable_start)
        disable = save[disable_start:destroy_start]
        self.assertIn("if (Instance == this)", disable)
        self.assertIn("FlushPendingSave();", disable)

    def test_campaign_save_is_coalesced_written_off_thread_and_flushed_before_load_or_delete(self):
        save = source("Assets/Scripts/Save/AdventureSaveSystem.cs")
        self.assertIn("WaitForSecondsRealtime(0.65f)", save)
        self.assertIn("Task.Run(() =>", save)
        self.assertIn("JsonUtility.ToJson(Current, false)", save)
        self.assertIn("file.Flush(true)", save)
        self.assertIn("void WriteSavePayload(byte[] payload", save)
        writer_start = save.index("static void WriteSavePayload(byte[] payload")
        writer_end = save.index("static void ReplaceWithRollback", writer_start)
        writer = save[writer_start:writer_end]
        self.assertNotIn("SavePath", writer)
        self.assertIn("string savePath", writer)
        load_start = save.index("public void Load()")
        load_end = save.index("bool TryLoadFile", load_start)
        load = save[load_start:load_end]
        self.assertLess(load.index("WaitForPendingSaveWrite();"), load.index("TryLoadFile(SavePath)"))
        delete_start = save.index("public static bool DeleteSave()")
        delete_end = save.index("static bool IsFinite", delete_start)
        delete = save[delete_start:delete_end]
        self.assertLess(delete.index("WaitForPendingSaveWrite();"), delete.index("File.Delete(paths[i])"))
        self.assertIn("void OnApplicationPause(bool paused)", save)
        self.assertIn("void OnApplicationQuit()", save)

    def test_critical_campaign_and_inventory_mutations_use_immediate_durable_saves(self):
        save = source("Assets/Scripts/Save/AdventureSaveSystem.cs")
        start = save.index("public void SaveImmediate()")
        end = save.index("public static void SaveCurrentImmediate()", start)
        self.assertIn("FlushPendingSave();", save[start:end])
        immediate_save_tokens = (
            "SaveCurrentImmediate()",
            "SaveImmediate()",
        )
        for relative in (
            "Assets/Scripts/Story/CampaignDirector.cs",
            "Assets/Scripts/Story/EchoTraceInteractable.cs",
            "Assets/Scripts/Story/Mission0101EvidenceClue.cs",
            "Assets/Scripts/World/WorldConsequenceInteractable.cs",
            "Assets/Scripts/Story/QuietLanding.cs",
            "Assets/Scripts/Save/PlayerCheckpointController.cs",
            "Assets/Scripts/Characters/FieldActor.cs",
            "Assets/Scripts/Save/CheckpointInteractable.cs",
            "Assets/Scripts/Survival/SurvivalSystem.cs",
            "Assets/Scripts/Progression/WeaponProgression.cs",
        ):
            with self.subTest(path=relative):
                content = source(relative)
                self.assertTrue(any(token in content for token in immediate_save_tokens),
                    "Critical path must use a durable save entry point: " + relative)

        # These two transfers deliberately persist through the single Changed event,
        # after their stable world-action IDs and inventory/weapon state have all changed.
        loot = source("Assets/Scripts/Interaction/WorldLootPickup.cs")
        self.assertLess(loot.index("save.TryCollectWorldLoot(pickupId)"),
                        loot.index("owner.Inventory.Add(itemId, Quantity)"))
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        self.assertIn("Inventory.Changed += PersistInventory", actor)
        self.assertIn("AdventureSaveSystem.SaveCurrentImmediate();", actor)
        cache = source("Assets/Scripts/Survival/AdaptiveSupplyCache.cs")
        self.assertIn("actor.Inventory.AddBatch(", cache)
        self.assertIn("Inventory.Changed", cache)

    def test_new_campaign_resets_all_campaign_scoped_ids_inventory_and_world_revision(self):
        director = source("Assets/Scripts/Story/CampaignDirector.cs")
        start = director.index("public void StartCampaign()")
        end = director.index("public void BeginMission", start)
        reset = director[start:end]
        for field in (
            "clearedPatrolIds",
            "discoveredTraceIds",
            "completedQuestIds",
            "collectedWorldLootIds",
            "completedWorldActionIds",
            "inventoryItemIds",
            "inventoryQuantities",
            "campaignObjectiveIds",
            "campaignChoiceIds",
            "campaignOptionAIds",
            "campaignRadioBeatIds",
            "campaignDialogueBeatIds",
            "campaignEvidenceIds",
        ):
            with self.subTest(field=field):
                self.assertIn(field + " = ", reset)
        self.assertIn("WeaponProgression.ResetForNewCampaign(d)", reset)
        self.assertIn("d.campaignWorldScaleRevision = 0", reset)
        self.assertIn("d.hasCheckpoint = false", reset)
        self.assertIn("d.hasPlayerPosition = false", reset)

    def test_enemy_combat_brain_uses_pure_tested_perception_and_search_rules(self):
        brain = source("Assets/Scripts/Combat/EnemyCombatBrain.cs")
        rules = source("Assets/Scripts/Combat/EnemyCombatDecisionRules.cs")
        for method in (
            "HasConfirmedVisualContact",
            "ShouldEnterSuspicious",
            "ShouldConsumeSquadIntel",
            "ShouldReturnToPatrolFromSuspicion",
            "ShouldBeginSearch",
            "ShouldFinishSearch",
            "IsLineOfSightClear",
        ):
            with self.subTest(method=method):
                self.assertIn("EnemyCombatDecisionRules." + method + "(", brain)
                self.assertIn("public static bool " + method + "(", rules)

        tests = source("Assets/Tests/EditMode/RuntimeReliabilityRegressionTests.cs")
        self.assertIn("public sealed class EnemyCombatDecisionRulesTests", tests)
        self.assertIn("DirectVisualEngagementAndDeadAgentsCannotConsumeDelayedSquadIntel", tests)
        self.assertIn("InvestigationAndSearchRespectMemoryExpiryAndConfidenceThresholds", tests)
        self.assertIn("SaturatedOrObstructedSightRayNeverCountsAsClear", tests)

    def test_enemy_ai_fails_closed_when_nonalloc_line_of_sight_buffer_is_saturated(self):
        brain = source("Assets/Scripts/Combat/EnemyCombatBrain.cs")
        self.assertIn("out bool bufferSaturated", brain)
        self.assertIn("bufferSaturated = true;", brain)
        self.assertIn("out RaycastHit hit, out bool bufferSaturated", brain)
        self.assertIn("EnemyCombatDecisionRules.IsLineOfSightClear(", brain)
        rules = source("Assets/Scripts/Combat/EnemyCombatDecisionRules.cs")
        self.assertIn("!raycastBufferSaturated && (!hitFound || hitBelongsToTarget)", rules)

    def test_enemy_health_scaling_preserves_current_health_fraction(self):
        health = source("Assets/Scripts/Combat/HealthComponent.cs")
        self.assertIn("float healthRatio = maximumHealth > 0f", health)
        self.assertIn("CurrentHealth / maximumHealth", health)
        self.assertIn("CurrentHealth = refill ? maximumHealth : healthRatio * maximumHealth", health)
        tests = source("Assets/Tests/EditMode/RuntimeReliabilityRegressionTests.cs")
        self.assertIn("NonRefillMaximumHealthChangesPreserveNormalizedHealth", tests)

    def test_direct_visual_engagement_ignores_delayed_squad_intel(self):
        brain = source("Assets/Scripts/Combat/EnemyCombatBrain.cs")
        start = brain.index("private void ConsumeSquadIntel()")
        end = brain.index("private float CurrentMemoryConfidence()", start)
        consume = brain[start:end]
        self.assertIn("EnemyCombatDecisionRules.ShouldConsumeSquadIntel(", consume)
        self.assertLess(consume.index("ShouldConsumeSquadIntel("),
                        consume.index("squad.TryConsumeIntel"))
        rules = source("Assets/Scripts/Combat/EnemyCombatDecisionRules.cs")
        self.assertIn("!isDead && !(isEngaged && hasVisualContact)", rules)

    def test_quiet_landing_campaign_events_are_owned_across_enable_disable_cycles(self):
        controller = source("Assets/Scripts/Story/QuietLanding.cs")
        self.assertIn("void OnEnable()", controller)
        self.assertIn("void OnDisable()", controller)
        self.assertIn("bool runtimeEventsInitialized;", controller)
        self.assertIn("bool runtimeEventsSubscribed;", controller)

        subscribe_start = controller.index("void SubscribeRuntimeEvents()")
        unsubscribe_start = controller.index("void UnsubscribeRuntimeEvents()", subscribe_start)
        awake_start = controller.index("void Awake()")
        subscribe = controller[subscribe_start:unsubscribe_start]
        unsubscribe = controller[unsubscribe_start:awake_start]
        for event in (
            "ChoiceRequested",
            "DialogueRequested",
            "RadioRequested",
            "ObjectiveCompleted",
            "MissionReadyToAdvance",
            "CalloutRaised",
            "Discovered",
        ):
            with self.subTest(event=event):
                self.assertIn(event + " +=", subscribe)
                self.assertIn(event + " -=", unsubscribe)

        self.assertIn("if (!runtimeEventsInitialized || runtimeEventsSubscribed)", subscribe)
        self.assertIn("if (!runtimeEventsSubscribed)", unsubscribe)
        self.assertIn("runtimeEventsInitialized = true", controller)
        self.assertIn("SubscribeRuntimeEvents();", controller)
        self.assertIn("UnsubscribeRuntimeEvents();", controller)

    def test_quiet_landing_journal_view_is_extracted_without_taking_progression_ownership(self):
        controller = source("Assets/Scripts/Story/QuietLanding.cs")
        start = controller.index("void Journal()")
        end = controller.index("\n        }", start) + len("\n        }")
        journal = controller[start:end]
        self.assertIn("QuietLandingJournalView.Render(", journal)
        self.assertIn("Begin(Page.Journal)", journal)
        self.assertNotIn("ui.Label(", journal)
        self.assertNotIn("ui.Action(", journal)

        view = source("Assets/Scripts/Story/QuietLandingJournalView.cs")
        self.assertIn("internal static class QuietLandingJournalView", view)
        self.assertIn("CampaignDirector director", view)
        self.assertIn("AdventureSaveSystem save", view)
        self.assertIn("director.IsObjectiveComplete(objectiveId)", view)
        self.assertIn("save.HasDiscoveredTrace(trace.TraceId)", view)
        self.assertIn("replayTrace?.Invoke(trace, note)", view)
        self.assertNotIn("save.Save", view)
        self.assertNotIn("SaveImmediate", view)
        self.assertNotIn("director.CompleteObjective", view)
        self.assertNotIn("director.AdvanceMission", view)

    def test_quiet_landing_pause_view_is_presentation_only(self):
        controller = source("Assets/Scripts/Story/QuietLanding.cs")
        start = controller.index("void Pause()")
        end = controller.index("void RestartAtCheckpoint()", start)
        pause = controller[start:end]
        self.assertIn("Begin(Page.Pause)", pause)
        self.assertIn("Capture()", pause)
        self.assertIn('audioBus.Score("Suspense", "Coast")', pause)
        self.assertIn("QuietLandingPauseView.Render(", pause)
        self.assertNotIn("ui.Label(", pause)
        self.assertNotIn("ui.Action(", pause)

        view = source("Assets/Scripts/Story/QuietLandingPauseView.cs")
        self.assertIn("internal static class QuietLandingPauseView", view)
        self.assertIn("Action restartCheckpoint", view)
        self.assertIn("Action saveAndExit", view)
        self.assertIn("FieldUI.Night", view)
        self.assertNotIn("SaveImmediate", view)
        self.assertNotIn("CampaignDirector", view)
        self.assertNotIn("SceneManager.LoadScene", view)

    def test_quiet_landing_debrief_view_keeps_ending_state_in_controller_and_director(self):
        controller = source("Assets/Scripts/Story/QuietLanding.cs")
        start = controller.index("void ShowEndingCard(string endingId)")
        end = controller.index("void SettingsPage()", start)
        ending = controller[start:end]
        self.assertIn("pendingEndingId = endingId ?? string.Empty", ending)
        self.assertIn("Begin(Page.Debrief)", ending)
        self.assertIn("QuietLandingDebriefView.Render(", ending)
        self.assertIn("pendingEndingId, GameSettings.Current.language == \"fa\"", ending)
        self.assertNotIn("ui.Label(", ending)
        self.assertNotIn("ui.Action(", ending)

        view = source("Assets/Scripts/Story/QuietLandingDebriefView.cs")
        self.assertIn("internal static class QuietLandingDebriefView", view)
        self.assertIn("CampaignStoryScriptLibrary.GetEndingTitle", view)
        self.assertIn("CampaignStoryScriptLibrary.GetEndingEpilogue", view)
        self.assertIn("Action returnToMenu", view)
        self.assertNotIn("SaveImmediate", view)
        self.assertNotIn("AdvanceMission", view)
        self.assertNotIn("CompleteObjective", view)

    def test_field_actor_uses_owned_event_handlers_and_unsubscribes_on_disable(self):
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        self.assertIn("private void OnEnable()", actor)
        self.assertIn("private void OnDisable()", actor)
        self.assertIn("private void OnDestroy()", actor)
        self.assertIn("private void SubscribeRuntimeEvents()", actor)
        self.assertIn("private void UnsubscribeRuntimeEvents()", actor)
        subscribe_start = actor.index("private void SubscribeRuntimeEvents()")
        subscribe_end = actor.index("private void UnsubscribeRuntimeEvents()", subscribe_start)
        self.assertIn("!isActiveAndEnabled", actor[subscribe_start:subscribe_end])

        for event in (
            "Health.Damaged",
            "Health.Died",
            "Inventory.Changed",
            "movement.Stepped",
            "movement.Jumped",
            "movement.Landed",
            "Probe.Interacted",
            "Weapon.Fired",
            "Weapon.ReloadStarted",
            "Weapon.ReloadFinished",
            "Brain.Shot",
        ):
            with self.subTest(event=event):
                self.assertIn(event + " += ", actor)
                self.assertIn(event + " -= ", actor)

        self.assertNotIn("Health.Died+=()=>", actor)
        self.assertNotIn("Health.Damaged+=", actor.replace("Health.Damaged += OnHealthDamaged;", ""))
        self.assertNotIn("movement.Stepped+=", actor)
        self.assertNotIn("Weapon.Fired+=", actor)

    def test_legacy_inventory_migration_captures_items_before_durable_save(self):
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        start = actor.index("void MigrateLegacyMedicalChoiceToPhysicalInventory()")
        end = actor.index("void PersistInventory()", start)
        migration = actor[start:end]
        self.assertLess(migration.index("Inventory.Capture("),
                        migration.index("saveSystem.SaveImmediate()"))
        self.assertIn("saveSystem.TryCollectWorldLoot", migration)
        self.assertIn("saveSystem.TryCompleteWorldAction", migration)

    def test_inventory_commit_captures_matching_health_and_weapon_state_safely(self):
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        start = actor.index("void PersistInventory()")
        end = actor.index("private void RefreshNeuroBodyInputs()", start)
        persist = actor[start:end]
        self.assertLess(persist.index("Snapshot();"), persist.index("Inventory.Capture("))
        self.assertLess(persist.index("Inventory.Capture("),
                        persist.index("AdventureSaveSystem.SaveCurrentImmediate();"))

        start = actor.index("public void Snapshot()")
        end = actor.index("public void Heal()", start)
        snapshot = actor[start:end]
        self.assertIn("Health == null || !Health.IsAlive", snapshot)
        self.assertIn("!data.hasLoadout || Weapon == null", snapshot)
        self.assertIn("data.vitality = Health.CurrentHealth", snapshot)

    def test_world_consequence_immediate_and_deferred_save_semantics_are_consistent(self):
        runtime = source("Assets/Scripts/World/WorldConsequenceRuntime.cs")
        once_start = runtime.index("public static bool ReportSignalOnce(")
        apply_start = runtime.index("bool ApplySignal(", once_start)
        once = runtime[once_start:apply_start]
        self.assertIn("strength, false, stableId", once)

        apply_end = runtime.index("WorldConsequenceState GetOrCreateRegion", apply_start)
        apply = runtime[apply_start:apply_end]
        self.assertIn("if (saveImmediately) AdventureSaveSystem.SaveCurrentImmediate();", apply)

        # ReportSignalOnce has one owner: the interactable which appends the world-memory
        # provenance event before its single durable commit.
        interactable = source("Assets/Scripts/World/WorldConsequenceInteractable.cs")
        self.assertIn("WorldConsequenceRuntime.ReportSignalOnce(", interactable)
        self.assertIn("WorldMemoryLedger.TryAppendCampaignEvent(", interactable)
        self.assertIn("save.SaveImmediate();", interactable)

        director = source("Assets/Scripts/Story/CampaignDirector.cs")
        self.assertIn("ReportSignal(WorldConsequenceSignalKind.SafehouseSecured, objectiveId, 1f, false)", director)
        self.assertIn("Mathf.Clamp01(survivorsSaved / 3f), false)", director)
        self.assertIn("Mathf.Clamp01(Mathf.Max(1, score) / 3f), false)", director)

    def test_inventory_backed_consumables_have_one_inventory_changed_commit(self):
        survival = source("Assets/Scripts/Survival/SurvivalSystem.cs")
        start = survival.index("public bool ConsumeBattery(int amount)")
        end = survival.index("public void AddStress", start)
        consume = survival[start:end]
        self.assertIn('inventory.Remove("battery-cell", amount)', consume)
        self.assertNotIn("Save(true)", consume)

        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        self.assertIn("Inventory.Changed += PersistInventory", actor)
        self.assertIn("void PersistInventory()", actor)
        self.assertIn("AdventureSaveSystem.SaveCurrentImmediate();", actor)

    def test_non_critical_cinematic_dialogue_persistence_remains_debounced(self):
        director = source("Assets/Scripts/Story/CampaignDirector.cs")
        start = director.index("public void RequestDialogueBeat(string dialogueId)")
        end = director.index("public string ResolveEnding()", start)
        self.assertIn("AdventureSaveSystem.SaveCurrent();", director[start:end])
        self.assertNotIn("SaveCurrentImmediate()", director[start:end])

    def test_editor_tooling_isolated_in_editor_only_assembly(self):
        tree = source("Assets/Editor/DeadEarth.Editor.asmdef")
        self.assertIn('"name": "DeadEarth.Editor"', tree)
        self.assertIn('"DeadEarth.Runtime"', tree)
        self.assertIn('"Unity.RenderPipelines.Universal.Runtime"', tree)
        field_build = source("Assets/Editor/FieldBuild.cs")
        self.assertIn("UniversalRenderPipelineAsset", field_build)
        self.assertIn("using UnityEngine.Rendering.Universal;", field_build)
        self.assertIn('"includePlatforms": [', tree)
        self.assertIn('"Editor"', tree)

        runtime = source("Assets/Scripts/DeadEarth.Runtime.asmdef")
        self.assertNotIn("DeadEarth.Editor", runtime)

        # The loopback inspection bridge is deliberately nested under Assets/Editor,
        # guarded by UNITY_EDITOR, and therefore belongs to the Editor-only assembly.
        bridge = source("Assets/Editor/ChatGPTUnityBridge/UnityEditorBridge.cs")
        self.assertIn("#if UNITY_EDITOR", bridge)
        self.assertIn("using UnityEditor;", bridge)

        from pathlib import Path
        editor_cs = list((ROOT / "Assets" / "Editor").rglob("*.cs"))
        self.assertEqual(35, len(editor_cs),
            "Update this assertion when an Editor script is intentionally added or moved.")

    def test_hud_layout_rejects_non_finite_profile_and_playerprefs_values(self):
        item = source("Assets/Scripts/Input/MobileHudLayoutItem.cs")
        self.assertIn("IsFinite(x) && IsFinite(y)", item)
        self.assertIn("if (!IsFinite(scale)) scale = 1f;", item)
        self.assertIn("if (!IsFinite(opacity)) opacity = 1f;", item)
        self.assertIn("!IsFinite(scale) || !IsFinite(opacity)", item)
        tests = source("Assets/Tests/EditMode/RuntimeReliabilityRegressionTests.cs")
        self.assertIn("NonFiniteSavedAndAppliedValuesCannotPoisonRectTransform", tests)

    def test_landing_island_teardown_is_idempotent_and_releases_streamed_ownership(self):
        island = source("Assets/Scripts/World/LandingIsland.cs")
        self.assertIn("bool disposed;", island)
        for signature in ("public void Show(float z)", "private void LoadSector(",
                          "public void ActivateNavigation()", "public void Dispose()"):
            start = island.index(signature)
            body = island[start:island.index("\n        }", start) + len("\n        }")]
            self.assertIn("disposed", body)

        start = island.index("public void Dispose()")
        dispose = island[start:]
        self.assertIn("if (disposed) return;", dispose)
        self.assertLess(dispose.index("UnloadSector(sectorIndex)"),
                        dispose.index("Models.Dispose();"))
        self.assertIn("buildToObserve.completed += _ => DestroyOwned(navMeshToDestroy);", dispose)
        self.assertIn("if (active.valid)", dispose)
        self.assertIn("active.Remove()", dispose)
        self.assertIn("outpostMaterials.Clear()", dispose)
        self.assertIn("surfaces.Clear()", dispose)
        self.assertIn("sectors.Clear()", dispose)
        self.assertIn("activePropsBySector.Clear()", dispose)
        self.assertIn("Models.Dispose();", dispose)

    def test_sector_streaming_has_a_playmode_residency_and_disposal_stress_case(self):
        tests = source("Assets/Tests/PlayMode/LandingIntegration.cs")
        self.assertIn("LandingIslandStreamsSectorsWithinBudgetAndDisposesIdempotently", tests)
        self.assertIn("CampaignMissionWorldProfileLibrary.Find(\"01-02\")", tests)
        self.assertIn("island.Show(island.MapPosition(props[i].Location).z)", tests)
        self.assertIn("Assert.LessOrEqual(island.ActiveSectorCount, 7", tests)
        self.assertIn("island.Dispose();\n                island.Dispose();", tests)
        self.assertIn("Assert.AreEqual(0, island.ActivePropCount)", tests)
        self.assertIn("Assert.IsFalse(island.NavigationAvailable)", tests)

    def test_landing_island_does_not_destroy_authored_outpost_when_disposed(self):
        island = source("Assets/Scripts/World/LandingIsland.cs")
        start = island.index("public void Dispose()")
        dispose = island[start:]
        self.assertIn("if (ownsIndustrialOutpost)", dispose)
        self.assertIn("DestroyOwned(industrialOutpost)", dispose)
        self.assertIn("industrialOutpost.SetActive(true)", dispose)
        self.assertIn("ownsIndustrialOutpost = false", dispose)

    def test_legacy_model_reader_validates_binary_ranges_hierarchy_and_animation_indices(self):
        reader = source("Assets/Scripts/World/FieldModels.cs")
        self.assertIn("bytes[0] != (byte)'g'", reader)
        self.assertIn("BitConverter.ToInt32(bytes, 4) != 2", reader)
        self.assertIn("0x4E4F534A", reader)
        self.assertIn("0x004E4942", reader)
        self.assertIn("binaryEnd > declaredLength", reader)
        self.assertIn("view.byteOffset < 0 || view.byteLength <= 0", reader)
        self.assertIn("end > binaryEnd", reader)
        self.assertIn("System.Buffer.BlockCopy(bytes, offset, values, 0, view.byteLength)", reader)
        self.assertIn("node.mesh >= doc.meshes.Length", reader)
        self.assertIn("Model node hierarchy contains a cycle", reader)
        self.assertIn("Model hierarchy contains a disconnected node", reader)
        self.assertIn("channel.target.node >= doc.nodes.Length", reader)
        self.assertIn("values.Length != times.Length * axes", reader)
        self.assertIn("float.IsNaN(values[i]) || float.IsInfinity(values[i])", reader)
        self.assertIn("decodedBuffers.TryGetValue(index, out float[] cached)", reader)
        self.assertIn("decodedBuffers.Add(index, values)", reader)





if __name__ == "__main__":
    unittest.main()
