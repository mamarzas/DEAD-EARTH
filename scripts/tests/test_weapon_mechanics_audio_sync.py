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
        weapon_compact = "".join(weapon.split())
        self.assertIn("mechanicsRuntime.BeginReload(reloadDurationSeconds", weapon_compact)
        self.assertIn("mechanicsRuntime.UpdateFallback(Time.time, AudioSettings.dspTime)", weapon)
        self.assertIn("mechanicsRuntime.CompleteReload()", weapon)
        self.assertIn("mechanicsRuntime.CancelAndReset()", weapon)
        self.assertIn("mechanicsRuntime.HasCompleteReloadSequence", weapon)

    def test_legacy_animation_and_animator_both_report_real_reload_phase(self):
        actor = read("Assets/Scripts/Characters/FieldActor.cs")
        self.assertGreaterEqual(actor.count("Weapon.ReportReloadAnimationProgress("), 2)
        self.assertIn("state.time / state.length", actor)
        self.assertIn("reloadPlayback.normalizedTime", actor)
        self.assertIn("state.speed * Time.timeScale / state.length", actor)
        self.assertIn("animatorRig.speed * dspClockScale / reloadPlayback.length", actor)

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

    def test_firing_cycles_drive_real_bolt_and_schedule_two_dsp_mechanical_cues(self):
        weapon = read("Assets/Scripts/Combat/WeaponController.cs")
        runtime = read("Assets/Scripts/Combat/WeaponMechanicsAudioRuntime.cs")
        cues = read("Assets/Scripts/Combat/WeaponMechanicCue.cs")
        synthesizer = read("Assets/Scripts/Combat/WeaponMechanicFoleySynthesizer.cs")
        bank = read("Assets/Scripts/Combat/WeaponMechanicsAudioBank.cs")
        self.assertIn("mechanicsRuntime.TriggerShotMechanics(AudioSettings.dspTime)", weapon)
        self.assertIn("mechanicsRuntime.UpdateMechanicsMotion(Time.deltaTime)", weapon)
        self.assertIn("TriggerShotMotionImpulse()", runtime)
        self.assertIn("UpdateMechanicsMotion(float deltaTime)", runtime)
        self.assertIn("EvaluateCriticalDampedSpring(", runtime)
        self.assertIn("FireBoltSpringAngularFrequencyRadiansPerSecond = 70f", runtime)
        self.assertIn("WeaponMechanicCue.BoltFireRear", runtime)
        self.assertIn("WeaponMechanicCue.BoltFireReturn", runtime)
        self.assertIn("FireRearCueOffsetSeconds = 0.006d", runtime)
        self.assertIn("FireReturnCueOffsetSeconds = 0.038d", runtime)
        self.assertIn("WarmFiringCues(weaponId)", runtime)
        self.assertIn("HasFireCueAudio", runtime)
        self.assertIn("AudioClip rear = GetClip(weaponId, WeaponMechanicCue.BoltFireRear)", bank)
        self.assertIn("WeaponMechanicsTimelineMath.FireCueDspTime(", runtime)
        timeline = read("Assets/Scripts/Combat/WeaponMechanicsTimelineMath.cs")
        self.assertIn("double safeBase = Math.Max(sourceDspTime, currentDspTime + minimumLeadSeconds)", timeline)
        self.assertIn("double target = safeBase + cueOffsetSeconds", timeline)
        self.assertIn("return IsFinite(target) ? target : double.NaN", timeline)
        self.assertIn("FireCueVoiceSlots = 12", runtime)
        self.assertIn("AudioSettings.dspTime", runtime)
        self.assertIn("BoltFireRear", cues)
        self.assertIn("BoltFireReturn", cues)
        self.assertIn("case WeaponMechanicCue.BoltFireRear: return 0.052f", synthesizer)
        self.assertIn("case WeaponMechanicCue.BoltFireReturn: return 0.044f", synthesizer)
        integration = read("Assets/Tests/EditMode/WeaponMechanicsIntegrationTests.cs")
        self.assertIn("ShotImpulseCyclesTheRealBoltAndReturnsToAuthoredRest", integration)
        self.assertIn("AutomaticFireImpulsesRemainBoundedAndSettleAfterTheBurst", integration)

    def test_weapon_inertia_uses_exact_critical_damping_and_actual_camera_movement(self):
        weapon = read("Assets/Scripts/Combat/WeaponController.cs")
        math = read("Assets/Scripts/Combat/WeaponMechanicsTimelineMath.cs")
        self.assertIn("GetComponentInParent<ThirdPersonExplorer>()", weapon)
        self.assertIn("movementOwner.PlanarVelocity", weapon)
        self.assertIn("aimCamera.transform.rotation", weapon)
        self.assertIn("UpdateProceduralInertia(deltaTime)", weapon)
        self.assertIn("EvaluateSpringVector(", weapon)
        self.assertIn("EvaluateCriticalDampedSpring(", math)
        self.assertIn("float exponential = (float)Math.Exp(-omega * dt)", math)
        self.assertIn("inertialPositionOffset", weapon)
        self.assertIn("inertialRotationOffset", weapon)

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

    def test_no_second_audio_engine_or_unreviewed_runtime_package_is_added(self):
        packages = read("Packages/manifest.json")
        self.assertNotIn("FMOD", packages)
        self.assertNotIn("Wwise", packages)
        self.assertNotIn("Csound", packages)
        self.assertNotIn("DSPGraph", packages)
        self.assertNotIn("AudioManager", read("Assets/Scripts/Combat/WeaponMechanicsAudioRuntime.cs"))


if __name__ == "__main__":
    unittest.main()
