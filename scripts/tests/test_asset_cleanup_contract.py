import pathlib
import re
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]


class RepositoryCleanupContractTests(unittest.TestCase):
    def test_duplicate_and_bulk_intake_roots_are_absent(self):
        for relative in ("DEAD-EARTH", "IMPORT_EXTRACTED", "SourceIntake"):
            with self.subTest(path=relative):
                self.assertFalse((ROOT / relative).exists())

    def test_retired_low_poly_quarantine_is_absent(self):
        self.assertFalse((ROOT / "ArtSource" / "Quarantine" / "LowPolyWeaponCandidates").exists())

    def test_legacy_red_bay_builder_is_absent_and_current_builder_exists(self):
        self.assertFalse((ROOT / "Assets" / "Editor" / "RedBayTerrainBuilder.cs").exists())
        self.assertTrue((ROOT / "Assets" / "Editor" / "RedBayOpenWorldBuilder.cs").is_file())

    def test_all_campaign_weapon_visual_references_resolve_to_glb_payloads(self):
        expected = {
            "ViperSMG": "q-guns50-submachinegun-1",
            "Breach12": "q-guns50-shotgun-1",
            "SentinelAR": "q-guns50-assaultrifle2-1",
            "Longwatch": "q-guns50-sniperrifle-1",
        }
        weapons = ROOT / "Assets" / "Resources" / "Weapons"
        models = ROOT / "Assets" / "Resources" / "Models" / "Imported" / "Weapons"
        for weapon_id, model_key in expected.items():
            with self.subTest(weapon=weapon_id):
                text = (weapons / f"{weapon_id}.asset").read_text(encoding="utf-8")
                self.assertRegex(
                    text,
                    r"(?m)^\s*visualModelName:\s*" + re.escape(model_key) + r"\s*$",
                    msg=f"{weapon_id} lost its assigned visual model key",
                )
                payload = models / f"{model_key}.glb"
                self.assertTrue(payload.is_file(), f"Missing runtime model: {payload}")
                self.assertEqual(payload.read_bytes()[:4], b"glTF")

    def test_runtime_loader_uses_the_imported_weapon_resource_path(self):
        source = (ROOT / "Assets" / "Scripts" / "World" / "FieldModels.cs").read_text(encoding="utf-8")
        self.assertIn('Resources.Load<GameObject>("Models/Imported/Weapons/" + name)', source)

    def test_editor_destructive_operations_use_a_central_fail_closed_guard(self):
        guard = ROOT / "Assets" / "Editor" / "EditorDestructiveOperationGuard.cs"
        self.assertTrue(guard.is_file())
        source = guard.read_text(encoding="utf-8")
        self.assertIn("DEAD_EARTH_DISABLE_DESTRUCTIVE_EDITOR_OPERATIONS", source)
        for relative in (
            "Assets/Editor/RedBayOpenWorldBuilder.cs",
            "Assets/Editor/RedBayRealismAssetBuilder.cs",
            "Assets/Editor/RedBayChapter01HeroAssetBuilder.cs",
            "Assets/Editor/ShoreLandingArtPassBuilder.cs",
        ):
            with self.subTest(path=relative):
                builder = (ROOT / relative).read_text(encoding="utf-8")
                self.assertIn("EditorDestructiveOperationGuard.Confirm", builder)

    def test_cleared_patrol_ids_are_deduplicated_before_save(self):
        source = (ROOT / "Assets" / "Scripts" / "Characters" / "FieldActor.cs").read_text(encoding="utf-8")
        self.assertIn("Array.IndexOf(ids, setup.id) < 0", source)
        self.assertIn("save.clearedPatrolIds = ids", source)

    def test_campaign_save_io_is_debounced_serialized_and_flushed(self):
        source = (ROOT / "Assets" / "Scripts" / "Save" / "AdventureSaveSystem.cs").read_text(encoding="utf-8")
        self.assertIn("WaitForSecondsRealtime(0.65f)", source)
        self.assertIn("Task.Run(() =>", source)
        self.assertIn("JsonUtility.ToJson(Current, false)", source)
        self.assertIn("WaitForPendingSaveWrite();", source)
        delete_start = source.index("public static bool DeleteSave()")
        delete_body = source[delete_start:source.index("static bool IsFinite", delete_start)]
        self.assertLess(delete_body.index("WaitForPendingSaveWrite();"), delete_body.index("File.Delete(paths[i])"))

    def test_game_flow_is_the_single_time_scale_owner_and_reasserts_state_on_focus(self):
        source = (ROOT / "Assets" / "Scripts" / "App" / "GameFlowController.cs").read_text(encoding="utf-8")
        self.assertIn("private void ApplyTimeScaleForState()", source)
        self.assertIn("Time.timeScale = IsFrozenState(State) ? 0f : 1f;", source)
        self.assertIn("private void OnApplicationFocus(bool hasFocus)", source)
        self.assertIn("else ApplyTimeScaleForState();", source)

    def test_unity_bridge_avoids_case_conflicting_root_tools_directory(self):
        self.assertFalse((ROOT / "tools").exists())
        self.assertTrue((ROOT / "scripts" / "bridge" / "unity_bridge_mcp.py").is_file())
        config = (ROOT / ".codex" / "config.toml").read_text(encoding="utf-8")
        self.assertIn("scripts/bridge/unity_bridge_mcp.py", config)


if __name__ == "__main__":
    unittest.main()
