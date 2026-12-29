import pathlib
import sys
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts"))

from validate_repo import uses_positional_mission_routing


class QuietLandingObjectiveRoutingTests(unittest.TestCase):
    def test_generic_bounds_and_negative_sentinel_checks_are_allowed(self):
        source = """
            bool valid = index >= 0 && index < objects.Count;
            if (index < 0) index = 0;
            Vector3 point = objects[index].transform.position;
        """
        self.assertFalse(uses_positional_mission_routing(source))

    def test_hard_coded_equality_branch_is_rejected(self):
        self.assertTrue(uses_positional_mission_routing(
            'if (index == 2) PlayMissionSpecificBeat();'
        ))

    def test_hard_coded_positive_threshold_branch_is_rejected(self):
        self.assertTrue(uses_positional_mission_routing(
            'if (index >= 3) UnlockMissionSpecificCombat();'
        ))

    def test_switch_on_array_position_is_rejected(self):
        self.assertTrue(uses_positional_mission_routing(
            'switch (index) { case 2: TriggerSpecialEvent(); break; }'
        ))

    def test_stable_objective_id_routing_is_allowed(self):
        source = 'if (Target.id == "shore.reach_relay") PlayRelayBeat();'
        self.assertFalse(uses_positional_mission_routing(source))

    def test_current_quiet_landing_uses_stable_objective_routing(self):
        source = (ROOT / "Assets" / "Scripts" / "Story" / "QuietLanding.cs").read_text(
            encoding="utf-8"
        )
        self.assertFalse(uses_positional_mission_routing(source))


if __name__ == "__main__":
    unittest.main()
