import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def read(path):
    return (ROOT / path).read_text(encoding="utf-8")


class WeaponMechanicsAudioSyncContracts(unittest.TestCase):
    def test_existing_dsp_scheduler_exposes_buffer_derived_lead(self):
        scheduler = read("Assets/Scripts/Audio/NaisTemporalAudioScheduler.cs")
        director = read("Assets/Scripts/Audio/DeadEarthAudioDirector.cs")
        self.assertIn("MinimumLeadSeconds", scheduler)
        self.assertIn("AudioSettings.GetDSPBufferSize", scheduler)
        self.assertIn("MinimumLeadSeconds", scheduler)
        self.assertIn("source.PlayScheduled(scheduledDspTime)", director)
        self.assertIn("MaximumScheduleLookaheadSeconds = 0.25d", read("Assets/Scripts/Combat/WeaponMechanicsAudioRuntime.cs"))
        self.assertIn("IsDspReserved(pool[index])", director)

    def test_weapon_controller_owns_mechanical_runtime_lifecycle(self):
        weapon = read("Assets/Scripts/Combat/WeaponController.cs")
        self.assertIn("WeaponMechanicsAudioRuntime", weapon)
        self.assertIn("mechanicsRuntime.Configure(weaponRoot", weapon)
        self.assertIn("mechanicsRuntime.BeginReload(reloadDurationSeconds", weapon)
        self.assertIn("mechanicsRuntime.UpdateFallback(Time.time, AudioSettings.dspTime)", weapon)
        self.assertIn("mechanicsRuntime.CompleteReload()", weapon)
        self.assertIn("mechanicsRuntime.CancelAndReset()", weapon)
        self.assertIn("mechanicsRuntime.HasCompleteReloadSequence", weapon)

    def test_legacy_animation_and_animator_both_report_real_reload_phase(self):
        actor = read("Assets/Scripts/Characters/FieldActor.cs")
        self.assertGreaterEqual(actor.count("Weapon.ReportReloadAnimationProgress("), 2)
        self.assertIn("state.time/state.length", actor)
        self.assertIn("reloadState.normalizedTime", actor)
        self.assertIn("state.speed/state.length", actor)
        self.assertIn("animatorSpeed/reloadState.length", actor)

    def test_magazine_and_bolt_nodes_are_resolved_without_fabrication(self):
        runtime = read("Assets/Scripts/Combat/WeaponMechanicsAudioRuntime.cs")
        for token in ('"magazine"', '"bolt"', '"boltcarrier"', '"slide"', '"charginghandle"'):
            self.assertIn(token, runtime)
        self.assertIn("if (magazine.IsValid)", runtime)
        self.assertIn("if (bolt.IsValid)", runtime)
        self.assertIn("no detachable-magazine node", runtime.lower())
        self.assertIn("handleNode.IsChildOf(boltNode)", runtime)
        self.assertIn("boltNode.IsChildOf(handleNode)", runtime)
        self.assertIn("ChargingHandleFollowsBolt", runtime)
        self.assertIn("HasCompleteReloadSequence", runtime)
        self.assertIn("cues.Length == 5", runtime)
        self.assertIn("ScheduleMissedCuesAtCompletion(AudioSettings.dspTime)", runtime)
        self.assertIn("if (cue.Scheduled || cue.Voice || !cue.Clip)", runtime)
        self.assertNotIn("CancelFutureVoices", runtime)

    def test_red_bay_mechanical_cues_use_existing_foley_bus_and_pooled_director(self):
        runtime = read("Assets/Scripts/Combat/WeaponMechanicsAudioRuntime.cs")
        scheduler = read("Assets/Scripts/Audio/NaisTemporalAudioScheduler.cs")
        self.assertIn("AudioBusId.PLAYER_FOLEY", runtime)
        self.assertIn("NaisTemporalAudioScheduler.ScheduleClip3D(", runtime)
        self.assertIn("AudioSoundProfile.Interaction", runtime)
        self.assertIn("SafeDspTime", scheduler)

    def test_synthetic_audio_is_deterministic_sample_rate_aware_and_dc_blocked(self):
        runtime = read("Assets/Scripts/Combat/WeaponMechanicsAudioRuntime.cs")
        bank = read("Assets/Scripts/Combat/WeaponMechanicsAudioBank.cs")
        synth = read("Assets/Scripts/Combat/WeaponMechanicFoleySynthesizer.cs")
        self.assertIn("AudioSettings.outputSampleRate", bank)
        self.assertIn("AudioClip.Create(", bank)
        self.assertIn("clip.SetData(samples, 0)", bank)
        self.assertIn("StableSeed", synth)
        self.assertIn("previousInput", synth)
        self.assertIn("dcPole = 0.995f", synth)
        self.assertIn("PeakTarget / peak", synth)
        telemetry = read("Assets/Scripts/Audio/NaisAudioTelemetry.cs")
        self.assertIn("WeaponMechanicCueScheduled", telemetry)
        self.assertIn("RecordWeaponMechanicCueLate", telemetry)
        self.assertIn("AverageWeaponMechanicMarkerOvershootMs", telemetry)
        self.assertIn("safeTargetDspTime - predicted", runtime)
        self.assertIn("WorldTravel(magazine)", runtime)
        self.assertIn("WorldTravel(bolt)", runtime)
        self.assertIn("MaximumScheduleLookaheadSeconds = 0.25d", runtime)
        self.assertIn("RetryAfterDspTime", runtime)
        self.assertIn("private void OnDisable()", runtime)

    def test_reload_timeline_is_shared_and_centisecond_duration_is_preserved(self):
        weapon = read("Assets/Scripts/Combat/WeaponController.cs")
        runtime = read("Assets/Scripts/Combat/WeaponMechanicsAudioRuntime.cs")
        self.assertIn("NaisTemporalMath.QuantizeSeconds(", weapon)
        self.assertIn("WeaponMechanicsTimelineMath.MagazineOffset(phase)", runtime)
        self.assertIn("WeaponMechanicsTimelineMath.BoltOffset(phase)", runtime)
        self.assertIn("ReportAnimationProgress", runtime)
        self.assertIn("BoltRearwardAndReturnSegmentsAreMonotonic", read("Assets/Tests/EditMode/WeaponMechanicsTimelineTests.cs"))
        self.assertIn("ImportedWeaponPrefabBindsOnlyItsRealMechanicalNodes", read("Assets/Tests/EditMode/WeaponMechanicsIntegrationTests.cs"))
        self.assertIn("EveryWeaponAndCueProducesFiniteBoundedSampleRateAwareAudio", read("Assets/Tests/EditMode/WeaponMechanicsIntegrationTests.cs"))

    def test_license_free_harness_links_the_exact_production_sources(self):
        harness = read("Tools/WeaponMechanicsHarness/WeaponMechanicsHarness.csproj")
        runner = read("Tools/WeaponMechanicsHarness/Program.cs")
        workflow = read(".github/workflows/weapon-mechanics-validation.yml")
        self.assertIn("../../Assets/Scripts/Combat/WeaponMechanicsTimelineMath.cs", harness)
        self.assertIn("../../Assets/Scripts/Combat/WeaponMechanicFoleySynthesizer.cs", harness)
        self.assertIn("ValidateTimeline()", runner)
        self.assertIn("ValidateProceduralAudio()", runner)
        self.assertIn("dotnet run --configuration Release", workflow)
        self.assertIn("PeakTarget", read("Assets/Scripts/Combat/WeaponMechanicFoleySynthesizer.cs"))

    def test_scheduled_cue_replanning_uses_absolute_dsp_deadline_not_isplaying(self):
        runtime = read("Assets/Scripts/Combat/WeaponMechanicsAudioRuntime.cs")
        timeline = read("Assets/Scripts/Combat/WeaponMechanicsTimelineMath.cs")
        self.assertIn("WeaponMechanicsTimelineMath.ShouldReplanScheduledCue(", runtime)
        self.assertIn("ShouldReplanScheduledCue(", timeline)
        self.assertNotIn("cue.Voice.isPlaying", runtime)

    def test_no_second_audio_engine_or_unreviewed_runtime_package_is_added(self):
        packages = read("Packages/manifest.json")
        self.assertNotIn("FMOD", packages)
        self.assertNotIn("Wwise", packages)
        self.assertNotIn("Csound", packages)
        self.assertNotIn("DSPGraph", packages)
        self.assertNotIn("AudioManager", read("Assets/Scripts/Combat/WeaponMechanicsAudioRuntime.cs"))


if __name__ == "__main__":
    unittest.main()
