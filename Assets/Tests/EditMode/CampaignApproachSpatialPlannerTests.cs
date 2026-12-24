using System.Collections.Generic;
using DeadEarth.Story;
using DeadEarth.World;
using NUnit.Framework;
using UnityEngine;

namespace DeadEarth.Tests
{
    public sealed class CampaignApproachSpatialPlannerTests
    {
        [Test]
        public void AllFourteenLaterMissionLayoutsBuildFiveSafeCoversForAllThreeLanes()
        {
            CampaignApproachFile approaches = CampaignApproachLibrary.Content;
            Assert.IsNotNull(approaches);
            Assert.AreEqual(15, approaches.missions.Length);

            int plannedCoverCount = 0;
            for (int missionIndex = 1; missionIndex < approaches.missions.Length; missionIndex++)
            {
                CampaignMissionApproachPlan plan = approaches.missions[missionIndex];
                LandingData layout = CampaignMissionLayoutLibrary.Find(plan.missionId);
                CampaignMissionWorldProfile profile = CampaignMissionWorldProfileLibrary.Find(plan.missionId);
                Assert.IsNotNull(layout, "Missing layout " + plan.missionId);
                Assert.IsNotNull(profile, "Missing world profile " + plan.missionId);

                float width = profile.applyRuntimeScale ? profile.widthMeters : 36f;
                float length = profile.applyRuntimeScale ? profile.lengthMeters : 288f;
                for (int optionIndex = 0; optionIndex < plan.options.Length; optionIndex++)
                {
                    var positions = new List<Vector3>(5);
                    int lane = plan.options[optionIndex].entryLane;
                    Assert.IsTrue(CampaignApproachSpatialPlanner.TryBuildCoverPositions(
                        layout, profile, lane, width, length, positions),
                        plan.missionId + " lane " + lane + " must produce a complete route cover set");
                    Assert.AreEqual(5, positions.Count, plan.missionId + " lane " + lane);
                    plannedCoverCount += positions.Count;

                    for (int i = 0; i < positions.Count; i++)
                    {
                        Vector3 point = positions[i];
                        Assert.GreaterOrEqual(MinimumTargetDistance(layout, profile, point),
                            CampaignApproachSpatialPlanner.MinimumTargetClearanceMeters - 0.01f,
                            plan.missionId + " cover " + i + " intersects an objective approach");

                        Assert.GreaterOrEqual(MinimumPatrolDistance(layout, profile, point),
                            CampaignApproachSpatialPlanner.MinimumPatrolClearanceMeters - 0.01f,
                            plan.missionId + " cover " + i + " blocks a patrol segment");

                        Assert.GreaterOrEqual(MinimumPropSurfaceClearance(layout, profile, point),
                            CampaignApproachSpatialPlanner.CoverRadiusMeters + 0.49f,
                            plan.missionId + " cover " + i + " overlaps a solid prop");

                        for (int j = i + 1; j < positions.Count; j++)
                            Assert.GreaterOrEqual(Vector3.Distance(
                                new Vector3(point.x, 0f, point.z),
                                new Vector3(positions[j].x, 0f, positions[j].z)),
                                CampaignApproachSpatialPlanner.MinimumCoverSeparationMeters - 0.01f);
                    }
                }
            }

            Assert.AreEqual(210, plannedCoverCount,
                "14 later missions x 3 approach lanes x 5 planned cover anchors");
        }

        [Test]
        public void OpeningMissionUsesItsAuthoredTerrainAndFindsThreeSafeDistinctInsertionPoints()
        {
            TextAsset openingAsset = Resources.Load<TextAsset>("Landing");
            Assert.IsNotNull(openingAsset, "Opening Landing.json must be available in Resources.");
            LandingData opening = JsonUtility.FromJson<LandingData>(openingAsset.text);
            opening.missionId = "01-01";
            CampaignMissionWorldProfile profile = CampaignMissionWorldProfileLibrary.Find("01-01");
            Assert.IsNotNull(profile);

            var positions = new List<Vector3>();
            for (int lane = -1; lane <= 1; lane++)
            {
                Vector3 preferred = new Vector3(lane * 10.5f, 0.02f, 8f);
                Assert.IsTrue(CampaignApproachSpatialPlanner.TryFindInsertionPosition(
                    opening, profile, lane, preferred, 36f, 288f, null, out Vector3 resolved),
                    "Opening mission lane " + lane + " must have a safe staging point.");

                Assert.GreaterOrEqual(MinimumTargetDistance(opening, profile, resolved), 5.5f);
                Assert.GreaterOrEqual(MinimumPatrolDistance(opening, profile, resolved), 8f);
                Assert.GreaterOrEqual(MinimumPropSurfaceClearance(opening, profile, resolved), CampaignApproachSpatialPlanner.MinimumInsertionPropClearanceMeters);
                positions.Add(resolved);
            }

            for (int i = 0; i < positions.Count; i++)
            for (int j = i + 1; j < positions.Count; j++)
                Assert.Greater(Vector3.Distance(positions[i], positions[j]), 8f,
                    "Left, centre and right insertion positions must be spatially distinct.");

            Assert.IsFalse(CampaignApproachSpatialPlanner.TryBuildCoverPositions(
                opening, profile, -1, 36f, 288f, new List<Vector3>()),
                "01-01 is a handcrafted opening map; do not inject generic cover into its dense prop field.");
        }

        [Test]
        public void AllFortyFiveMissionLanesResolveToSafeDistinctInsertionPositions()
        {
            CampaignApproachFile approaches = CampaignApproachLibrary.Content;
            TextAsset openingAsset = Resources.Load<TextAsset>("Landing");
            Assert.IsNotNull(openingAsset);
            LandingData opening = JsonUtility.FromJson<LandingData>(openingAsset.text);
            opening.missionId = "01-01";

            int resolvedCount = 0;
            for (int missionIndex = 0; missionIndex < approaches.missions.Length; missionIndex++)
            {
                CampaignMissionApproachPlan plan = approaches.missions[missionIndex];
                LandingData layout = missionIndex == 0 ? opening : CampaignMissionLayoutLibrary.Find(plan.missionId);
                CampaignMissionWorldProfile profile = CampaignMissionWorldProfileLibrary.Find(plan.missionId);
                Assert.IsNotNull(layout, "Missing layout " + plan.missionId);
                Assert.IsNotNull(profile, "Missing profile " + plan.missionId);

                float width = profile.applyRuntimeScale ? profile.widthMeters : 36f;
                float length = profile.applyRuntimeScale ? profile.lengthMeters : 288f;
                var missionPositions = new List<Vector3>(3);
                for (int optionIndex = 0; optionIndex < plan.options.Length; optionIndex++)
                {
                    int lane = plan.options[optionIndex].entryLane;
                    Vector3 legacyPreferred = new Vector3(lane * 10.5f, 0.02f, 8f);
                    Vector3 preferred = profile.applyRuntimeScale
                        ? profile.MapPosition(legacyPreferred)
                        : legacyPreferred;

                    Assert.IsTrue(CampaignApproachSpatialPlanner.TryFindInsertionPosition(
                        layout, profile, lane, preferred, width, length, null, out Vector3 resolved),
                        plan.missionId + " lane " + lane + " has no safe insertion candidate");
                    Assert.GreaterOrEqual(MinimumTargetDistance(layout, profile, resolved), 5.5f);
                    Assert.GreaterOrEqual(MinimumPatrolDistance(layout, profile, resolved), 8f);
                    Assert.GreaterOrEqual(MinimumPropSurfaceClearance(layout, profile, resolved),
                        CampaignApproachSpatialPlanner.MinimumInsertionPropClearanceMeters);
                    missionPositions.Add(resolved);
                    resolvedCount++;
                }

                for (int i = 0; i < missionPositions.Count; i++)
                for (int j = i + 1; j < missionPositions.Count; j++)
                    Assert.Greater(Vector3.Distance(missionPositions[i], missionPositions[j]), 8f,
                        plan.missionId + " has overlapping insertion lanes.");
            }

            Assert.AreEqual(45, resolvedCount);
        }

        [Test]
        public void CoverAndMarkerDimensionsRemainWorldMetresAcrossScaledMissions()
        {
            Assert.AreEqual(3.5f, CampaignApproachSpatialPlanner.CoverWidthMeters, 0.001f);
            Assert.AreEqual(1.24f, CampaignApproachSpatialPlanner.CoverHeightMeters, 0.001f);
            Assert.AreEqual(0.82f, CampaignApproachSpatialPlanner.CoverDepthMeters, 0.001f);
            Assert.AreEqual(0.42f, CampaignApproachSpatialPlanner.MarkerDiameterMeters, 0.001f);
        }

        private static float MinimumTargetDistance(
            LandingData layout, CampaignMissionWorldProfile profile, Vector3 point)
        {
            float minimum = float.PositiveInfinity;
            if (layout.targets == null) return minimum;
            foreach (LandingData.Task target in layout.targets)
            {
                if (target == null) continue;
                minimum = Mathf.Min(minimum, Distance(point, Map(profile, layout, target.Location)));
            }
            return minimum;
        }

        private static float MinimumPatrolDistance(
            LandingData layout, CampaignMissionWorldProfile profile, Vector3 point)
        {
            float minimum = float.PositiveInfinity;
            if (layout.enemies == null) return minimum;
            foreach (LandingData.Patrol patrol in layout.enemies)
            {
                if (patrol == null) continue;
                Vector3 start = Map(profile, layout, patrol.Location);
                Vector3 end = Map(profile, layout, new Vector3(patrol.x2, 0f, patrol.z2));
                minimum = Mathf.Min(minimum,
                    CampaignApproachSpatialPlanner.DistancePointToSegmentXZ(point, start, end));
            }
            return minimum;
        }

        private static float MinimumPropSurfaceClearance(
            LandingData layout, CampaignMissionWorldProfile profile, Vector3 point)
        {
            float minimum = float.PositiveInfinity;
            if (layout.props == null) return minimum;
            foreach (LandingData.Site prop in layout.props)
            {
                if (prop == null || prop.r <= 0f) continue;
                Vector3 center = Map(profile, layout, prop.Location);
                float halfDiagonal = prop.r * 1.62f * 0.70710678f;
                minimum = Mathf.Min(minimum, Distance(point, center) - halfDiagonal);
            }
            return minimum;
        }

        private static Vector3 Map(
            CampaignMissionWorldProfile profile, LandingData layout, Vector3 position)
        {
            return profile != null && profile.applyRuntimeScale && layout.missionId != "01-01"
                ? profile.MapPosition(position)
                : position;
        }

        private static float Distance(Vector3 a, Vector3 b)
        {
            return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        }
    }
}
