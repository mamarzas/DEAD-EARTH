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


    def test_chapter01_audit_counts_fifty_profiles_and_twenty_blacktide_archetypes(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.make_project(root)
            landing = {"enemies": [
                {"id": f"01-01-{i:02d}", "model": "Sentry" if i % 2 == 0 else "Warden"}
                for i in range(17)
            ]}
            (root / "Assets/Resources/Landing.json").write_text(json.dumps(landing), encoding="utf-8")

            (root / "Assets/Resources/Campaign").mkdir(parents=True)
            layouts = {"layouts": [
                {"missionId": "01-02", "data": {"enemies": [
                    {"id": f"01-02-{i:02d}", "model": "Sentry" if i % 2 == 0 else "Warden"}
                    for i in range(17)
                ]}},
                {"missionId": "01-03", "data": {"enemies": [
                    {"id": f"01-03-{i:02d}", "model": "Sentry" if i % 2 == 0 else "Warden"}
                    for i in range(16)
                ]}},
            ]}
            (root / "Assets/Resources/Campaign/MissionLayouts.json").write_text(
                json.dumps(layouts), encoding="utf-8"
            )

            all_ids = [entry["id"] for entry in landing["enemies"]]
            all_ids += [entry["id"] for layout in layouts["layouts"] for entry in layout["data"]["enemies"]]
            (root / "Assets/Resources/EnemyProfiles").mkdir(parents=True)
            squads = (
                ["coast-observation-a"] * 4 + ["coast-observation-b"] * 2
                + ["forest-trackers-a"] * 7 + ["deep-recon-a"] * 6
                + ["perimeter-security-a"] * 8 + ["blacksite-garrison-a"] * 9
                + ["rapid-response-a"] * 7 + ["river-interdiction-a"] * 7
            )
            commanders = {0, 4, 11, 18, 25, 32, 39, 45, 48}
            profiles = {"version": 2, "profiles": [
                {"id": item, "callSign": f"CALL-{i:02d}",
                 "displayNameEn": f"Enemy {i:02d}", "displayNameFa": f"دشمن {i:02d}",
                 "archetypeId": f"bt-{(i % 20) + 1:02d}",
                 "squadId": squads[i], "commandGroupId": "redbay-command",
                 "isCommander": i in commanders,
                 "knowledgeTier": "unit" if i in commanders else "local",
                 "biographyEn": "Bio", "biographyFa": "شرح", "taskEn": "Task",
                 "taskFa": "وظیفه", "routineStyle": "look",
                 "vigilanceScale": 1.0, "patienceScale": 1.0, "memoryScale": 1.0,
                 "listeningScale": 1.0, "communicationBias": 1.0,
                 "riskTolerance": 0.5, "teamTrust": 0.8,
                 "routinePauseMin": 1.1, "routinePauseMax": 2.8}
                for i, item in enumerate(all_ids)
            ]}
            (root / "Assets/Resources/EnemyProfiles/Chapter01.json").write_text(
                json.dumps(profiles), encoding="utf-8"
            )

            (root / "Assets/Resources/CharacterArchetypes").mkdir(parents=True)
            archetypes = {"entries": [
                {"id": f"bt-{i + 1:02d}", "faction": "BLACKTIDE"} for i in range(20)
            ] + [
                {"id": f"survivor-{i}", "faction": "SURVIVORS"} for i in range(7)
            ] + [
                {"id": f"infected-{i}", "faction": "INFECTED"} for i in range(7)
            ]}
            (root / "Assets/Resources/CharacterArchetypes/Expansion20.json").write_text(
                json.dumps(archetypes), encoding="utf-8"
            )

            report = build_report(root, target=5, archetype_target=20)
            self.assertEqual(report["chapter01_enemy_spawn_entries"], 50)
            self.assertEqual(report["chapter01_mission_enemy_spawn_counts"],
                             {"01-01": 17, "01-02": 17, "01-03": 16})
            self.assertEqual(report["chapter01_enemy_profile_count"], 50)
            self.assertEqual(report["chapter01_missing_profile_ids"], [])
            self.assertEqual(report["chapter01_orphan_profile_ids"], [])
            self.assertEqual(report["blacktide_archetype_count"], 20)
            self.assertTrue(report["chapter01_profile_archetype_refs_valid"])
            self.assertTrue(report["chapter01_squad_distribution_valid"])
            self.assertTrue(report["chapter01_roster_valid"])

    def test_does_not_infer_a_repository_license(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.make_project(root)
            report = build_report(root)
            self.assertEqual(report["root_license_files"], [])


if __name__ == "__main__":
    unittest.main()
