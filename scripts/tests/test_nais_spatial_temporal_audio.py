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

    def test_footsteps_use_semantic_feet_and_publish_one_hearing_stimulus(self):
        embodiment = source("Assets/Scripts/Characters/ActorEmbodiment.cs")
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        movement = source("Assets/Scripts/Player/ThirdPersonExplorer.cs")
        field = source("Assets/Scripts/World/FieldData.cs")
        self.assertIn("GetFootBone(bool left)", embodiment)
        self.assertIn("ResolveFootContactPosition(left)", actor)
        self.assertIn("PerceptionNoiseBus.Emit(contact, audibleRadius", actor)
        self.assertNotIn("AcousticStimulusKind.Footstep", movement)
        self.assertIn("point + Vector3.up * 0.32f", field)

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
