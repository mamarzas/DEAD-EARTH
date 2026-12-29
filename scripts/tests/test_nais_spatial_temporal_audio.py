import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def source(path):
    return (ROOT / path).read_text(encoding="utf-8")


class NaisSpatialTemporalAudioContracts(unittest.TestCase):
    def test_existing_director_pool_uses_dsp_schedule_and_pending_reservation(self):
        director = source("Assets/Scripts/Audio/DeadEarthAudioDirector.cs")
        scheduler = source("Assets/Scripts/Audio/NaisTemporalAudioScheduler.cs")
        self.assertIn("source.PlayScheduled(scheduledDspTime)", director)
        self.assertIn("IsDspReserved(pool[index])", director)
        self.assertIn("state.ScheduledDspTime", director)
        self.assertIn("AudioSettings.GetDSPBufferSize", scheduler)
        self.assertIn("director.PlayScheduledClip3D(", scheduler)

    def test_dsp_telemetry_distinguishes_observed_and_unobserved_starts(self):
        director = source("Assets/Scripts/Audio/DeadEarthAudioDirector.cs")
        telemetry = source("Assets/Scripts/Audio/NaisAudioTelemetry.cs")
        self.assertIn("RecordDspScheduled()", director)
        self.assertIn("RecordDspStartObserved(now - state.ScheduledDspTime)", director)
        self.assertIn("RecordDspStartUnobserved()", director)
        self.assertIn("RecordDspCancelled()", director)
        self.assertIn("RecordPoolRejected()", director)
        self.assertIn("AverageObservedLatenessMs", telemetry)
        self.assertIn("StartObservationGraceSeconds = 0.25d", telemetry)

    def test_reload_duration_uses_centisecond_physiological_penalty_once(self):
        weapon = source("Assets/Scripts/Combat/WeaponController.cs")
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        self.assertIn("NaisTemporalMath.QuantizeSeconds(", weapon)
        self.assertIn("RightArmInjury * 0.55f", weapon)
        self.assertIn("LeftArmInjury * 0.28f", weapon)
        self.assertIn("WaitForSeconds(reloadDurationSeconds)", weapon)
        self.assertIn("Weapon.ReloadDurationSeconds", actor)

    def test_reload_audio_is_phase_predicted_and_director_scheduled(self):
        weapon = source("Assets/Scripts/Combat/WeaponController.cs")
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        self.assertIn("StartReloadAudio(double targetDspTime", weapon)
        self.assertIn("ScheduleManifest3D", weapon)
        self.assertIn("TryPredictMarkerDspTime", actor)
        self.assertIn("StartReloadAudio(targetDspTime)", actor)

    def test_footsteps_require_actual_semantic_foot_contact_and_one_hearing_stimulus(self):
        embodiment = source("Assets/Scripts/Characters/ActorEmbodiment.cs")
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        movement = source("Assets/Scripts/Player/ThirdPersonExplorer.cs")
        sampler = source("Assets/Scripts/Audio/NaisFootContactSampler.cs")
        self.assertIn("GetFootBone(bool left)", embodiment)
        self.assertIn("NaisFootContactSampler.TrySample(", actor)
        self.assertIn("TryResolveFootContact", actor)
        self.assertIn("controller.isGrounded", movement)
        self.assertIn("Physics.SphereCastNonAlloc", sampler)
        self.assertIn("collider.transform.IsChildOf(actorRoot)", sampler)
        self.assertIn("PerceptionNoiseBus.Emit(contact, audibleRadius", actor)
        self.assertNotIn("AcousticStimulusKind.Footstep", movement)

    def test_footstep_surface_profile_supports_authored_override_and_material_physics(self):
        surface = source("Assets/Scripts/Audio/AudioAcousticSurface.cs")
        sampler = source("Assets/Scripts/Audio/NaisFootContactSampler.cs")
        field = source("Assets/Scripts/World/FieldData.cs")
        self.assertIn("FootstepSurfaceId", surface)
        self.assertIn("FootstepLoudnessScale", surface)
        self.assertIn("ConfigureFootstep", surface)
        self.assertIn("SurfaceLoudness(surfaceId)", sampler)
        self.assertIn("resolvedSurface", field)
        self.assertIn("ResolveSurface(FootSurfaceHits[best].collider", field)

    def test_footstep_bank_resolution_uses_real_manifest_entries(self):
        director = source("Assets/Scripts/Audio/DeadEarthAudioDirector.cs")
        manifest = json.loads(source("Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json"))
        ids = {entry["id"] for entry in manifest["entries"]}
        for bank in ("dune", "brush", "shale", "plank", "wash"):
            for variation in range(1, 5):
                self.assertIn(f"sfx_{bank}{variation}", ids)
        self.assertIn('string manifestId = "sfx_" + legacyVariant.ToLowerInvariant();', director)
        self.assertIn("clip = LoadById(manifestId)", director)

    def test_quadruped_contact_checks_all_four_paws_and_gait_uses_stride_speed(self):
        embodiment = source("Assets/Scripts/Characters/ActorEmbodiment.cs")
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        movement = source("Assets/Scripts/Player/ThirdPersonExplorer.cs")
        self.assertIn("GetMappedBone(ActorBone bone)", embodiment)
        self.assertIn("embodiment.Species == ActorSpecies.Quadruped", actor)
        for paw in ("FrontLeftFoot", "FrontRightFoot", "HindLeftFoot", "HindRightFoot"):
            self.assertIn("ActorBone." + paw, actor)
        self.assertIn("Stride / Mathf.Max(GroundSpeed, 0.25f)", movement)
        self.assertIn("footstepTimer -= cadenceSeconds", movement)

    def test_existing_ai_and_physiology_owners_are_preserved(self):
        brain = source("Assets/Scripts/Combat/EnemyCombatBrain.cs")
        perception = source("Assets/Scripts/Characters/PerceptionNoiseBus.cs")
        body = source("Assets/Scripts/Audio/NeuroBodyAudio.cs")
        self.assertIn("AcousticStimulusBus.Emitted +=", brain)
        self.assertIn("AcousticStimulusBus.TryEmit(", perception)
        self.assertIn("breathSource", body)
        self.assertIn("heartbeatSource", body)
        self.assertNotIn("Nais", body)


if __name__ == "__main__":
    unittest.main()
