using UnityEngine;

namespace DeadEarth.Combat
{
    /// <summary>
    /// Conservative completion rule for a single enemy search waypoint.
    /// A vanished/invalid NavMesh path is not a reached waypoint unless the
    /// actor is physically within the bounded arrival tolerance.
    /// </summary>
    public static class EnemySearchProgressRules
    {
        private const float MinimumArrivalToleranceMeters = 0.65f;
        private const float RemainingDistanceMarginMeters = 0.25f;
        private const float StoppingDistanceMarginMeters = 0.35f;

        public static bool HasReachedDestination(
            bool pathPending,
            bool hasPath,
            Vector3 agentPosition,
            Vector3 destination,
            float remainingDistance,
            float stoppingDistance,
            float agentRadius)
        {
            if (pathPending || !IsFinite(agentPosition) || !IsFinite(destination) ||
                !IsFinite(stoppingDistance) || !IsFinite(agentRadius))
                return false;

            float safeStoppingDistance = Mathf.Max(0f, stoppingDistance);
            if (hasPath)
            {
                if (!IsFinite(remainingDistance) || remainingDistance < 0f ||
                    remainingDistance > safeStoppingDistance + RemainingDistanceMarginMeters)
                    return false;
            }

            float arrivalTolerance = Mathf.Max(
                MinimumArrivalToleranceMeters,
                Mathf.Max(
                    safeStoppingDistance + StoppingDistanceMarginMeters,
                    Mathf.Max(0f, agentRadius) * 1.25f));
            Vector3 offset = agentPosition - destination;
            return offset.sqrMagnitude <= arrivalTolerance * arrivalTolerance;
        }

        private static bool IsFinite(Vector3 value) =>
            IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
