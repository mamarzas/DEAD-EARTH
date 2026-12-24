import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CONTENT_PATH = ROOT / "Assets/Resources/Campaign/FreedomApproaches.json"
CAMPAIGN_PATH = ROOT / "Assets/Scripts/Story/CampaignContent.cs"
DIRECTOR_PATH = ROOT / "Assets/Scripts/Story/CampaignDirector.cs"
FLOW_PATH = ROOT / "Assets/Scripts/Story/QuietLanding.cs"


class CampaignFreedomContentTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.content = json.loads(CONTENT_PATH.read_text(encoding="utf-8"))
        cls.campaign = CAMPAIGN_PATH.read_text(encoding="utf-8")
        cls.director = DIRECTOR_PATH.read_text(encoding="utf-8")
        cls.flow = FLOW_PATH.read_text(encoding="utf-8")

    def canonical_mission_ids(self):
        return re.findall(
            r'new CampaignMission\("([0-9]{2}-[0-9]{2})"',
            self.campaign
        )

    def test_freedom_catalog_covers_all_fifteen_canonical_missions_in_order(self):
        self.assertEqual(1, self.content["schemaVersion"])
        self.assertEqual("DEAD-EARTH", self.content["product"])
        authored = [item["missionId"] for item in self.content["missions"]]
        self.assertEqual(15, len(authored))
        self.assertEqual(self.canonical_mission_ids(), authored)

    def test_each_mission_has_three_unique_stable_approaches(self):
        all_ids = []
        for mission in self.content["missions"]:
            options = mission["options"]
            self.assertEqual(3, len(options), mission["missionId"])
            ids = [item["id"] for item in options]
            self.assertEqual(len(ids), len(set(ids)), mission["missionId"])
            self.assertEqual([-1, 0, 1], sorted(item["entryLane"] for item in options),
                             mission["missionId"] + " must expose left, centre, and right insertion lanes")
            for option in options:
                self.assertTrue(option["id"].startswith(mission["missionId"] + "."))
                self.assertRegex(option["id"], r"^[a-z0-9.-]+$")
                self.assertTrue(option["titleEn"].strip())
                self.assertTrue(option["titleFa"].strip())
                self.assertTrue(option["descriptionEn"].strip())
                self.assertTrue(option["descriptionFa"].strip())
                self.assertTrue(option["consequenceEn"].strip())
                self.assertTrue(option["consequenceFa"].strip())
                self.assertIn(option["signalKind"], range(0, 11))
                self.assertIn(option["entryLane"], (-1, 0, 1))
                self.assertGreaterEqual(option["strength"], 0.0)
                self.assertLessEqual(option["strength"], 1.0)
            all_ids.extend(ids)
        self.assertEqual(45, len(all_ids))
        self.assertEqual(len(all_ids), len(set(all_ids)))

    def test_runtime_flow_presents_and_commits_approach(self):
        self.assertIn("ShowApproachBriefing", self.flow)
        self.assertIn("CampaignApproachLibrary.FindMission", self.flow)
        self.assertIn("Director.ResolveApproach(option.id)", self.flow)
        self.assertIn("HasResolvedApproach", self.director)
        self.assertIn("campaign.approach.resolved", self.director)
        self.assertIn("WorldMemoryLedger.TryAppendCampaignEvent", self.director)
        self.assertIn("ReportSignalOnce", self.director)

    def test_canonical_story_choices_and_endings_remain_owned_by_campaign_content(self):
        choices = re.findall(r'new CampaignChoice\("choice\.', self.campaign)
        self.assertEqual(6, len(choices))
        self.assertIn("ending.truth", self.director)
        self.assertIn("ending.sacrifice", self.director)
        self.assertIn("ending.escape", self.director)


if __name__ == "__main__":
    unittest.main()
