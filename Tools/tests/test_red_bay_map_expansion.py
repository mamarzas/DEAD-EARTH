"""Static contract tests for the Red Bay optional-route and hero-asset integration.

Run from repository root:
    python -m unittest discover -s Tools/tests -p "test_red_bay_map_expansion.py" -v
The tests deliberately do not pretend to replace Unity Editor, NavMesh or device QA.
"""
from __future__ import annotations

import json
import math
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MAP_PATH = ROOT / "Documentation/Production/RED_BAY_CHAPTER01_MAP_LAYOUT_V2.json"
WORLD_BUILDER_PATH = ROOT / "Assets/Editor/RedBayOpenWorldBuilder.cs"
SOURCE_PIPELINE_PATH = ROOT / "Assets/Editor/RedBayChapter01SourceModelPipeline.cs"
DETAIL_BUILDER_PATH = ROOT / "Assets/Editor/RedBayRealismAssetBuilder.cs"
AUDIT_PATH = ROOT / "Assets/Editor/RedBayOpenWorldAudit.cs"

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

EXPECTED_ROUTES = {
    "C_western_forest_flank": [(-30, 105), (-52, 130), (-45, 158), (-18, 180)],
    "D_eastern_utility_flank": [(18, 105), (38, 126), (42, 153), (22, 178)],
}


def polyline_length(points: list[tuple[float, float]]) -> float:
    return sum(
        math.hypot(points[i + 1][0] - points[i][0],
                   points[i + 1][1] - points[i][1])
        for i in range(len(points) - 1)
    )


def parse_vector_array(source: str, array_name: str) -> list[tuple[float, float]]:
    match = re.search(
        rf"static readonly Vector2\[\]\s+{re.escape(array_name)}\s*=\s*\{{(.*?)\}};",
        source,
        re.DOTALL,
    )
    if not match:
        raise AssertionError(f"C# vector array not found: {array_name}")
    pairs = re.findall(
        r"new Vector2\(\s*(-?\d+(?:\.\d+)?)f?\s*,\s*(-?\d+(?:\.\d+)?)f?\s*\)",
        match.group(1),
    )
    return [(float(x), float(z)) for x, z in pairs]


class RedBayMapExpansionTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.map_data = json.loads(MAP_PATH.read_text(encoding="utf-8"))
        cls.world_builder = WORLD_BUILDER_PATH.read_text(encoding="utf-8")
        cls.source_pipeline = SOURCE_PIPELINE_PATH.read_text(encoding="utf-8")
        cls.detail_builder = DETAIL_BUILDER_PATH.read_text(encoding="utf-8")
        cls.audit = AUDIT_PATH.read_text(encoding="utf-8")

    def test_optional_route_points_match_canonical_layout_and_builder(self):
        for route_id, expected_points in EXPECTED_ROUTES.items():
            with self.subTest(route=route_id):
                route = next(route for route in self.map_data["routes"]
                             if route["id"] == route_id)
                self.assertEqual([tuple(p) for p in route["points"]], expected_points)
                self.assertEqual(parse_vector_array(self.world_builder,
                                                    "WesternForestFlankRoute" if route_id.startswith("C_")
                                                    else "EasternUtilityFlankRoute"),
                                 expected_points)
                self.assertEqual(route["type"], "optional_builder_authored_unity_unverified")
                self.assertEqual(route["implementation"],
                                 "three_terrain_sampled_mesh_segments_with_mesh_colliders")

    def test_route_geometry_dimensions_and_tactical_diversity(self):
        c = next(r for r in self.map_data["routes"] if r["id"] == "C_western_forest_flank")
        d = next(r for r in self.map_data["routes"] if r["id"] == "D_eastern_utility_flank")
        c_length = polyline_length([tuple(p) for p in c["points"]])
        d_length = polyline_length([tuple(p) for p in d["points"]])
        self.assertAlmostEqual(c_length, 96.9915405, places=5)
        self.assertAlmostEqual(d_length, 88.3103093, places=5)
        self.assertAlmostEqual(c["width_m"], 2.2, places=4)
        self.assertAlmostEqual(d["width_m"], 3.2, places=4)
        self.assertGreater(d["width_m"], c["width_m"])
        self.assertGreater(c_length, d_length)
        self.assertIn("poor_visibility", c["risk"])
        self.assertIn("generator_noise", d["risk"])
        self.assertIn("WesternFlankTrailWidth = 2.2f", self.world_builder)
        self.assertIn("EasternFlankTrailWidth = 3.2f", self.world_builder)

    def test_both_vegetation_systems_respect_route_clearance(self):
        self.assertIn("IsNearPolyline(new Vector2(x,z), WesternForestFlankRoute, 6.0f)",
                      self.world_builder)
        self.assertIn("IsNearPolyline(new Vector2(x,z), EasternUtilityFlankRoute, 7.0f)",
                      self.world_builder)
        self.assertIn("IsNearPolyline(point, WesternForestFlankRoute, 5.2f)",
                      self.detail_builder)
        self.assertIn("IsNearPolyline(point, EasternUtilityFlankRoute, 6.0f)",
                      self.detail_builder)

    def test_flank_routes_are_collision_backed_and_adaptively_sampled(self):
        self.assertIn("CreatePolylineTrail(west.transform", self.world_builder)
        self.assertIn("CreatePolylineTrail(east.transform", self.world_builder)
        self.assertIn("AddComponent<MeshCollider>()", self.world_builder)
        self.assertIn("collider.sharedMesh = mesh", self.world_builder)
        self.assertIn("Mathf.CeilToInt(Vector2.Distance(a, b) / 1.15f)", self.world_builder)
        self.assertIn("Mathf.Clamp(Mathf.CeilToInt", self.world_builder)
        self.assertIn('Find("ROUTE C | Western Forest Flank")', self.audit)
        self.assertIn('Find("ROUTE D | Eastern Utility Flank")', self.audit)

    def test_hero_source_prefabs_are_preflighted_before_world_replacement(self):
        preflight = self.world_builder.index(
            "RedBayChapter01SourceModelPipeline.EnsureWorldPrefabsBuilt();")
        destroy_old_world = self.world_builder.index(
            'GameObject previousWorld = GameObject.Find("RED BAY | 1 km Open World");')
        self.assertLess(preflight, destroy_old_world)
        self.assertIn("AddChapter01HeroAssets(root.transform, data, terrainNavExclusions)",
                      self.world_builder)
        self.assertIn("public static void EnsureWorldPrefabsBuilt()", self.source_pipeline)
        for obj in (
            "DE_RB_HoldingAnnex_Source.obj",
            "DE_RB_RiverCaveMouth_Source.obj",
            "DE_RB_EchoTraceRecorder_Source.obj",
        ):
            with self.subTest(source=obj):
                source_path = ROOT / "Assets/Art/RedBay/SourceModels" / obj
                self.assertTrue(source_path.is_file())
                self.assertGreater(source_path.stat().st_size, 10_000)
                self.assertIn(obj, self.source_pipeline)

    def test_hero_asset_anchors_and_navigation_sources_are_authored(self):
        self.assertIn('new Vector2(8f,164f)', self.world_builder)
        self.assertIn('new Vector2(0f,224f)', self.world_builder)
        self.assertIn('new Vector2(2f,176f)', self.world_builder)
        self.assertIn("AddHoldingAnnexNavigationSources", self.world_builder)
        self.assertIn("AddCaveNavigationSources", self.world_builder)
        self.assertIn("area = 1", self.world_builder)
        self.assertIn("terrainExclusions.Add(new Bounds(", self.world_builder)
        # Seal the annex's barred window for AI while preserving the south doorway.
        self.assertIn("new Vector3(-4.3f,wallY,-4.82f)", self.world_builder)
        # Keep the cave portal open while preventing NavMesh routing through its rock piers/roof.
        self.assertIn("new Vector3(-7.1f,3.0f,0f)", self.world_builder)
        self.assertIn("new Vector3(7.1f,3.0f,0f)", self.world_builder)
        self.assertIn("new Vector3(0f,6.05f,0f)", self.world_builder)
        self.assertIn("new Vector3(6.4f,3.9f,12.0f)", self.world_builder)
        for landmark_id in ("eldraski_holding_annex", "river_cave", "echo_trace_terminal"):
            with self.subTest(landmark=landmark_id):
                landmark = next(x for x in self.map_data["landmarks"] if x["id"] == landmark_id)
                self.assertIn("unity_generation", landmark["state"])
        self.assertIn("Eldraski holding annex source geometry", self.audit)
        self.assertIn("River cave mouth source geometry", self.audit)
        self.assertIn("Echo Trace recorder source geometry", self.audit)

    def test_campaign_objective_ids_and_coordinates_remain_unchanged(self):
        actual = {item["id"]: (item["x"], item["z"])
                  for item in self.map_data["objectives"]}
        self.assertEqual(actual, EXPECTED_OBJECTIVES)
        self.assertEqual(len(self.map_data["missions"]), 3)
        integration_contract = self.map_data["world_build_additions"]["integration_contract"]
        self.assertTrue(integration_contract["no_new_campaign_missions"])
        self.assertTrue(integration_contract["no_objective_id_or_coordinate_changes"])
        self.assertTrue(integration_contract["no_runtime_route_graph_activation"])

    def test_candidate_route_graphs_remain_runtime_disabled(self):
        for mission in ("0101", "0102", "0103"):
            path = ROOT / "Assets/Resources/RouteGraphs" / f"{mission}.json"
            graph = json.loads(path.read_text(encoding="utf-8"))
            with self.subTest(mission=mission):
                self.assertFalse(graph["activation"]["runtimeEnabled"])
                for edge in graph.get("edges", []):
                    self.assertFalse(edge["runtimeEnabled"])
                    self.assertEqual(edge["validationState"], "unverified")


if __name__ == "__main__":
    unittest.main()
