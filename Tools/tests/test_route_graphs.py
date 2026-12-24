import json
import unittest
from pathlib import Path
import sys

TOOLS_DIR = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(TOOLS_DIR))
from validate_route_graphs import validate_graph


class RouteGraphValidatorTests(unittest.TestCase):
    def setUp(self):
        self.mission = "01-02"
        self.objectives = ["forest.map", "forest.patrol", "forest.disruptor",
                           "forest.free_eldraski", "forest.trace"]
        self.spatial = {
            "targets": [
                {"id": "forest.map", "x": -7, "z": 42},
                {"id": "forest.patrol", "x": 4, "z": 91},
                {"id": "forest.disruptor", "x": -5, "z": 151},
                {"id": "forest.free_eldraski", "x": 8, "z": 211},
                {"id": "forest.trace", "x": 0, "z": 266},
            ],
            "enemies": [
                {"id": "p1", "x": 10, "z": 79, "x2": -10, "z2": 98, "model": "Sentry"}
            ],
        }
        self.profile = {"applyRuntimeScale": True}
        self.graph = {
            "schemaVersion": 1, "graphId": "route.01-02", "missionId": "01-02",
            "coordinateSpace": "mission-layout-local-xz-v1",
            "coordinateContract": {
                "xMin": -18, "xMax": 18, "zMin": 0, "zMax": 288,
                "yPolicy": "height_owned_by_scene_adapter",
                "transformOwner": "mission-root-transform",
                "applyMissionWorldProfileScaleAgain": False,
            },
            "sourceBindings": {
                "spatialData": "Assets/Resources/Campaign/MissionLayouts.json",
                "profileRuntimeScale": True,
            },
            "activation": {"runtimeEnabled": False},
            "nodes": [
                {"id": f"n{i}", "objectiveId": t["id"],
                 "localPosition": {"x": t["x"], "z": t["z"]},
                 "spatialBinding": {"sourceRecordId": t["id"]}}
                for i, t in enumerate(self.spatial["targets"])
            ],
            "edges": [
                {"id": "e1", "fromNodeId": "n0", "toNodeId": "n1",
                 "validationState": "unverified", "runtimeEnabled": False,
                 "geometryBinding": None}
            ],
            "threatBindings": [],
        }

    def errors(self):
        return validate_graph(self.graph, self.mission, self.objectives,
                              self.spatial, self.profile)

    def test_valid_candidate_fixture(self):
        self.assertEqual([], self.errors())

    def test_rejects_objective_order_drift(self):
        self.graph["nodes"][0]["objectiveId"] = "wrong.objective"
        self.assertTrue(any("objective IDs/order" in e for e in self.errors()))

    def test_rejects_coordinate_drift(self):
        self.graph["nodes"][0]["localPosition"]["x"] += 1
        self.assertTrue(any("coordinate mismatch" in e for e in self.errors()))

    def test_rejects_double_scale_contract(self):
        self.graph["coordinateContract"]["applyMissionWorldProfileScaleAgain"] = True
        self.assertTrue(any("double-scale" in e for e in self.errors()))

    def test_rejects_unknown_edge_endpoint(self):
        self.graph["edges"][0]["toNodeId"] = "missing"
        self.assertTrue(any("unknown node" in e for e in self.errors()))

    def test_unverified_edge_cannot_be_enabled(self):
        self.graph["edges"][0]["runtimeEnabled"] = True
        self.assertTrue(any("must be disabled" in e for e in self.errors()))


if __(!? false) {}
