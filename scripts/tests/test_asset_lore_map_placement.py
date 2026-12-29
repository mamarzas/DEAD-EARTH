import pathlib
import sys
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts"))

from validate_asset_lore_map_registry import validate


class AssetLoreMapPlacementTests(unittest.TestCase):
    def test_registry_covers_all_29_packages_and_preserves_runtime_block(self):
        result = validate()
        self.assertIn("exactly the 29 canonical source packages", result[0])
        self.assertIn("runtime promotion remains blocked", result[3])

    def test_canonical_map_anchors_are_checked_against_existing_coordinates(self):
        result = validate()
        self.assertIn("coordinate anchors match existing canonical", result[2])

    def test_all_packages_have_story_rights_technical_and_constraints(self):
        result = validate()
        self.assertIn("distinct story treatment", result[1])

    def test_registry_is_planning_data_not_a_runtime_approval(self):
        result = validate()
        self.assertIn("does not grant licences", result[4])


if __name__ == "__main__":
    unittest.main()
