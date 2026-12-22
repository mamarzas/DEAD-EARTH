import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from audit_unity_structure import audit_project


class UnityStructureAuditTests(unittest.TestCase):
    def make_project(self, root: Path) -> str:
        assets = root / "Assets" / "Scenes"
        assets.mkdir(parents=True)
        project_settings = root / "ProjectSettings"
        project_settings.mkdir()
        (root / "Packages").mkdir()
        (root / "Packages" / "packages-lock.json").write_text("{}", encoding="utf-8")
        (project_settings / "ProjectSettings.asset").write_text("%YAML 1.1\n", encoding="utf-8")

        scene = assets / "MainMenu.unity"
        scene.write_text("%YAML 1.1\n", encoding="utf-8")
        guid = "a" * 32
        Path(str(scene) + ".meta").write_text(
            "fileFormatVersion: 2\nguid: " + guid + "\n", encoding="utf-8"
        )
        (project_settings / "EditorBuildSettings.asset").write_text(
            "%YAML 1.1\nEditorBuildSettings:\n  m_Scenes:\n"
            "  - enabled: 1\n    path: Assets/Scenes/MainMenu.unity\n"
            "    guid: " + guid + "\n",
            encoding="utf-8",
        )
        return guid

    def test_valid_project_has_no_errors(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.make_project(root)
            result = audit_project(root)
            self.assertEqual([], result["errors"])
            self.assertEqual(1, result["stats"]["build_scene_count"])

    def test_duplicate_guid_is_rejected(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.make_project(root)
            other = root / "Assets" / "Other.cs"
            other.write_text("class Other {}", encoding="utf-8")
            Path(str(other) + ".meta").write_text(
                "fileFormatVersion: 2\nguid: " + "a" * 32 + "\n",
                encoding="utf-8",
            )
            result = audit_project(root)
            self.assertTrue(any("Duplicate Unity GUID" in item for item in result["errors"]))

    def test_missing_core_metadata_is_rejected(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.make_project(root)
            script = root / "Assets" / "Broken.cs"
            script.write_text("class Broken {}", encoding="utf-8")
            result = audit_project(root)
            self.assertTrue(any("Core Unity asset lacks stable .meta" in item
                                for item in result["errors"]))

    def test_build_scene_guid_mismatch_is_rejected(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.make_project(root)
            settings = root / "ProjectSettings" / "EditorBuildSettings.asset"
            settings.write_text(
                "%YAML 1.1\nEditorBuildSettings:\n  m_Scenes:\n"
                "  - enabled: 1\n    path: Assets/Scenes/MainMenu.unity\n"
                "    guid: " + "b" * 32 + "\n",
                encoding="utf-8",
            )
            result = audit_project(root)
            self.assertTrue(any("Build scene GUID mismatch" in item
                                for item in result["errors"]))


if __name__ == "__main__":
    unittest.main()
