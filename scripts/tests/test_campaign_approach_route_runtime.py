import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
LANDING_ISLAND = ROOT / "Assets/Scripts/World/LandingIsland.cs"
QUIET_LANDING = ROOT / "Assets/Scripts/Story/QuietLanding.cs"
DIRECTOR = ROOT / "Assets/Scripts/Story/CampaignDirector.cs"
SPATIAL_PLANNER = ROOT / "Assets/Scripts/Story/CampaignApproachSpatialPlanner.cs"


class CampaignApproachRouteRuntimeTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.world = LANDING_ISLAND.read_text(encoding="utf-8")
        cls.flow = QUIET_LANDING.read_text(encoding="utf-8")
        cls.director = DIRECTOR.read_text(encoding="utf-8")
        cls.planner = SPATIAL_PLANNER.read_text(encoding="utf-8")

    def test_selected_route_builds_physical_cover_and_carving_obstacles(self):
        self.assertIn("BuildApproachRoute(int entryLane, string missionId)", self.world)
        self.assertIn("GameObject.CreatePrimitive(PrimitiveType.Cube)", self.world)
        self.assertIn("NavMeshObstacleShape.Box", self.world)
        self.assertIn("obstacle.carving = true", self.world)
        self.assertIn("Route Cover ", self.world)

    def test_route_geometry_uses_the_same_coordinate_mapping_as_mission_world(self):
        self.assertIn("CampaignApproachSpatialPlanner.TryBuildCoverPositions", self.world)
        self.assertIn("profile.MapPosition(legacyPosition)", self.planner)
        self.assertIn("CampaignApproachSpatialPlanner.CoverWidthMeters", self.world)
        self.assertIn("CampaignApproachSpatialPlanner.CoverDepthMeters", self.world)
        self.assertNotIn("3.5f * scaleX", self.world)
        self.assertNotIn("0.82f * scaleZ", self.world)

    def test_new_selection_and_saved_selection_both_restore_route(self):
        self.assertIn("island.BuildApproachRoute(option.entryLane, Director.CurrentMission.id)", self.flow)
        self.assertIn("Director.GetResolvedApproachId(Director.CurrentMission.id)", self.flow)
        self.assertIn("CampaignApproachLibrary.FindOption", self.flow)
        self.assertIn("GetResolvedApproachId(string missionId)", self.director)
        self.assertIn('item.eventType == "campaign.approach.resolved"', self.director)
        self.assertIn("item.detailCode", self.director)
        self.assertLess(
            self.flow.index("island.ActivateNavigation();"),
            self.flow.index("island.BuildApproachRoute(savedApproach.entryLane"),
            "Restored cover obstacles must be created after NavMesh activation.",
        )


if __name__ == "__main__":
    unittest.main()
