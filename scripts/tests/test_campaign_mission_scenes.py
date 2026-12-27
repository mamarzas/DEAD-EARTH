import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts"))
import validate_campaign_mission_scenes as validator


class CampaignMissionSceneTests(unittest.TestCase):
    def test_all_scene_and_layout_contracts_pass(self):
        self.assertEqual([], validator.validate(ROOT))

    def test_catalog_contains_fifteen_unique_ids(self):
        missions = validator.canonical_missions(ROOT)
        ids = [mission["id"] for mission in missions]
        self.assertEqual(15, len(missions))
        self.assertEqual(15, len(set(ids)))
        self.assertEqual("01-01", ids[0])
        self.assertEqual("05-03", ids[-1])

    def test_scene_name_mapping_preserves_opening_scene(self):
        self.assertEqual("Chapter01", validator.scene_name("01-01"))
        self.assertEqual("Mission0102", validator.scene_name("01-02"))
        self.assertEqual("Mission0503", validator.scene_name("05-03"))


    def test_android_builder_preserves_and_validates_the_authored_build_scene_list(self):
        source = (ROOT / "Assets" / "Editor" / "FieldBuild.cs").read_text(encoding="utf-8")
        self.assertIn("GetValidatedBuildScenes()", source)
        self.assertIn("CampaignContent.Missions", source)
        self.assertIn("EditorBuildSettings.scenes", source)
        self.assertNotIn("EditorBuildSettings.scenes=new[]", source)
        self.assertNotIn("static readonly string[] Scenes", source)


if __name__ == "__main__":
    unittest.main()
