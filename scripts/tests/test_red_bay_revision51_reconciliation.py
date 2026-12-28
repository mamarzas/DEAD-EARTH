import json
import math
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
LANDING = ROOT / "Assets" / "Resources" / "Landing.json"
FIELD_DATA = ROOT / "Assets" / "Scripts" / "World" / "FieldData.cs"
FIELD_ACTOR = ROOT / "Assets" / "Scripts" / "Characters" / "FieldActor.cs"
QUIET_LANDING = ROOT / "Assets" / "Scripts" / "Story" / "QuietLanding.cs"
ENCOUNTER_RULES = ROOT / "Assets" / "Scripts" / "Combat" / "Mission0101EncounterRules.cs"


def load_layout():
    return json.loads(LANDING.read_text(encoding="utf-8"))


def point_in_rect(point, rect):
    x, z = point
    x_min, x_max, z_min, z_max = rect
    return x_min <= x <= x_max and z_min <= z <= z_max


class RedBayRevision51ReconciliationTests(unittest.TestCase):
    def test_authored_patrol_contract_remains_seventeen_unique_routes(self):
        layout = load_layout()
        ids = [route["id"] for route in layout["enemies"]]
        self.assertEqual(17, len(ids))
        self.assertEqual(len(ids), len(set(ids)))
        rules = ENCOUNTER_RULES.read_text(encoding="utf-8")
        for patrol_id in ids:
            self.assertIn(f'"{patrol_id}"', rules)

    def test_river_b_endpoints_fit_the_cave_agent_clearance(self):
        layout = load_layout()
        patrol = next(route for route in layout["enemies"] if route["id"] == "river.b")
        safe_half_width = 4.70 / 2.0 - 0.35
        self.assertEqual((1.0, -1.5), (patrol["x"], patrol["x2"]))
        self.assertLessEqual(abs(patrol["x"]), safe_half_width)
        self.assertLessEqual(abs(patrol["x2"]), safe_half_width)
        self.assertTrue(224.0 <= patrol["z"] <= 256.0)
        self.assertTrue(224.0 <= patrol["z2"] <= 256.0)

    def test_forest_patrol_uses_the_open_west_observation_lane(self):
        layout = load_layout()
        objective = next(item for item in layout["targets"] if item["id"] == "forest.patrol")
        patrol = next(route for route in layout["enemies"] if route["id"] == "forest.a")
        foundations = [
            (-31.0, 11.0, 114.0, 146.0),
            (11.0, 27.0, 110.0, 124.0),
        ]
        points = [
            (objective["x"], objective["z"]),
            (patrol["x"], patrol["z"]),
            (patrol["x2"], patrol["z2"]),
        ]
        self.assertEqual((-35, 108), (objective["x"], objective["z"]))
        self.assertEqual(((-34, 118), (-40, 125)),
                         ((patrol["x"], patrol["z"]), (patrol["x2"], patrol["z2"])))
        for point in points:
            self.assertFalse(any(point_in_rect(point, rect) for rect in foundations))
        distances = [
            math.hypot(objective["x"] - patrol[x_key], objective["z"] - patrol[z_key])
            for x_key, z_key in (("x", "z"), ("x2", "z2"))
        ]
        self.assertAlmostEqual(10.0498756, distances[0], places=5)
        self.assertAlmostEqual(17.7200451, distances[1], places=5)

    def test_ground_resolution_is_applied_to_player_targets_and_patrol_posts(self):
        source = QUIET_LANDING.read_text(encoding="utf-8")
        self.assertIn("Instantiate(ajax,ResolveGroundPosition(", source)
        self.assertIn("item.transform.position=ResolveGroundPosition(island.MapPosition(p.Location));", source)
        self.assertIn("patrolStart = ResolveGroundPosition(island.MapPosition(a.Location));", source)
        self.assertIn("patrolEnd = ResolveGroundPosition(", source)
        self.assertIn("y = patrolStart.y", source)
        self.assertIn("y2 = patrolEnd.y", source)
        self.assertIn("const float caveGrade = .021875f;", source)

    def test_patrol_vertical_coordinates_reach_navmesh_sampling(self):
        data = FIELD_DATA.read_text(encoding="utf-8")
        actor = FIELD_ACTOR.read_text(encoding="utf-8")
        self.assertIn("public float y,y2,x2,z2;", data)
        self.assertIn("Point(new Vector3(setup.x, setup.y, setup.z))", actor)
        self.assertIn("Point(new Vector3(setup.x2, setup.y2, setup.z2))", actor)
        self.assertIn("NavMesh.SamplePosition(pos, out sample, 1.25f", actor)


if __name__ == "__main__":
    unittest.main()
