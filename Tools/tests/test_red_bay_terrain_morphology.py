"""Numerical and integration tests for the Red Bay terrain morphology v1 profile.

Run from repository root:
    python -m unittest discover -s Tools/tests -p "test_red_bay_terrain_morphology.py" -v

These tests validate the deterministic heightfield mathematics and source wiring.
Unity TerrainData generation, NavMesh, Play Mode and Android validation remain separate.
"""
from __future__ import annotations

import json
import math
import unittest
from pathlib import Path

from Tools.red_bay_terrain_reference import (
    PROFILE,
    evaluate_gully_cut,
    evaluate_landform_relief,
    max_blended_centerline_grade,
    max_grade_ratio,
    route_height,
    sample_profile,
)

ROOT = Path(__file__).resolve().parents[2]
PROFILE_PATH = ROOT / "Documentation/Production/RED_BAY_TERRAIN_MORPHOLOGY_V1.json"
BUILDER_PATH = ROOT / "Assets/Editor/RedBayOpenWorldBuilder.cs"
MORPHOLOGY_PATH = ROOT / "Assets/Editor/RedBayTerrainMorphology.cs"
MAP_PATH = ROOT / "Documentation/Production/RED_BAY_CHAPTER01_MAP_LAYOUT_V2.json"

EXPECTED_OBJECTIVES = {
    "shore.radio": (0, 7),
    "shore.medkit": (5, 17),
    "shore.cache": (-1, 30),
    "shore.reach_relay": (3, 73),
    "forest.map": (-9, 91),
    "forest.patrol": (6, 117),
    "forest.disruptor": (-6, 147),
    "forest.free_eldraski": (8, 164),
    "forest.trace": (2, 176),
    "escape.smoke": (-5, 196),
    "escape.cave": (0, 224),
    "escape.scout": (7, 247),
    "escape.extract": (-4, 278),
}


class RedBayTerrainMorphologyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.builder = BUILDER_PATH.read_text(encoding="utf-8")
        cls.morphology = MORPHOLOGY_PATH.read_text(encoding="utf-8")
        cls.map_data = json.loads(MAP_PATH.read_text(encoding="utf-8"))

    def test_profile_schema_and_route_profiles_are_valid(self):
        self.assertEqual(PROFILE["schema_version"], 1)
        self.assertEqual(PROFILE["units"], "metres")
        self.assertEqual(PROFILE["coordinate_system"]["sea_local_height_m"], 2.05)
        for name, points in PROFILE["route_profiles"].items():
            self.assertGreaterEqual(len(points), 2, name)
            self.assertTrue(all(
                points[i]["z_m"] < points[i + 1]["z_m"]
                for i in range(len(points) - 1)
            ), name)
            self.assertTrue(all(
                math.isfinite(point["z_m"]) and math.isfinite(point["height_m"])
                for point in points
            ), name)

    def test_every_authored_route_profile_respects_twelve_percent_grade(self):
        maximum = PROFILE["acceptance"]["max_route_grade_ratio"]
        for name, points in PROFILE["route_profiles"].items():
            with self.subTest(route=name):
                self.assertLessEqual(max_grade_ratio(points), maximum + 1e-6)

    def test_canonical_route_centerlines_match_map_and_blended_grade_stays_below_twelve_percent(self):
        map_routes = {
            route["id"]: route["points"]
            for route in self.map_data["routes"]
        }
        canonical_routes = {
            "main_mission": "A_main_service_route",
            "west_cove": "B_western_shoreline_to_cove",
            "western_flank": "C_western_forest_flank",
            "eastern_flank": "D_eastern_utility_flank",
            "north_ridge": "E_north_ridge_continuation",
        }
        maximum = PROFILE["acceptance"]["max_route_grade_ratio"]
        for profile_name, map_route_id in canonical_routes.items():
            authored = PROFILE["route_centerlines"][profile_name]
            map_points = map_routes[map_route_id]
            expected = [
                {"x_m": point[0], "z_m": point[1]}
                for point in map_points
            ]
            with self.subTest(route=profile_name):
                self.assertEqual(authored, expected, "Terrain route centerline drifted from canonical map layout.")
                grade = max_blended_centerline_grade(profile_name, sample_spacing_m=0.5)
                self.assertLessEqual(grade, maximum + 1e-6,
                    f"Route-mask blended terrain grade {grade:.4f} exceeds the 12% contract.")

    def test_main_mission_spine_has_a_real_ascent_and_descent_not_a_flat_sea_level_shelf(self):
        start = route_height("main_mission", 0.0)
        outpost = route_height("main_mission", 147.0)
        cave = route_height("main_mission", 224.0)
        extraction = route_height("main_mission", 278.0)
        self.assertAlmostEqual(start, 2.4, places=2)
        self.assertGreater(outpost, 7.5)
        self.assertGreater(outpost - start, 5.0)
        self.assertLess(cave, outpost)
        self.assertAlmostEqual(extraction, 4.6, places=2)

    def test_black_ridge_spines_have_landmark_scale_prominence(self):
        watchtower_x, watchtower_z = 285.0, 670.0
        radar_x, radar_z = 365.0, 825.0
        watchtower = evaluate_landform_relief(watchtower_x, watchtower_z)
        watchtower_flank = evaluate_landform_relief(watchtower_x - 165.0, watchtower_z)
        radar = evaluate_landform_relief(radar_x, radar_z)
        radar_flank = evaluate_landform_relief(radar_x + 140.0, radar_z)
        self.assertGreater(watchtower - watchtower_flank, 20.0)
        self.assertGreater(radar - radar_flank, 20.0)

    def test_gullies_remain_local_and_do_not_cut_through_primary_objectives(self):
        objective_cut_limit = PROFILE["acceptance"]["max_objective_gully_cut_m"]
        for objective in self.map_data["objectives"]:
            cut = evaluate_gully_cut(objective["x"], objective["z"])
            with self.subTest(objective=objective["id"]):
                self.assertLessEqual(cut, objective_cut_limit)

        main_route = next(
            route for route in self.map_data["routes"]
            if route["id"] == "A_main_service_route"
        )
        for segment_index in range(len(main_route["points"]) - 1):
            a = main_route["points"][segment_index]
            b = main_route["points"][segment_index + 1]
            length = math.hypot(b[0] - a[0], b[1] - a[1])
            count = max(1, math.ceil(length / 4.0))
            for i in range(count + 1):
                t = i / count
                x = a[0] + (b[0] - a[0]) * t
                z = a[1] + (b[1] - a[1]) * t
                self.assertLessEqual(evaluate_gully_cut(x, z), objective_cut_limit)

    def test_landform_relief_is_finite_and_bounded_over_the_active_terrain(self):
        for z in range(-60, 965, 16):
            for x in range(-512, 513, 16):
                value = evaluate_landform_relief(float(x), float(z))
                self.assertTrue(math.isfinite(value))
                self.assertGreater(value, -6.0)
                self.assertLess(value, 65.0)

    def test_builder_loads_profile_before_destroying_existing_world(self):
        load = self.builder.index("RedBayTerrainMorphology.ReloadAndValidate();")
        destroy = self.builder.index(
            'GameObject previousWorld = GameObject.Find("RED BAY | 1 km Open World");'
        )
        self.assertLess(load, destroy)
        self.assertIn("RedBayTerrainMorphology.EvaluateLandformRelief(wx, wz)", self.builder)
        self.assertIn("RedBayTerrainMorphology.SampleMainMissionGrade(wz)", self.builder)
        self.assertIn("RedBayTerrainMorphology.SampleNorthRidgeGrade(wz)", self.builder)
        self.assertIn("western_flank", self.morphology)
        self.assertIn("eastern_flank", self.morphology)
        self.assertIn("normalDistance = (xMeters - axisX)", self.morphology)

    def test_chapter01_objective_ids_and_coordinates_remain_unchanged(self):
        actual = {
            item["id"]: (item["x"], item["z"])
            for item in self.map_data["objectives"]
        }
        self.assertEqual(actual, EXPECTED_OBJECTIVES)

    def test_the_profile_is_the_documented_single_source_of_truth(self):
        self.assertIn(
            'ProfileRelativePath = "Documentation/Production/RED_BAY_TERRAIN_MORPHOLOGY_V1.json"',
            self.morphology,
        )
        self.assertIn("JsonUtility.FromJson<RedBayTerrainMorphologyProfile>", self.morphology)
        self.assertIn("max_route_grade_ratio", self.morphology)
        self.assertIn("max_objective_gully_cut_m", self.morphology)
        self.assertIn("GetMainMissionCenterline", self.morphology)
        self.assertIn("GetRouteCenterline", self.morphology)


if __name__ == "__main__":
    unittest.main()
