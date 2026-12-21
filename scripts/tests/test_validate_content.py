import json
import sys
import tempfile
import unittest
from pathlib import Path

SCRIPTS = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(SCRIPTS))

from validate_content import build_report  # noqa: E402


class ContentValidationTests(unittest.TestCase):
    def make_project(self, root: Path) -> None:
        resources = root / "Assets/Resources"
        (resources / "EnemyProfiles").mkdir(parents=True)
        (resources / "Models").mkdir()
        for name in ("Radio", "Sentry", "Wreck"):
            (resources / f"Models/{name}.bytes").write_bytes(b"glTF-placeholder")
            (resources / f"Models/{name}.bytes.meta").write_text("guid: test\n", encoding="utf-8")

        landing = {
            "targets": [
                {"id": "shore.radio", "model": "Radio", "en": "Recover radio",
                 "fa": "رادیو را پیدا کن", "action": "Recover", "command": "برداشتن"},
            ],
            "enemies": [{"id": "beach.a", "model": "Sentry"}],
            "props": [{"kind": "Wreck", "x": 0, "y": 0, "z": 1, "a": 0, "s": 1, "r": 1, "h": 1}],
            "missions": [{"id": "01-01", "chapter": 1, "en": "Landing", "fa": "فرود",
                          "premise": "Premise", "location": "Coast", "ids": ["shore.radio"]}],
            "choices": [{"id": "choice.one", "question": "Question", "a": "A", "b": "B"}],
        }
        profile = {
            "id": "beach.a", "callSign": "LARK", "displayNameEn": "Elias",
            "displayNameFa": "الیاس", "biographyEn": "Biography",
            "biographyFa": "زندگی‌نامه", "taskEn": "Task", "taskFa": "وظیفه",
            "portraitResource": "Sentry", "suspiciousEn": "Suspicious",
            "suspiciousFa": "مشکوک", "contactEn": "Contact", "contactFa": "تماس",
            "woundedEn": "Wounded", "woundedFa": "زخمی", "lostEn": "Lost",
            "lostFa": "گم شد", "healthScale": 1, "damageScale": 1,
            "speedScale": 1, "sightScale": 1, "hearingScale": 1,
            "attackIntervalScale": 1, "spreadScale": 1, "coverBias": 0,
            "flankBias": 0, "advanceBias": 0, "retreatBias": 0,
        }
        comms = {"lines": [{"id": "dlg.one", "mission": "01-01", "speaker": "Ajax",
                            "name": "آژاکس", "en": "Stay low", "fa": "پایین بمان",
                            "seconds": 2.5}]}
        (resources / "Landing.json").write_text(json.dumps(landing), encoding="utf-8")
        (resources / "EnemyProfiles/Chapter01.json").write_text(
            json.dumps({"version": 1, "profiles": [profile]}), encoding="utf-8"
        )
        (resources / "Comms.json").write_text(json.dumps(comms), encoding="utf-8")

    def test_valid_content_passes_and_reports_scope(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.make_project(root)
            report = build_report(root)
            self.assertTrue(report["passed"], report["errors"])
            self.assertEqual(report["enemy_spawn_count"], 1)
            self.assertEqual(report["enemy_profile_count"], 1)
            self.assertEqual(report["target_count"], 1)

    def test_duplicate_enemy_profile_id_is_rejected(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.make_project(root)
            path = root / "Assets/Resources/EnemyProfiles/Chapter01.json"
            data = json.loads(path.read_text(encoding="utf-8"))
            data["profiles"].append(data["profiles"][0])
            path.write_text(json.dumps(data), encoding="utf-8")
            report = build_report(root)
            self.assertFalse(report["passed"])
            self.assertTrue(any("duplicate id" in error for error in report["errors"]))

    def test_spawn_without_profile_is_rejected(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.make_project(root)
            path = root / "Assets/Resources/Landing.json"
            data = json.loads(path.read_text(encoding="utf-8"))
            data["enemies"][0]["id"] = "unknown.enemy"
            path.write_text(json.dumps(data), encoding="utf-8")
            report = build_report(root)
            self.assertFalse(report["passed"])
            self.assertTrue(any("missing profile" in error for error in report["errors"]))

    def test_missing_localization_is_rejected(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.make_project(root)
            path = root / "Assets/Resources/EnemyProfiles/Chapter01.json"
            data = json.loads(path.read_text(encoding="utf-8"))
            data["profiles"][0]["displayNameFa"] = ""
            path.write_text(json.dumps(data), encoding="utf-8")
            report = build_report(root)
            self.assertFalse(report["passed"])
            self.assertTrue(any("displayNameFa" in error for error in report["errors"]))

    def test_non_finite_json_constants_are_rejected(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.make_project(root)
            path = root / "Assets/Resources/EnemyProfiles/Chapter01.json"
            text = path.read_text(encoding="utf-8").replace('"healthScale": 1', '"healthScale": NaN')
            path.write_text(text, encoding="utf-8")
            report = build_report(root)
            self.assertFalse(report["passed"])
            self.assertTrue(any("non-standard numeric constant" in error for error in report["errors"]))

    def test_duplicate_json_keys_are_rejected(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.make_project(root)
            path = root / "Assets/Resources/Comms.json"
            path.write_text('{"lines": [], "lines": []}', encoding="utf-8")
            report = build_report(root)
            self.assertFalse(report["passed"])
            self.assertTrue(any("duplicate JSON key" in error for error in report["errors"]))


if __name__ == "__main__":
    unittest.main()
