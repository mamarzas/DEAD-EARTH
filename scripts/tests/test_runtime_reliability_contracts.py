import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def source(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


class RuntimeReliabilityContractTests(unittest.TestCase):
    def test_perception_bus_rejects_non_finite_data_and_clamps_hearing_radius(self):
        bus = source("Assets/Scripts/Characters/PerceptionNoiseBus.cs")
        self.assertIn("IsFinite(position.x)", bus)
        self.assertIn("IsFinite(position.y)", bus)
        self.assertIn("IsFinite(position.z)", bus)
        self.assertIn("IsFinite(radius)", bus)
        self.assertIn("MaximumAudibleRadius = 150f", bus)
        self.assertIn("Mathf.Clamp(radius, 0f, MaximumAudibleRadius)", bus)

    def test_combat_bus_applies_the_same_finite_radius_budget(self):
        bus = source("Assets/Scripts/Combat/CombatNoiseBus.cs")
        self.assertIn("IsFinite(position.x)", bus)
        self.assertIn("IsFinite(position.y)", bus)
        self.assertIn("IsFinite(position.z)", bus)
        self.assertIn("IsFinite(audibleRadius)", bus)
        self.assertIn("Mathf.Clamp(audibleRadius, 0f, 150f)", bus)

    def test_settings_debounce_uses_realtime_and_flushes_on_destroy(self):
        settings = source("Assets/Scripts/Settings/GameSettingsService.cs")
        self.assertIn("WaitForSecondsRealtime(0.35f)", settings)
        self.assertIn("pendingSaveRoutine = StartCoroutine(SaveAfterRealtimeDelay())", settings)
        tail = settings[settings.index("private void OnDestroy()"):]
        self.assertIn("Save();", tail)
        self.assertLess(tail.index("Save();"), tail.index("Instance = null"))

    def test_enemy_patrol_ids_are_deduplicated(self):
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        self.assertIn("Array.IndexOf(ids, setup.id) < 0", actor)

    def test_settings_pause_persistence_has_an_end_to_end_playmode_test(self):
        tests = source("Assets/Tests/PlayMode/LandingIntegration.cs")
        self.assertIn("SettingsChangesPersistWhileTheGameIsPaused", tests)
        self.assertIn("WaitForSecondsRealtime(0.55f)", tests)
        self.assertIn("dead-earth-settings.json", tests)

    def test_acoustic_and_save_migration_editmode_regressions_are_registered(self):
        tests = source("Assets/Tests/EditMode/RuntimeReliabilityRegressionTests.cs")
        self.assertIn("NonFiniteAndNonPositiveStimuliAreRejected", tests)
        self.assertIn("FiniteStimuliAreClampedToTheSharedHearingBudget", tests)
        self.assertIn("SupportedSchemaVersionsRetainCampaignAndInventoryProgress", tests)
        self.assertIn("MismatchedInventoryArraysAreSafelyTruncatedToTheCommonLength", tests)
        self.assertIn("FutureAndInvalidSchemasAreRejected", tests)

    def test_campaign_save_is_coalesced_written_off_thread_and_flushed_before_load_or_delete(self):
        save = source("Assets/Scripts/Save/AdventureSaveSystem.cs")
        self.assertIn("WaitForSecondsRealtime(0.65f)", save)
        self.assertIn("Task.Run(() =>", save)
        self.assertIn("JsonUtility.ToJson(Current, false)", save)
        self.assertIn("file.Flush(true)", save)
        self.assertIn("void WriteSavePayload(byte[] payload", save)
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



if __name__ == "__main__":
    unittest.main()
