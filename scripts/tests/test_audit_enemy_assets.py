import json
import sys
import tempfile
import unittest
from pathlib import Path

SCRIPTS = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(SCRIPTS))

from audit_enemy_assets import build_report  # noqa: E402


class EnemyAssetAuditTests(unittest.TestCase):
    def make_project(self, root: Path) -> None:
        (root / "Assets/Resources/Models").mkdir(parents=True)
        (root / "Assets/Prefabs/Enemies").mkdir(parents=True)
        (root / "ProjectSettings").mkdir()
        (root / "Packages").mkdir()
        landing = {
            "enemies": [
                {"id": "one", "model": "Sentry"},
                {"id": "two", "model": "Sentry"},
                {"id": "three", "model": "Warden"},
            ]
        }
        (root / "Assets/Resources/Landing.json").write_text(
            json.dumps(landing), encoding="utf-8"
        )
        for model in ("Sentry", "SentryMobile", "Warden", "WardenMobile"):
            (root / f"Assets/Resources/Models/{model}.bytes").write_bytes(b"glTF-test")
        for prefab in ("Sentry", "Warden"):
            (root / f"Assets/Prefabs/Enemies/{prefab}.prefab").write_text("---\n", encoding="utf-8")

    def test_counts_unique_models_not_mobile_payloads_or_spawns(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.make_project(root)
            report = build_report(root, target=20)
            self.assertEqual(report["runtime_enemy_spawn_entries"], 3)
            self.assertEqual(report["runtime_enemy_model_keys"], ["Sentry", "Warden"])
            self.assertEqual(report["unique_runtime_enemy_model_count"], 2)
            self.assertEqual(report["enemy_model_payload_file_count"], 4)
            self.assertEqual(report["enemy_prefab_count"], 2)
            self.assertEqual(report["target_gap"], 18)

    def test_reports_missing_runtime_model_reference(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.make_project(root)
            landing = json.loads((root / "Assets/Resources/Landing.json").read_text(encoding="utf-8"))
            landing["enemies"].append({"id": "missing", "model": "NotImported"})
            (root / "Assets/Resources/Landing.json").write_text(json.dumps(landing), encoding="utf-8")
            report = build_report(root)
            self.assertEqual(report["missing_runtime_model_keys"], ["NotImported"])

    def test_does_not_infer_a_repository_license(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.make_project(root)
            report = build_report(root)
            self.assertEqual(report["root_license_files"], [])


if __name__ == "__main__":
    unittest.main()
