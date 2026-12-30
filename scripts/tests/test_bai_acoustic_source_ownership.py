import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def source(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


class BlacktideAcousticSourceOwnershipTests(unittest.TestCase):
    def test_causal_audio_learning_requires_an_identified_player_owned_source(self):
        brain = source("Assets/Scripts/Combat/EnemyCombatBrain.cs")
        rules = source("Assets/Scripts/Combat/EnemyAcousticSourceRules.cs")

        self.assertIn("EnemyAcousticSourceRules.IsPlayerSource(source)", brain)
        self.assertIn("GetComponentInParent<ThirdPersonExplorer>()", rules)

        guard = brain.index("EnemyAcousticSourceRules.IsPlayerSource(source)")
        observe = brain.index("causalMemory.ObserveCue(", guard)
        self.assertLess(guard, observe)

    def test_null_or_environment_sources_do_not_train_player_acoustic_memory(self):
        rules = source("Assets/Scripts/Combat/EnemyAcousticSourceRules.cs")
        self.assertIn("if (!source) return false;", rules)
        self.assertIn("GetComponentInParent<ThirdPersonExplorer>() != null", rules)

    def test_environment_noise_still_enters_investigation_and_belief_pipeline(self):
        brain = source("Assets/Scripts/Combat/EnemyCombatBrain.cs")
        start = brain.index("private void InvestigateNoise(")
        end = brain.index("private void OnDamaged(", start)
        investigate = brain[start:end]
        self.assertIn("beliefState.Observe(", investigate)
        self.assertIn("SetInvestigatePoint(believedPosition, confidence)", investigate)
        self.assertIn("EnemyAcousticSourceRules.IsPlayerSource(source)", investigate)


if __name__ == "__main__":
    unittest.main()
