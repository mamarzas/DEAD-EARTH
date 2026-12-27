import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


class AndroidBuildScenePreservationTests(unittest.TestCase):
    def setUp(self):
        self.builder = (ROOT / "Assets" / "Editor" / "FieldBuild.cs").read_text(encoding="utf-8")
        self.build_settings = (ROOT / "ProjectSettings" / "EditorBuildSettings.asset").read_text(encoding="utf-8")
        self.campaign = (ROOT / "Assets" / "Scripts" / "Story" / "CampaignContent.cs").read_text(encoding="utf-8")

    def test_android_prepare_validates_without_replacing_editor_build_settings(self):
        self.assertIn("internal static string[] GetValidatedBuildScenes()", self.builder)
        self.assertIn("EditorBuildSettings.scenes", self.builder)
        self.assertIn("CampaignContent.Missions", self.builder)
        self.assertNotIn("EditorBuildSettings.scenes=new[]", self.builder)
        self.assertNotIn("EditorBuildSettings.scenes = new[]", self.builder)
        self.assertNotIn("static readonly string[] Scenes", self.builder)

    def test_android_player_build_uses_the_complete_validated_scene_list(self):
        self.assertIn("scenes = GetValidatedBuildScenes()", self.builder)

    def test_android_prepare_and_player_build_confirm_project_settings_mutation(self):
        self.assertIn("EditorDestructiveOperationGuard.Confirm", self.builder)
        self.assertIn("private static void PrepareAndroidSettings()", self.builder)
        self.assertIn("private static void Build(bool release)", self.builder)
        self.assertIn("bool previousBuildAppBundle = EditorUserBuildSettings.buildAppBundle", self.builder)
        self.assertIn("EditorUserBuildSettings.buildAppBundle = previousBuildAppBundle", self.builder)
        self.assertIn("ProjectSettings/QualitySettings.asset", self.builder)
        self.assertIn("ProjectSettings/GraphicsSettings.asset", self.builder)


    def test_all_fifteen_mission_scenes_are_enabled_in_the_current_project(self):
        mission_ids = re.findall(r'new CampaignMission\("(\d{2})-(\d{2})"', self.campaign)
        self.assertEqual(15, len(mission_ids))
        entries = re.findall(
            r"- enabled: (\d)\s+path: ([^\n]+)\s+guid: ([0-9a-f]{32})",
            self.build_settings,
        )
        enabled_paths = {path for enabled, path, _ in entries if enabled == "1"}
        self.assertIn("Assets/Scenes/MainMenu.unity", enabled_paths)
        self.assertIn("Assets/Scenes/Chapter01.unity", enabled_paths)
        expected = {
            "Assets/Scenes/" + ("Chapter01" if mission == "01-01"
                else "Mission" + mission.replace("-", "")) + ".unity"
            for mission in ("-".join(parts) for parts in mission_ids)
        }
        self.assertTrue(expected.issubset(enabled_paths),
            "Android Build Settings is missing enabled campaign scenes: " +
            ", ".join(sorted(expected - enabled_paths)))


if __name__ == "__main__":
    unittest.main()
