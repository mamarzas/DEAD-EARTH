import unittest
from scripts.validate_redbay_cc0_placements import validate

class RedBayCc0PlacementTests(unittest.TestCase):
    def test_map_placements_are_deterministic_and_clear_of_routes(self):
        messages = validate()
        self.assertTrue(any("35 deterministic" in line for line in messages))
        self.assertTrue(any("route corridors" in line for line in messages))
        self.assertTrue(any("review-only" in line for line in messages))

if __name__ == "__main__":
    unittest.main()
