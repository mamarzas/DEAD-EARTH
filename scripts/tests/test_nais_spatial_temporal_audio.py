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
        self.assertIn("TryPredictOneShotMarkerDspTime", actor)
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
        self.assertIn("Stride / Mathf.Max(measuredGroundSpeed, 0.25f)", movement)
        self.assertIn("MeasuredGroundSpeed", movement)
        self.assertIn("actualPlanarDisplacement", movement)
        self.assertIn("footstepTimer -= cadenceSeconds", movement)

    def test_physiology_modulates_stride_foley_and_hearing_with_bounded_energy_model(self):
        dynamics = source("Assets/Scripts/Audio/NaisFootstepDynamics.cs")
        movement = source("Assets/Scripts/Player/ThirdPersonExplorer.cs")
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        for signal in ("CarriedLoad", "MuscleFatigue", "LeftLegInjury", "RightLegInjury", "Balance"):
            self.assertIn(signal, dynamics)
        self.assertIn("Mathf.Sqrt(Mathf.Max(0.25f, energyRatio))", dynamics)
        self.assertIn("NaisFootstepDynamics.EffectiveStrideScale(physiology)", movement)
        self.assertIn("NaisFootstepDynamics.FoleyEnergyScale(physiology)", actor)
        self.assertIn("NaisFootstepDynamics.HearingRadiusScale(physiology)", actor)

    def test_foot_contact_telemetry_counts_query_accept_reject_and_buffer_saturation(self):
        telemetry = source("Assets/Scripts/Audio/NaisAudioTelemetry.cs")
        sampler = source("Assets/Scripts/Audio/NaisFootContactSampler.cs")
        for field in ("FootContactQueries", "FootContactAccepted", "FootContactRejected", "FootContactBufferSaturated"):
            self.assertIn(field, telemetry)
        self.assertIn("RecordFootContactQuery()", sampler)
        self.assertIn("RecordFootContactAccepted()", sampler)
        self.assertIn("RecordFootContactRejected()", sampler)
        self.assertIn("RecordFootContactBufferSaturated()", sampler)


    def test_temporal_math_validation_executes_the_exact_production_source(self):
        project = source("Tools/NaisAudio.Validation/NaisAudio.Validation.csproj")
        runner = source("Tools/NaisAudio.Validation/Program.cs")
        workflow = source(".github/workflows/ajax-production-animation-validation.yml")
        self.assertIn("../../Assets/Scripts/Audio/NaisTemporalMath.cs", project)
        self.assertIn("TryPredictOneShotMarkerDspTime_DoesNotWrapWhenTheMarkerHasPassed", source("Assets/Tests/EditMode/NaisTemporalMathTests.cs"))
        self.assertIn("TryPredictOneShotMarkerDspTime", runner)
        self.assertIn("NAIS temporal math validation", runner)
        self.assertIn("Tools/NaisAudio.Validation/NaisAudio.Validation.csproj", workflow)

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
