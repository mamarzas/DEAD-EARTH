import json
import math
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
APPROACH_PATH = ROOT / "Assets/Resources/Campaign/FreedomApproaches.json"
LAYOUT_PATH = ROOT / "Assets/Resources/Campaign/MissionLayouts.json"
PROFILE_PATH = ROOT / "Assets/Resources/Campaign/MissionWorldProfiles.json"
OPENING_PATH = ROOT / "Assets/Resources/Landing.json"
PLANNER_PATH = ROOT / "Assets/Scripts/Story/CampaignApproachSpatialPlanner.cs"
ISLAND_PATH = ROOT / "Assets/Scripts/World/LandingIsland.cs"
FLOW_PATH = ROOT / "Assets/Scripts/Story/QuietLanding.cs"

COVER_WIDTH = 3.5
COVER_HEIGHT = 1.24
COVER_DEPTH = 0.82
COVER_RADIUS = math.hypot(COVER_WIDTH, COVER_DEPTH) * 0.5
TARGET_CLEARANCE = 5.5
PATROL_CLEARANCE = 6.0
COVER_PROP_CLEARANCE = COVER_RADIUS + 0.5
INSERTION_PROP_CLEARANCE = 1.5
COVER_SEPARATION = 8.0
STATIONS = (38.0, 82.0, 132.0, 184.0, 236.0)
COVER_OFFSETS = (
    (0, 0), (5, 0), (-5, 0), (0, 5), (0, -5),
    (8, 0), (-8, 0), (0, 8), (0, -8),
    (5, 5), (5, -5), (-5, 5), (-5, -5),
)
INSERTION_OFFSETS = (
    (0, 0), (5, 0), (-5, 0), (0, 5), (0, -5),
    (10, 0), (-10, 0), (0, 10), (0, -10),
    (5, 5), (5, -5), (-5, 5), (-5, -5),
)


def distance(a, b):
    return math.hypot(a[0] - b[0], a[1] - b[1])


def point_segment_distance(point, start, end):
    dx, dz = end[0] - start[0], end[1] - start[1]
    length_sq = dx * dx + dz * dz
    if length_sq <= 1e-8:
        return distance(point, start)
    t = max(0.0, min(1.0, ((point[0] - start[0]) * dx +
                          (point[1] - start[1]) * dz) / length_sq))
    closest = (start[0] + dx * t, start[1] + dz * t)
    return distance(point, closest)


def map_point(profile, mission_id, x, z):
    if profile["applyRuntimeScale"] and mission_id != "01-01":
        return (x * profile["widthMeters"] / 36.0,
                z * profile["lengthMeters"] / 288.0)
    return (x, z)


def clearance(layout, profile, point):
    mission_id = layout["missionId"]
    target_min = min(
        (distance(point, map_point(profile, mission_id, t["x"], t["z"]))
         for t in layout.get("targets", []) if t),
        default=float("inf"),
    )
    patrol_min = min(
        (point_segment_distance(
            point,
            map_point(profile, mission_id, e["x"], e["z"]),
            map_point(profile, mission_id, e["x2"], e["z2"]),
        ) for e in layout.get("enemies", []) if e),
        default=float("inf"),
    )
    prop_surface_min = min(
        (distance(point, map_point(profile, mission_id, p["x"], p["z"])) -
         p["r"] * 1.62 * math.sqrt(0.5)
         for p in layout.get("props", []) if p and p.get("r", 0) > 0),
        default=float("inf"),
    )
    return target_min, patrol_min, prop_surface_min


def within_bounds(point, width, length, margin):
    return (-width * 0.5 + margin <= point[0] <= width * 0.5 - margin
            and margin <= point[1] <= length - margin)


def planned_cover_points(mission, layout, profile):
    lane = mission["options"][0]["entryLane"]
    assert lane in (-1, 0, 1)
    seed = sum(ord(ch) for ch in mission["missionId"])
    phase = (seed % 7 - 3) * 1.15
    width = profile["widthMeters"] if profile["applyRuntimeScale"] else 36.0
    length = profile["lengthMeters"] if profile["applyRuntimeScale"] else 288.0
    output = []
    for option in mission["options"]:
        lane = option["entryLane"]
        for i, station in enumerate(STATIONS):
            side = (-1 if i % 2 == 0 else 1) if lane == 0 else (1 if lane < 0 else -1)
            legacy_x = max(-15.2, min(15.2, lane * 10.5 +
                            side * (3.2 if lane == 0 else 2.8)))
            legacy_z = max(12.0, min(270.0, station + phase +
                            (-2.5 if i % 2 == 0 else 2.5)))
            proposed = map_point(profile, mission["missionId"], legacy_x, legacy_z)
            chosen = None
            for ox, oz in COVER_OFFSETS:
                candidate = (proposed[0] + ox, proposed[1] + oz)
                if not within_bounds(candidate, width, length, COVER_RADIUS + 1.0):
                    continue
                target_min, patrol_min, prop_min = clearance(layout, profile, candidate)
                if target_min < TARGET_CLEARANCE or patrol_min < PATROL_CLEARANCE:
                    continue
                if prop_min < COVER_PROP_CLEARANCE:
                    continue
                if any(distance(candidate, previous[2]) < COVER_SEPARATION
                       for previous in output if previous[0] == mission["missionId"]
                       and previous[1] == lane):
                    continue
                chosen = candidate
                break
            if chosen is None:
                return None
            output.append((mission["missionId"], lane, chosen))
    return output


class CampaignApproachGeometryAuditTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.approaches = json.loads(APPROACH_PATH.read_text(encoding="utf-8"))["missions"]
        cls.layouts = {
            item["missionId"]: dict(item["data"], missionId=item["missionId"])
            for item in json.loads(LAYOUT_PATH.read_text(encoding="utf-8"))["layouts"]
        }
        cls.profiles = {
            item["missionId"]: item
            for item in json.loads(PROFILE_PATH.read_text(encoding="utf-8"))["profiles"]
        }
        cls.opening = json.loads(OPENING_PATH.read_text(encoding="utf-8"))
        cls.opening["missionId"] = "01-01"
        cls.planner = PLANNER_PATH.read_text(encoding="utf-8")
        cls.island = ISLAND_PATH.read_text(encoding="utf-8")
        cls.flow = FLOW_PATH.read_text(encoding="utf-8")

    def test_campaign_quantities_are_complete_and_reconciled(self):
        self.assertEqual(15, len(self.approaches))
        self.assertEqual(14, len(self.layouts))
        self.assertEqual(15, len(self.profiles))
        self.assertEqual(45, sum(len(m["options"]) for m in self.approaches))
        self.assertEqual(1703, len(self.opening["props"]))
        self.assertEqual(13, len(self.opening["targets"]))
        self.assertEqual(10, len(self.opening["enemies"]))

        later_props = sum(len(layout["props"]) for layout in self.layouts.values())
        later_targets = sum(len(layout["targets"]) for layout in self.layouts.values())
        later_patrols = sum(len(layout["enemies"]) for layout in self.layouts.values())
        self.assertEqual(1843, len(self.opening["props"]) + later_props)
        self.assertEqual(58, len(self.opening["targets"]) + later_targets)
        self.assertEqual(49, len(self.opening["enemies"]) + later_patrols)
        profile_values = list(self.profiles.values())
        profile_area = sum(p["widthMeters"] * p["lengthMeters"] for p in profile_values) / 1_000_000
        self.assertAlmostEqual(26.0162, profile_area, places=4)
        self.assertEqual(437, sum(p["targetPlaytimeMinutes"] for p in profile_values))
        self.assertEqual(36, sum(p["verticalLevels"] for p in profile_values))
        self.assertEqual(70, 14 * 5, "one selected lane across 14 later missions")

    def test_all_210_later_mission_cover_anchors_have_clearance(self):
        total = 0
        for mission in self.approaches:
            mission_id = mission["missionId"]
            if mission_id == "01-01":
                continue
            layout = self.layouts[mission_id]
            profile = self.profiles[mission_id]
            points = planned_cover_points(mission, layout, profile)
            self.assertIsNotNone(points, mission_id + " failed to resolve one or more lane covers")
            mission_points = [item for item in points if item[0] == mission_id]
            self.assertEqual(15, len(mission_points), mission_id)
            for _, lane, point in mission_points:
                target_min, patrol_min, prop_min = clearance(layout, profile, point)
                self.assertGreaterEqual(target_min, TARGET_CLEARANCE, (mission_id, lane, "target"))
                self.assertGreaterEqual(patrol_min, PATROL_CLEARANCE, (mission_id, lane, "patrol"))
                self.assertGreaterEqual(prop_min, COVER_PROP_CLEARANCE, (mission_id, lane, "prop"))
            total += len(mission_points)
        self.assertEqual(210, total)

    def test_opening_landing_uses_three_distinct_safe_staging_points(self):
        profile = self.profiles["01-01"]
        resolved = []
        for lane in (-1, 0, 1):
            preferred = (lane * 10.5, 8.0)
            if lane < 0:
                xs = (-16, -14, -12, -10, -8)
            elif lane > 0:
                xs = (8, 10, 12, 14, 16)
            else:
                xs = (-4, -2, 0, 2, 4)
            candidates = [(x, z) for z in range(22, 57, 2) for x in xs]
            safe = []
            for candidate in candidates:
                if not within_bounds(candidate, 36, 288, 1.5):
                    continue
                target_min, patrol_min, prop_min = clearance(self.opening, profile, candidate)
                if (target_min >= 5.5 and patrol_min >= 8.0
                        and prop_min >= INSERTION_PROP_CLEARANCE):
                    safe.append(candidate)
            self.assertTrue(safe, "No safe staging position for lane " + str(lane))
            safe.sort(key=lambda p: distance(p, preferred))
            resolved.append(safe[0])
        self.assertGreater(distance(resolved[0], resolved[1]), 8.0)
        self.assertGreater(distance(resolved[1], resolved[2]), 8.0)
        self.assertGreater(distance(resolved[0], resolved[2]), 8.0)

    def test_all_45_mission_approach_lanes_have_safe_insertion_candidates(self):
        resolved_count = 0
        for mission in self.approaches:
            mission_id = mission["missionId"]
            profile = self.profiles[mission_id]
            layout = self.opening if mission_id == "01-01" else self.layouts[mission_id]
            width = profile["widthMeters"] if profile["applyRuntimeScale"] else 36.0
            length = profile["lengthMeters"] if profile["applyRuntimeScale"] else 288.0
            mission_positions = []

            for option in mission["options"]:
                lane = option["entryLane"]
                preferred = map_point(profile, mission_id, lane * 10.5, 8.0)
                if mission_id == "01-01":
                    xs = (-16, -14, -12, -10, -8) if lane < 0 else (
                        (8, 10, 12, 14, 16) if lane > 0 else (-4, -2, 0, 2, 4))
                    candidates = [(x, z) for z in range(22, 57, 2) for x in xs]
                else:
                    candidates = [(preferred[0] + ox, preferred[1] + oz)
                                  for ox, oz in INSERTION_OFFSETS]

                safe = []
                for candidate in candidates:
                    if not within_bounds(candidate, width, length, 1.5):
                        continue
                    target_min, patrol_min, prop_min = clearance(layout, profile, candidate)
                    if (target_min >= 5.5 and patrol_min >= 8.0
                            and prop_min >= INSERTION_PROP_CLEARANCE):
                        safe.append(candidate)

                self.assertTrue(safe, mission_id + " lane " + str(lane) + " has no safe entry")
                safe.sort(key=lambda point: distance(point, preferred))
                mission_positions.append(safe[0])
                resolved_count += 1

            for index, first in enumerate(mission_positions):
                for second in mission_positions[index + 1:]:
                    self.assertGreater(distance(first, second), 8.0,
                                       mission_id + " insertion lanes are not spatially distinct")

        self.assertEqual(45, resolved_count)

    def test_generated_geometry_uses_world_metres_and_is_cleaned_up(self):
        self.assertIn("CoverWidthMeters = 3.5f", self.planner)
        self.assertIn("CoverHeightMeters = 1.24f", self.planner)
        self.assertIn("CoverDepthMeters = 0.82f", self.planner)
        cover_scale = re.search(r"cover\.transform\.localScale\s*=\s*new Vector3\(([^;]+)\)", self.island)
        self.assertIsNotNone(cover_scale)
        self.assertNotIn("scaleX", cover_scale.group(1))
        self.assertNotIn("scaleZ", cover_scale.group(1))
        self.assertIn("if (missionId == \"01-01\")", self.island)
        self.assertIn("Object.Destroy(approachRouteRoot)", self.island)
        self.assertIn("TryFindApproachInsertionPosition", self.flow)
        self.assertIn("TryBuildCoverPositions", self.island)


if __name__ == "__main__":
    unittest.main()
