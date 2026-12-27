import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def read(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


class CampaignSceneSaveRoutingTests(unittest.TestCase):
    def test_pause_resume_capture_records_the_actual_loaded_campaign_scene(self):
        source = read("Assets/Scripts/Story/QuietLanding.cs")
        start = source.index("void Capture()")
        end = source.index("void OnApplicationPause", start)
        capture = source[start:end]
        self.assertIn("SceneManager.GetActiveScene().name", capture)
        self.assertIn("Save.CapturePlayer(player.transform, activeScene)", capture)
        self.assertNotIn('"Chapter01"', capture)

    def test_objective_checkpoints_are_tagged_with_the_active_scene(self):
        source = read("Assets/Scripts/Story/QuietLanding.cs")
        start = source.index("void FinishTask()")
        end = source.index("void Trace()", start)
        finish = source[start:end]
        self.assertIn("Save.SetCheckpoint(player.transform, SceneManager.GetActiveScene().name, objectiveId)", finish)
        self.assertNotIn('SetCheckpoint(player.transform,"Chapter01"', finish)

    def test_checkpoint_restart_uses_checkpoint_scene_and_rejects_cross_scene_positions(self):
        source = read("Assets/Scripts/Story/QuietLanding.cs")
        start = source.index("void RestartAtCheckpoint()")
        end = source.index("void ShowEndingCard", start)
        restart = source[start:end]
        self.assertIn("ResolveCheckpointScene(", restart)
        self.assertIn("data.checkpointScene", restart)
        self.assertIn("data.lastScene = destinationScene", restart)
        self.assertIn("Flow.LoadChapter(destinationScene)", restart)
        self.assertIn("data.hasPlayerPosition = false", restart)

    def test_continue_game_prefers_canonical_scene_for_saved_campaign_mission(self):
        source = read("Assets/Scripts/App/GameFlowController.cs")
        start = source.index("public void ContinueGame()")
        end = source.index("public static string ResolveSceneOrFallback", start)
        continue_game = source[start:end]
        self.assertIn("CampaignMissionSceneCatalog.SceneNameForId", continue_game)
        self.assertIn("save.Current.campaignMissionId", continue_game)

    def test_mission_transition_compares_against_the_real_active_scene(self):
        source = read("Assets/Scripts/Story/CampaignDirector.cs")
        self.assertIn("string activeScene = SceneManager.GetActiveScene().name;", source)
        self.assertIn("string.Equals(activeScene, nextScene", source)

    def test_every_mission_boundary_invalidates_scene_local_position_and_checkpoint(self):
        source = read("Assets/Scripts/Story/CampaignDirector.cs")
        start = source.index("public void BeginMission")
        end = source.index("public bool CompleteObjective", start)
        begin = source[start:end]
        self.assertIn("if (changingScene || changingMission)", begin)
        self.assertIn("d.hasPlayerPosition = false", begin)
        self.assertIn("d.hasCheckpoint = false", begin)
        self.assertIn("d.checkpointPosition = new float[3]", begin)


    def test_continue_migrates_only_the_known_legacy_chapter01_scene_stamp(self):
        source = read("Assets/Scripts/App/GameFlowController.cs")
        start = source.index("public void ContinueGame()")
        end = source.index("public static string ResolveSceneOrFallback", start)
        continue_game = source[start:end]
        self.assertIn('save.Current.lastScene, "Chapter01"', continue_game)
        self.assertIn('save.Current.checkpointScene, "Chapter01"', continue_game)
        self.assertIn("save.Current.campaignMissionId != \"01-01\"", continue_game)
        self.assertIn("if (migratedLegacySceneStamp) save.Save();", continue_game)

    def test_game_flow_reasserts_frozen_state_after_focus_and_pause_callbacks(self):
        source = read("Assets/Scripts/App/GameFlowController.cs")
        self.assertIn("private void ApplyTimeScaleForState()", source)
        self.assertIn("Time.timeScale = IsFrozenState(State) ? 0f : 1f;", source)
        self.assertIn("private void OnApplicationFocus(bool hasFocus)", source)
        self.assertIn("else ApplyTimeScaleForState();", source)


    def test_checkpoint_component_already_uses_scene_local_coordinates(self):
        source = read("Assets/Scripts/Save/PlayerCheckpointController.cs")
        self.assertIn("string.Equals(save.Current.lastScene, scene", source)
        self.assertIn("string.Equals(save.Current.checkpointScene, scene", source)
        self.assertIn("save.Current.checkpointScene", source)
        self.assertIn("flow.LoadChapter(destinationScene)", source)

    def test_foreign_scene_positions_and_checkpoints_are_discarded_before_spawn_capture(self):
        source = read("Assets/Scripts/Save/PlayerCheckpointController.cs")
        start = source.index("private IEnumerator Start()")
        end = source.index("private static void MigrateLegacyWorldPositions", start)
        restore = source[start:end]
        self.assertIn("save.Current.hasPlayerPosition = false", restore)
        self.assertIn("save.Current.playerPosition = new float[3]", restore)
        self.assertIn("save.Current.hasCheckpoint = false", restore)
        self.assertIn("save.Current.checkpointScene = string.Empty", restore)
        self.assertLess(restore.index("save.Current.hasCheckpoint = false"),
                        restore.index("save.CapturePlayer(transform, scene)"))
        self.assertIn("save.SaveImmediate();", restore)

    def test_local_resume_position_cannot_leave_a_foreign_checkpoint_armed(self):
        source = read("Assets/Scripts/Save/PlayerCheckpointController.cs")
        start = source.index("private IEnumerator Start()")
        end = source.index("private static void MigrateLegacyWorldPositions", start)
        restore = source[start:end]
        self.assertIn("bool hasLocalPlayerPosition", restore)
        self.assertIn("bool hasLocalCheckpoint", restore)
        self.assertIn("save.Current.hasCheckpoint && !hasLocalCheckpoint", restore)
        self.assertIn("save.Current.checkpointScene = string.Empty", restore)
        self.assertLess(restore.index("if (save.Current.hasCheckpoint && !hasLocalCheckpoint)"),
                        restore.index("if (hasLocalPlayerPosition)"))
        self.assertIn("if (discardedForeignPosition)", restore)
        self.assertIn("save.SaveImmediate();", restore)

    def test_pause_and_quit_snapshots_include_live_health_and_weapon_ammo(self):
        source = read("Assets/Scripts/Save/PlayerCheckpointController.cs")
        start = source.index("private void CaptureCurrentPosition()")
        end = source.index("private void OnDisable()", start)
        capture = source[start:end]
        self.assertIn("CaptureVitalsAndLoadout(save.Current)", capture)
        self.assertIn("save.CapturePlayer(transform, SceneManager.GetActiveScene().name)", capture)
        self.assertIn("save.SaveImmediate()", capture)
        helper_start = source.index("private void CaptureVitalsAndLoadout")
        helper_end = source.index("private static void ClearForeignSceneLocalState", helper_start)
        helper = source[helper_start:helper_end]
        self.assertIn("data.vitality = health.CurrentHealth", helper)
        self.assertIn("weapon.MagazineAmmo", helper)
        self.assertIn("weapon.ReserveAmmo", helper)

    def test_death_state_is_committed_before_the_respawn_delay(self):
        source = read("Assets/Scripts/Save/PlayerCheckpointController.cs")
        start = source.index("private void HandleDeath()")
        end = source.index("private IEnumerator RespawnRoutine()", start)
        death = source[start:end]
        self.assertIn("CaptureVitalsAndLoadout(save.Current)", death)
        self.assertIn("save.Current.vitality = health.MaximumHealth", death)
        self.assertIn("data.checkpointPosition", death)
        self.assertIn("data.lastScene = data.checkpointScene", death)
        self.assertIn("data.hasPlayerPosition = false", death)
        self.assertIn("Application.CanStreamedLevelBeLoaded(data.checkpointScene)", death)
        self.assertIn("save.SaveImmediate()", death)
        self.assertLess(death.index("save.SaveImmediate()"),
                        death.index("movement.enabled = false"))

    def test_checkpoint_activation_snapshots_live_actor_state(self):
        source = read("Assets/Scripts/Save/CheckpointInteractable.cs")
        start = source.index("public void Interact(GameObject actor)")
        interaction = source[start:]
        self.assertIn("fieldActor.Health.IsAlive", interaction)
        self.assertIn("fieldActor.Snapshot();", interaction)
        self.assertLess(interaction.index("fieldActor.Snapshot();"),
                        interaction.index("save.SetCheckpoint("))
        self.assertIn("save.SaveImmediate();", interaction)

    def test_respawn_commits_restored_health_and_live_ammo_before_scene_rebuild(self):
        source = read("Assets/Scripts/Save/PlayerCheckpointController.cs")
        self.assertNotIn("CaptureRespawnVitalsAndLoadout", source)
        start = source.index("private IEnumerator RespawnRoutine()")
        end = source.index("private void CaptureVitalsAndLoadout", start)
        respawn = source[start:end]
        cross_scene = respawn[respawn.index("if (canEnterDestination)"):
                               respawn.index("flow.LoadChapter(destinationScene)")]
        self.assertIn("health.RestoreFull()", cross_scene)
        self.assertIn("CaptureVitalsAndLoadout(save.Current)", cross_scene)
        self.assertIn("save.Current.lastScene = destinationScene", cross_scene)
        self.assertIn("save.SaveImmediate()", cross_scene)
        self.assertIn("while (SceneManager.GetActiveScene().name == activeScene", respawn)
        self.assertIn("GameFlowController.Instance.State == GameFlowState.Loading", respawn)
        self.assertNotIn("elapsed < 8f", respawn,
            "The old player must not overwrite the destination snapshot if a large scene takes more than eight seconds to load.")

        helper_start = source.index("private void CaptureVitalsAndLoadout")
        helper_end = source.index("private static void ClearForeignSceneLocalState", helper_start)
        helper = source[helper_start:helper_end]
        self.assertIn("data.vitality = health.CurrentHealth", helper)
        self.assertIn("weapon.MagazineAmmo", helper)
        self.assertIn("weapon.ReserveAmmo", helper)
        self.assertIn("data.rifleEquipped", helper)
        self.assertIn("data.hasLoadout", helper)

    def test_restart_checkpoint_discards_resume_coords_not_owned_by_resolved_scene(self):
        source = read("Assets/Scripts/Story/QuietLanding.cs")
        start = source.index("void RestartAtCheckpoint()")
        end = source.index("void ShowEndingCard", start)
        restart = source[start:end]
        self.assertIn("!string.Equals(data.lastScene, destinationScene, StringComparison.Ordinal)", restart)
        self.assertIn("data.playerPosition = new float[3]", restart)
        self.assertIn("data.hasPlayerPosition = false", restart)
        self.assertLess(restart.index("data.hasPlayerPosition = false"),
                        restart.index("data.lastScene = destinationScene"))

    def test_respawn_does_not_retry_an_unavailable_foreign_checkpoint(self):
        source = read("Assets/Scripts/Save/PlayerCheckpointController.cs")
        start = source.index("private IEnumerator RespawnRoutine()")
        end = source.index("private static void ClearForeignSceneLocalState", start)
        respawn = source[start:end]
        self.assertIn("CampaignMissionSceneCatalog.IsCampaignScene(destinationScene)", respawn)
        self.assertIn("ClearForeignSceneLocalState(save, activeScene)", respawn)
        self.assertIn("destination = spawn", respawn)
        self.assertIn("flow.LoadChapter(destinationScene)", respawn)
        self.assertIn("save.CapturePlayer(transform, SceneManager.GetActiveScene().name)", respawn)
        helper_start = source.index("private static void ClearForeignSceneLocalState")
        helper_end = source.index("private void RestoreControlAfterRecoveryFailure", helper_start)
        helper = source[helper_start:helper_end]
        self.assertIn("save.Current.hasPlayerPosition = false", helper)
        self.assertIn("save.Current.hasCheckpoint = false", helper)
        self.assertNotIn("SaveImmediate()", helper,
            "The corrected spawn and cleanup must be committed as one final respawn snapshot.")


    def test_same_scene_mission_transition_fallback_uses_new_mission_mapping(self):
        source = read("Assets/Scripts/Story/QuietLanding.cs")
        self.assertIn("string nextScene = CampaignMissionSceneCatalog.SceneNameFor(Director.CurrentMission)", source)
        self.assertIn("Flow.LoadChapter(nextScene)", source)
        self.assertNotIn('Flow.LoadChapter("Chapter01")', source)



if __name__ == "__main__":
    unittest.main()
