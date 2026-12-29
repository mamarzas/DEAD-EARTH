import unittest
from scripts.validate_redbay_cc0_candidates import validate

class RedBayCc0CandidateRegistryTests(unittest.TestCase):
    def test_registry_is_provenance_complete_and_fail_closed(self):
        messages = validate()
        self.assertTrue(any("unique IDs" in line for line in messages))
        self.assertTrue(any("blocked from runtime promotion" in line for line in messages))
        self.assertTrue(any("CC0 candidates" in line for line in messages))

if __name__ == "__main__":
    unittest.main()
