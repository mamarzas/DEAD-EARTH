import copy
import json
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts"))
import validate_mission_environment as validator


class MissionEnvironmentProductionTests(unittest.TestCase):
    def setUp(self):
        self.environment = json.loads((ROOT / validator.ENVIRONMENT_PATH).read_text(encoding="utf-8"))
        self.loot = json.loads((ROOT / validator.LOOT_PATH).read_text(encoding="utf-8"))

    def test_all_fifteen_missions_have_five_authored_zones(self):
        self.assertEqual([], validator.validate_documents(ROOT))
        self.assertEqual(15, len(self.environment["missions"]))
        self.assertTrue(all(len(mission["zones"]) == 5 for mission in self.environment["missions"]))

    def test_environment_archetype_references_are_validated(self):
        broken = copy.deepcopy(self.environment)
        broken["missions"][0]["zones"][0]["buildingPlacements"][0]["archetypeId"] = "missing_building"
        errors = validator.validate_documents(ROOT, environment=broken)
        self.assertTrue(any("unknown building missing_building" in error for error in errors))

    def test_every_mission_has_stable_contextual_loot(self):
        self.assertEqual(15, len(self.loot["missions"]))
        pickup_ids = [p["pickupId"] for mission in self.loot["missions"] for p in mission["placements"]]
        self.assertEqual(len(pickup_ids), len(set(pickup_ids)))
        self.assertGreaterEqual(len(pickup_ids), 45)

    def test_duplicate_pickup_ids_are_rejected(self):
        broken = copy.deepcopy(self.loot)
        broken["missions"][1]["placements"][0]["pickupId"] = broken["missions"][0]["placements"][0]["pickupId"]
        errors = validator.validate_documents(ROOT, loot=broken)
        self.assertTrue(any("duplicate stable pickup ID" in error for error in errors))

    def test_vehicle_cannot_be_placed_inside_a_building_footprint(self):
        broken = copy.deepcopy(self.environment)
        first_zone = broken["missions"][0]["zones"][0]
        vehicle = first_zone["vehiclePlacements"][0]
        building = first_zone["buildingPlacements"][0]
        vehicle["u"] = building["u"]
        vehicle["v"] = building["v"]
        errors = validator.validate_documents(ROOT, environment=broken)
        self.assertTrue(any("overlaps building" in error for error in errors))

    def test_unimplemented_interactions_are_never_claimed(self):
        broken = copy.deepcopy(self.environment)
        broken["runtimeContract"]["drivableVehicles"] = True
        errors = validator.validate_documents(ROOT, environment=broken)
        self.assertTrue(any("must not claim unimplemented drivableVehicles" in error for error in errors))


if __name__ == "__main__":
    unittest.main()
