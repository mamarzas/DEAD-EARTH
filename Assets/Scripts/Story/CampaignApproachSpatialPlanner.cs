using System;
using System.Collections.Generic;
using UnityEngine;
using DeadEarth.World;

namespace DeadEarth.Story
{
    /// <summary>
    /// Deterministic, data-aware placement rules for campaign approach geometry.
    /// All dimensions in this class are world metres; only authored anchor positions
    /// pass through the mission's legacy-to-world coordinate transform.
    /// </summary>
    public static class CampaignApproachSpatialPlanner
    {
        public const float CoverWidthMeters = 3.5f;
        public const float CoverHeightMeters = 1.24f;
        public const float CoverDepthMeters = 0.82f;
        public const float MarkerDiameterMeters = 0.42f;
        public const float MarkerHeightScale = 0.055f;
        public const float MinimumCoverSeparationMeters = 8f;
        public const float MinimumTargetClearanceMeters = 5.5f;
        public const float MinimumPatrolClearanceMeters = 6f;
        public const float MinimumInsertionPropClearanceMeters = 1.5f;
        public static float CoverRadiusMeters =>
            Mathf.Sqrt(CoverWidthMeters * CoverWidthMeters + CoverDepthMeters * CoverDepthMeters) * 0.5f;

        private static readonly float[] RouteStationsLegacyZ = { 38f, 82f, 132f, 184f, 236f };
        private static readonly Vector2[] CoverOffsets =
        {
            new Vector2(0f, 0f),
            new Vector2(5f, 0f), new Vector2(-5f, 0f),
            new Vector2(0f, 5f), new Vector2(0f, -5f),
            new Vector2(8f, 0f), new Vector2(-8f, 0f),
            new Vector2(0f, 8f), new Vector2(0f, -8f),
            new Vector2(5f, 5f), new Vector2(5f, -5f),
            new Vector2(-5f, 5f), new Vector2(-5f, -5f)
        };
        private static readonly Vector2[] InsertionOffsets =
        {
            new Vector2(0f, 0f),
            new Vector2(5f, 0f), new Vector2(-5f, 0f),
            new Vector2(0f, 5f), new Vector2(0f, -5f),
            new Vector2(10f, 0f), new Vector2(-10f, 0f),
            new Vector2(0f, 10f), new Vector2(0f, -10f),
            new Vector2(5f, 5f), new Vector2(5f, -5f),
            new Vector2(-5f, 5f), new Vector2(-5f, -5f)
        };

        public static bool TryBuildCoverPositions(
            LandingData level,
            CampaignMissionWorldProfile profile,
            int entryLane,
            float worldWidth,
            float worldLength,
            List<Vector3> output)
        {
            if (level == null || output == null || string.IsNullOrWhiteSpace(level.missionId) ||
                level.missionId == "01-01" || RouteStationsLegacyZ.Length != 5)
                return false;

            output.Clear();
            entryLane = Mathf.Clamp(entryLane, -1, 1);
            int seed = 0;
            for (int i = 0; i < level.missionId.Length; i++) seed += level.missionId[i];
            float phase = (seed % 7 - 3) * 1.15f;

            for (int i = 0; i < RouteStationsLegacyZ.Length; i++)
            {
                float side = entryLane == 0
                    ? (i % 2 == 0 ? -1f : 1f)
                    : (entryLane < 0 ? 1f : -1f);
                float legacyX = Mathf.Clamp(
                    entryLane * 10.5f + side * (entryLane == 0 ? 3.2f : 2.8f),
                    -15.2f, 15.2f);
                float legacyZ = Mathf.Clamp(
                    RouteStationsLegacyZ[i] + phase + (i % 2 == 0 ? -2.5f : 2.5f),
                    12f, 270f);
                Vector3 proposed = ToWorld(level, profile, new Vector3(legacyX, 0.02f, legacyZ));

                if (!TryResolveCoverPosition(level, profile, proposed, output, worldWidth, worldLength,
                    out Vector3 resolved))
                {
                    output.Clear();
                    return false;
                }
                output.Add(resolved);
            }
            return output.Count == 5;
        }

        public static bool TryResolveCoverPosition(
            LandingData level,
            CampaignMissionWorldProfile profile,
            Vector3 proposed,
            IList<Vector3> alreadyPlaced,
            float worldWidth,
            float worldLength,
            out Vector3 resolved)
        {
            resolved = proposed;
            if (level == null) return false;

            float coverRadius = CoverRadiusMeters;

            for (int i = 0; i < CoverOffsets.Length; i++)
            {
                Vector2 offset = CoverOffsets[i];
                Vector3 candidate = proposed + new Vector3(offset.x, 0f, offset.y);
                if (!WithinBounds(candidate, worldWidth, worldLength, coverRadius + 1f)) continue;
                if (!HasClearance(level, profile, candidate,
                    MinimumTargetClearanceMeters,
                    MinimumPatrolClearanceMeters,
                    coverRadius + 0.5f))
                    continue;

                bool separated = true;
                if (alreadyPlaced != null)
                {
                    for (int j = 0; j < alreadyPlaced.Count; j++)
                    {
                        if (DistanceXZ(candidate, alreadyPlaced[j]) < MinimumCoverSeparationMeters)
                        {
                            separated = false;
                            break;
                        }
                    }
                }
                if (!separated) continue;

                resolved = candidate;
                return true;
            }
            return false;
        }

        public static bool TryFindInsertionPosition(
            LandingData level,
            CampaignMissionWorldProfile profile,
            int entryLane,
            Vector3 preferredWorldPosition,
            float worldWidth,
            float worldLength,
            Func<Vector3, bool> runtimeValidator,
            out Vector3 resolved)
        {
            resolved = preferredWorldPosition;
            if (level == null) return false;
            entryLane = Mathf.Clamp(entryLane, -1, 1);

            Vector3 best = preferredWorldPosition;
            float bestScore = float.PositiveInfinity;
            bool found = false;

            if (level.missionId == "01-01")
            {
                float[] laneXs = entryLane < 0
                    ? new[] { -16f, -14f, -12f, -10f, -8f }
                    : entryLane > 0
                        ? new[] { 8f, 10f, 12f, 14f, 16f }
                        : new[] { -4f, -2f, 0f, 2f, 4f };

                for (int z = 22; z <= 56; z += 2)
                for (int x = 0; x < laneXs.Length; x++)
                {
                    Vector3 candidate = ToWorld(level, profile,
                        new Vector3(laneXs[x], preferredWorldPosition.y, z));
                    ConsiderInsertionCandidate(level, profile, candidate, preferredWorldPosition,
                        worldWidth, worldLength, runtimeValidator, ref best, ref bestScore, ref found);
                }
            }
            else
            {
                for (int i = 0; i < InsertionOffsets.Length; i++)
                {
                    Vector2 offset = InsertionOffsets[i];
                    Vector3 candidate = preferredWorldPosition + new Vector3(offset.x, 0f, offset.y);
                    ConsiderInsertionCandidate(level, profile, candidate, preferredWorldPosition,
                        worldWidth, worldLength, runtimeValidator, ref best, ref bestScore, ref found);
                }
            }

            if (!found) return false;
            resolved = best;
            return true;
        }

        public static float DistancePointToSegmentXZ(Vector3 point, Vector3 start, Vector3 end)
        {
            float dx = end.x - start.x;
            float dz = end.z - start.z;
            float lengthSquared = dx * dx + dz * dz;
            if (lengthSquared <= 0.0001f) return DistanceXZ(point, start);
            float t = Mathf.Clamp01(((point.x - start.x) * dx + (point.z - start.z) * dz) / lengthSquared);
            Vector3 closest = new Vector3(start.x + dx * t, point.y, start.z + dz * t);
            return DistanceXZ(point, closest);
        }

        private static void ConsiderInsertionCandidate(
            LandingData level,
            CampaignMissionWorldProfile profile,
            Vector3 candidate,
            Vector3 preferred,
            float worldWidth,
            float worldLength,
            Func<Vector3, bool> runtimeValidator,
            ref Vector3 best,
            ref float bestScore,
            ref bool found)
        {
            if (!WithinBounds(candidate, worldWidth, worldLength, 1.5f) ||
                !HasClearance(level, profile, candidate, 5.5f, 8f, MinimumInsertionPropClearanceMeters) ||
                (runtimeValidator != null && !runtimeValidator(candidate)))
                return;

            float score = DistanceXZ(candidate, preferred);
            if (score >= bestScore) return;
            best = candidate;
            bestScore = score;
            found = true;
        }

        private static bool HasClearance(
            LandingData level,
            CampaignMissionWorldProfile profile,
            Vector3 candidate,
            float targetClearance,
            float patrolClearance,
            float propClearance)
        {
            if (level.targets != null)
            {
                for (int i = 0; i < level.targets.Length; i++)
                {
                    LandingData.Task target = level.targets[i];
                    if (target == null) continue;
                    if (DistanceXZ(candidate, ToWorld(level, profile, target.Location)) < targetClearance)
                        return false;
                }
            }

            if (level.enemies != null)
            {
                for (int i = 0; i < level.enemies.Length; i++)
                {
                    LandingData.Patrol patrol = level.enemies[i];
                    if (patrol == null) continue;
                    Vector3 start = ToWorld(level, profile, patrol.Location);
                    Vector3 end = ToWorld(level, profile, new Vector3(patrol.x2, 0f, patrol.z2));
                    if (DistancePointToSegmentXZ(candidate, start, end) < patrolClearance)
                        return false;
                }
            }

            if (level.props != null)
            {
                for (int i = 0; i < level.props.Length; i++)
                {
                    LandingData.Site prop = level.props[i];
                    if (prop == null || prop.r <= 0f) continue;
                    Vector3 center = ToWorld(level, profile, prop.Location);
                    float halfDiagonal = prop.r * 1.62f * 0.70710678f;
                    if (DistanceXZ(candidate, center) < propClearance + halfDiagonal)
                        return false;
                }
            }
            return true;
        }

        private static Vector3 ToWorld(
            LandingData level,
            CampaignMissionWorldProfile profile,
            Vector3 legacyPosition)
        {
            return profile != null && profile.applyRuntimeScale &&
                   !string.Equals(level.missionId, "01-01", StringComparison.Ordinal)
                ? profile.MapPosition(legacyPosition)
                : legacyPosition;
        }

        private static bool WithinBounds(Vector3 point, float width, float length, float margin)
        {
            return point.x >= -width * 0.5f + margin &&
                   point.x <= width * 0.5f - margin &&
                   point.z >= margin &&
                   point.z <= length - margin;
        }

        private static float DistanceXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
