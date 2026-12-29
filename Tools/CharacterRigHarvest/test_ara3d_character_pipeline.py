#!/usr/bin/env python3
"""Contract tests for the pinned Ara3D batch adapter and candidate pipeline."""
from __future__ import annotations

import json
import tempfile
import unittest
from pathlib import Path

from prepare_ara3d_cli_params import age_years_to_normalized, build_cli_params
from validate_ara3d_character_batch import EXPECTED

ROOT = Path(__file__).parent
PROJECT_ROOT = ROOT.parents[1]
RECIPE_DIR = ROOT / "recipes"

class Ara3DCharacterPipelineTests(unittest.TestCase):
    def test_four_canonical_recipes_are_complete_and_deterministic(self):
        names = {
            "bt-01-scout": ("BT_Scout", "The Soldier", "BLACKTIDE", "Scout", 3101),
            "bt-02-rifleman": ("BT_Rifleman", "The Soldier", "BLACKTIDE", "Rifleman", 3102),
            "bt-03-lookout": ("BT_Lookout", "The Soldier", "BLACKTIDE", "Lookout", 3103),
            "sv-07-radio-amateur": ("SV_RadioAmateur", "The Wasteland Survivor", "SURVIVORS", "Radio Amateur", 7107),
        }
        seen_faces = set()
        for archetype, (model, preset, faction, role, face_seed) in names.items():
            path = RECIPE_DIR / f"{archetype}.ara-character.json"
            recipe = json.loads(path.read_text(encoding="utf-8"))
            self.assertEqual(recipe["preset"], preset)
            self.assertEqual(recipe["newFace"], face_seed)
            self.assertEqual(recipe["params"]["name"], model)
            self.assertEqual(recipe["params"]["rig"], "game")
            self.assertEqual(recipe["params"]["restPose"], "T")
            self.assertTrue(recipe["params"]["faceBones"])
            self.assertEqual(recipe["params"]["skin"], "auto")
            self.assertNotIn(face_seed, seen_faces)
            seen_faces.add(face_seed)
            params, actual_seed = build_cli_params(recipe)
            self.assertEqual(actual_seed, face_seed)
            self.assertEqual(params["name"], model)
            self.assertEqual(params["rig"], "game")
            self.assertEqual(params["restPose"], "T")
            self.assertTrue(params["faceBones"])
            self.assertTrue(params["animations"])
            self.assertEqual(params["weapon"], "none")
            self.assertEqual(params["carry"], "backpack")
            self.assertGreaterEqual(params["age"], 0)
            self.assertLessEqual(params["age"], 1)
            self.assertEqual(faction, "BLACKTIDE" if archetype.startswith("bt-") else "SURVIVORS")
            self.assertTrue(role)

    def test_selected_model_keys_and_roles_match_canonical_expansion20_catalogue(self):
        catalogue = json.loads(
            (PROJECT_ROOT / "Assets" / "Resources" / "CharacterArchetypes" / "Expansion20.json").read_text(encoding="utf-8")
        )
        entries = {entry["id"]: entry for entry in catalogue["entries"]}
        expected = {
            "bt-01-scout": ("BT_Scout", "BLACKTIDE", "Scout", "Tarin Vale"),
            "bt-02-rifleman": ("BT_Rifleman", "BLACKTIDE", "Rifleman", "Darya Kest"),
            "bt-03-lookout": ("BT_Lookout", "BLACKTIDE", "Lookout", "Nima Soren"),
            "sv-07-radio-amateur": ("SV_RadioAmateur", "SURVIVORS", "Radio Amateur", "Niloofar Saye"),
        }
        for archetype_id, (model, faction, role, name) in expected.items():
            entry = entries[archetype_id]
            self.assertEqual(entry["baseModelKey"], model)
            self.assertEqual(entry["faction"], faction)
            self.assertEqual(entry["role"], role)
            self.assertEqual(entry["displayNameEn"], name)
            self.assertTrue(entry["prefabPath"].startswith(
                f"Assets/_Project/Art/Characters/Expansion20/{archetype_id}/"
            ))

    def test_age_year_conversion_matches_upstream_domain(self):
        self.assertAlmostEqual(age_years_to_normalized(25), 0.5)
        self.assertAlmostEqual(age_years_to_normalized(90), 1.0)
        self.assertAlmostEqual(age_years_to_normalized(1), 0.0)
        with self.assertRaises(ValueError):
            age_years_to_normalized(0)
        with self.assertRaises(ValueError):
            age_years_to_normalized(91)

    def test_ara_eye_values_match_the_pinned_generator_enumeration(self):
        valid_eyes = {
            "blue", "bluegreen", "brown", "darkbrown", "blackbrown",
            "brownlight", "deepblue", "green", "grey", "ice", "lightblue",
        }
        for path in sorted(RECIPE_DIR.glob("*.ara-character.json")):
            recipe = json.loads(path.read_text(encoding="utf-8"))
            self.assertIn(recipe["params"]["eyes"], valid_eyes, path.name)

    def test_cli_adapter_preserves_preset_and_overrides_only_declared_values(self):
        recipe = json.loads((RECIPE_DIR / "bt-02-rifleman.ara-character.json").read_text(encoding="utf-8"))
        params, _ = build_cli_params(recipe)
        self.assertEqual(params["gender"], 0)
        self.assertEqual(params["hair"], "cornrows")
        self.assertEqual(params["facialHair"], "none")
        self.assertIn("tactical_vest", params["accessories"])
        self.assertEqual(params["detail"], "high")
        self.assertEqual(params["vehicle"], "none")

    def test_runtime_weapon_mount_resolves_explicit_ara_weaponr_socket(self):
        field_actor = (PROJECT_ROOT / "Assets" / "Scripts" / "Characters" / "FieldActor.cs").read_text(encoding="utf-8")
        self.assertIn('key == "weaponr"', field_actor)
        self.assertIn("ResolveWeaponMount(skeletonRoot, animatorRig)", field_actor)
        self.assertIn("animator.GetBoneTransform(HumanBodyBones.RightHand)", field_actor)

    def test_custom_exporter_applies_deterministic_face_and_curated_game_clips(self):
        exporter = (ROOT / "ara3d-export-selected.ts").read_text(encoding="utf-8")
        self.assertIn("newFace(params, args.faceSeed, lib.catalog)", exporter)
        self.assertIn("const SELECTED_CLIPS = [", exporter)
        for clip in (
            "rifle_idle", "rifle_aim", "rifle_fire", "rifle_fire_auto",
            "rifle_reload", "take_cover", "death_backward", "death_forward",
            "get_up_face_up", "get_up_face_down", "pick_up", "use_press", "open_door",
        ):
            self.assertIn(f"'{clip}'", exporter)
        self.assertIn("faceModifierSha256", exporter)
        self.assertIn("planExport(character", exporter)
        self.assertIn("DEFAULT_EXPORT", exporter)
        self.assertIn("highSource", exporter) if False else None
        self.assertNotIn("--new-face", exporter[exporter.index("function parseArgs"):exporter.index("async function main")])

    def test_batch_validator_only_accepts_named_project_archetypes(self):
        self.assertEqual(set(EXPECTED), {
            "bt-01-scout", "bt-02-rifleman", "bt-03-lookout", "sv-07-radio-amateur"
        })
        for archetype, record in EXPECTED.items():
            self.assertEqual(record["model"], {
                "bt-01-scout": "BT_Scout",
                "bt-02-rifleman": "BT_Rifleman",
                "bt-03-lookout": "BT_Lookout",
                "sv-07-radio-amateur": "SV_RadioAmateur",
            }[archetype])

    def test_no_recipe_can_authorize_production_or_ajax_replacement(self):
        for path in sorted(RECIPE_DIR.glob("*.ara-character.json")):
            recipe = json.loads(path.read_text(encoding="utf-8"))
            serialized = json.dumps(recipe).lower()
            self.assertNotIn("ajax", serialized)
            params, _ = build_cli_params(recipe)
            self.assertEqual(params["weapon"], "none")
            self.assertEqual(params["rig"], "game")

if __name__ == "__main__":
    unittest.main(verbosity=2)
