import sys
import unittest
from pathlib import Path

SCRIPTS = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(SCRIPTS))

from validate_campaign_director_scripts import build_report


class CampaignDirectorScriptValidationTests(unittest.TestCase):
    def test_campaign_manifest_matches_canonical_runtime_catalog(self):
        root = Path(__file__).resolve().parents[2]
        report = build_report(root)
        self.assertTrue(report["passed"], report["errors"])
        self.assertEqual(15, report["mission_count"])
        self.assertGreaterEqual(report["objective_count"], 50)
        self.assertEqual(36, report["objective_cue_count"])
        self.assertEqual(42, report["dialogue_count"])
        self.assertEqual(3, report["ending_count"])


if __name__ == "__main__":
    unittest.main()
