import json
import sys
import unittest
from pathlib import Path

SCRIPTS = Path(__file__).resolve().parents[1]
ROOT = SCRIPTS.parent
sys.path.insert(0, str(SCRIPTS))

from audit_character_expansion import validate_catalog


class CharacterExpansionAuditTests(unittest.TestCase):
    def setUp(self):
        self.catalog = json.loads(
            (ROOT / "Assets/Resources/CharacterArchetypes/Expansion20.json").read_text(encoding="utf-8")
        )

    def test_committed_roster_has_thirty_four_complete_designs(self):
        self.assertEqual([], validate_catalog(self.catalog))
        for entry in self.catalog["entries"]:
            for field in ("backstory", "motivation", "secret", "characterArc", "voiceProfile", "combatBehavior"):
                self.assertTrue(entry.get(field), f"{entry.get(chr(105)+chr(100))} missing {field}")

    def test_duplicate_ids_and_prefab_paths_are_rejected(self):
        broken = json.loads(json.dumps(self.catalog))
        broken["entries"][1]["id"] = broken["entries"][0]["id"]
        broken["entries"][1]["prefabPath"] = broken["entries"][0]["prefabPath"]
        errors = validate_catalog(broken)
        self.assertTrue(any("Duplicate character id" in error for error in errors))
        self.assertTrue(any("Duplicate prefab path" in error for error in errors))

    def test_faction_or_alignment_drift_is_rejected(self):
        broken = json.loads(json.dumps(self.catalog))
        broken["entries"][0]["faction"] = "SURVIVORS"
        errors = validate_catalog(broken)
        self.assertTrue(any("SURVIVORS must be allied" in error for error in errors))
        self.assertTrue(any("Expected 20 BLACKTIDE" in error for error in errors))

    def test_missing_teeth_or_hair_design_is_rejected(self):
        broken = json.loads(json.dumps(self.catalog))
        broken["entries"][0]["teeth"] = ""
        broken["entries"][0]["hair"] = ""
        errors = validate_catalog(broken)
        self.assertTrue(any("missing teeth" in error for error in errors))
        self.assertTrue(any("missing hair" in error for error in errors))


if __name__ == "__main__":
    unittest.main()
