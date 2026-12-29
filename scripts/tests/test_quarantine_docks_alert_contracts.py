import json
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]


def load_scenario():
    path = ROOT / "Assets" / "Resources" / "Encounters" / "QuarantineDocksEncounterLab.json"
    return json.loads(path.read_text(encoding="utf-8"))


class QuarantineDocksHighAlertScenarioTests(unittest.TestCase):
    def test_scenario_has_sustained_high_alert_wave_and_bounded_trigger(self):
        data = load_scenario()
        self.assertEqual(2, data["schemaVersion"])
        self.assertEqual("qd-encounter-lab-v3", data["scenarioId"])
        self.assertEqual(66.0, data["highAlertThreshold"])
        self.assertEqual(3.0, data["highAlertHoldSeconds"])

        waves = {wave["trigger"]: wave for wave in data["waves"]}
        self.assertEqual({"on_start", "detainee_released", "high_alert"}, set(waves))
        self.assertEqual("wave-high-alert-interdiction", waves["high_alert"]["id"])
        self.assertEqual(2, len(waves["high_alert"]["hostiles"]))

    def test_interdiction_profiles_are_unique_and_join_existing_tactical_network(self):
        data = load_scenario()
        profiles = {profile["id"]: profile for profile in data["profiles"]}
        patrols = [
            hostile
            for wave in data["waves"]
            for hostile in wave["hostiles"]
        ]
        self.assertEqual(8, len(profiles))
        self.assertEqual(8, len(patrols))
        self.assertEqual(8, len({hostile["patrolId"] for hostile in patrols}))
        self.assertEqual(8, len({hostile["profileId"] for hostile in patrols}))

        interdiction = next(wave for wave in data["waves"] if wave["trigger"] == "high_alert")
        for hostile in interdiction["hostiles"]:
            profile = profiles[hostile["profileId"]]
            self.assertEqual("qd-perimeter", profile["squadId"])
            self.assertEqual("quarantine-ops", profile["commandGroupId"])
            self.assertFalse(profile["isCommander"])
            self.assertIn(hostile["model"], ("Sentry", "Warden"))
            for point_name in ("spawn", "patrolEnd"):
                point = hostile[point_name]
                self.assertTrue(all(isinstance(point[k], (int, float)) for k in ("x", "y", "z")))
                self.assertLessEqual(abs(float(point["x"])), 110.0)
                self.assertLessEqual(abs(float(point["z"])), 90.0)


if __name__ == "__main__":
    unittest.main()
