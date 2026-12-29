import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def source(path):
    return (ROOT / path).read_text(encoding="utf-8")


class AjaxNaisIntegrationContracts(unittest.TestCase):
    def test_one_authoritative_footstep_path_reaches_audio_and_enemy_perception_once(self):
        movement = source("Assets/Scripts/Player/ThirdPersonExplorer.cs")
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        field = source("Assets/Scripts/World/FieldData.cs")
        director = source("Assets/Scripts/Audio/DeadEarthAudioDirector.cs")
        self.assertIn("Stepped?.Invoke()", movement)
        self.assertIn("movement.Stepped += OnMovementStepped", actor)
        self.assertIn("EmitFootfall(movement.GroundSpeed", actor)
        self.assertIn("NaisFootContactSampler.TrySample(", actor)
        self.assertEqual(1, actor.count("PerceptionNoiseBus.Emit(contact, audibleRadius"))
        self.assertIn("bus.Footfall(contact, speed", actor)
        self.assertIn("director.PlayFootstep(", field)
        self.assertIn("PlayFootstep(", director)
        self.assertNotIn("AcousticStimulusKind.Footstep", movement)

    def test_foot_contact_sampling_and_physiology_share_the_existing_embodiment_owner(self):
        embodiment = source("Assets/Scripts/Characters/ActorEmbodiment.cs")
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        sampler = source("Assets/Scripts/Audio/NaisFootContactSampler.cs")
        dynamics = source("Assets/Scripts/Audio/NaisFootstepDynamics.cs")
        self.assertIn("AimStability", embodiment)
        self.assertIn("GetFootBone(bool left)", embodiment)
        self.assertIn("GetMappedBone(ActorBone bone)", embodiment)
        self.assertIn("neuroMotor.Step(", embodiment)
        self.assertIn("GetMappedBone(bone)", actor)
        self.assertIn("Physics.SphereCastNonAlloc", sampler)
        self.assertIn("CarriedLoad", dynamics)
        self.assertIn("MuscleFatigue", dynamics)

    def test_reload_uses_one_quantized_gameplay_clock_and_dsp_phase_prediction(self):
        weapon = source("Assets/Scripts/Combat/WeaponController.cs")
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        self.assertIn("NaisTemporalMath.QuantizeSeconds(", weapon)
        self.assertIn("WaitForSeconds(reloadDurationSeconds)", weapon)
        self.assertIn("Time.time - reloadStartedAt", weapon)
        self.assertIn("ReloadDurationSeconds", weapon)
        self.assertIn("ReloadProgress", weapon)
        self.assertEqual(1, weapon.count("private float reloadDurationSeconds;"))
        self.assertEqual(1, weapon.count("public bool IsReloading => reloading;"))
        self.assertEqual(1, actor.count("void OnWeaponReloadStarted()"))
        self.assertIn("TryPredictOneShotMarkerDspTime(", actor)
        self.assertIn("StartReloadAudio(targetDspTime)", actor)
        self.assertIn("ReloadAudioStarted", actor)
        self.assertIn("ActorAction.Reload", actor)
        self.assertIn("Weapon.ReloadProgress", actor)

    def test_aim_stability_and_reload_audio_do_not_replace_existing_weapon_owners(self):
        weapon = source("Assets/Scripts/Combat/WeaponController.cs")
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        embodiment = source("Assets/Scripts/Characters/ActorEmbodiment.cs")
        self.assertIn("WeaponAccuracyTuning.ApplyAimStability(", weapon)
        self.assertIn("ownerEmbodiment.AimStability", weapon)
        self.assertIn("StartReloadAudio(double targetDspTime", weapon)
        self.assertIn("ScheduleManifest3D", weapon)
        for action in ("Aim", "Fire", "Reload", "Swap"):
            self.assertIn("ActorAction." + action, actor)
        self.assertIn("lastNeuroMotor = neuroMotor.Step(", embodiment)

    def test_movement_and_root_motion_authority_remain_unchanged(self):
        movement = source("Assets/Scripts/Player/ThirdPersonExplorer.cs")
        builder = source("Assets/Editor/AjaxAnimationLibraryTools.cs")
        self.assertIn("controller.Move(", movement)
        self.assertIn("animator.applyRootMotion = false", builder)

    def test_integrated_unity_gate_is_explicit_and_fail_closed(self):
        workflow = source(".github/workflows/unity-ci.yml")
        self.assertIn("integration/ajax-audio-2026-12-30", workflow)
        self.assertIn("UNITY_LICENSE", workflow)
        self.assertIn("Block Ajax candidate promotion when licensed Editor QA was not executed", workflow)


    def test_animator_reload_merges_ajax_cadence_and_nais_dsp_without_duplicate_block(self):
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        animator_start = actor.index("else if (animatorRig && animatorRig.runtimeAnimatorController)")
        animator_end = actor.index("\n        bool CanStand()", animator_start)
        animator_block = actor[animator_start:animator_end]
        self.assertEqual(1, animator_block.count("string animatorState = ResolveAnimatorState(next);"))
        self.assertIn("CharacterAnimationTuning.CalculatePlaybackRate(", animator_block)
        self.assertIn("playbackState.length * reloadAnimationClockScale /", animator_block)
        self.assertIn("Weapon.ReloadDurationSeconds", animator_block)
        self.assertIn("audioState.normalizedTime", animator_block)
        self.assertIn("Time.timeScale", animator_block)
        self.assertEqual(1, animator_block.count("NaisTemporalMath.TryPredictOneShotMarkerDspTime("))
        self.assertNotIn("float animatorSpeed = next==", animator_block)


    def test_interrupted_reload_cancels_its_owned_dsp_voice(self):
        weapon = source("Assets/Scripts/Combat/WeaponController.cs")
        configure = weapon.split("public void Configure(", 1)[1].split("public bool AddReserveAmmo", 1)[0]
        disable = weapon.split("private void OnDisable()", 1)[1]
        self.assertIn("private AudioSource reloadAudioVoice;", weapon)
        self.assertIn("private AudioClip reloadAudioClip;", weapon)
        self.assertIn("private void CancelPendingReloadAudio()", weapon)
        self.assertIn("NaisTemporalAudioScheduler.Cancel(reloadAudioVoice, reloadAudioClip, transform);", weapon)
        self.assertIn("CancelPendingReloadAudio();", configure)
        self.assertIn("CancelPendingReloadAudio();", disable)
        self.assertIn("reloadAudioClip = voice ? voice.clip : null;", weapon)
        self.assertIn("reloadAudioVoice = null;", weapon)


if __name__ == "__main__":
    unittest.main()
