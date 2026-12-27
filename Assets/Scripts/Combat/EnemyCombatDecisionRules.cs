namespace DeadEarth.Combat
{
    /// <summary>
    /// Pure tactical gates shared by EnemyCombatBrain. Keeping thresholds and
    /// precedence decisions here allows deterministic EditMode tests without
    /// creating NavMesh agents, physics scenes or frame-timed combat encounters.
    /// </summary>
    public static class EnemyCombatDecisionRules
    {
        public const float ConfirmedAwareness = 0.995f;
        public const float SuspicionReturnThreshold = 0.02f;
        public const float InvestigationConfidenceThreshold = 0.05f;
        public const float SearchConfidenceThreshold = 0.035f;

        public static bool HasConfirmedVisualContact(float awareness) =>
            IsFinite(awareness) && awareness >= ConfirmedAwareness;

        public static bool ShouldEnterSuspicious(
            bool isPatrolling,
            bool hasVisualContact,
            float awareness) =>
            isPatrolling && hasVisualContact && !HasConfirmedVisualContact(awareness);

        public static bool ShouldConsumeSquadIntel(
            bool isDead,
            bool isEngaged,
            bool hasVisualContact) =>
            !isDead && !(isEngaged && hasVisualContact);

        public static bool ShouldReturnToPatrolFromSuspicion(
            bool isSuspicious,
            float awareness) =>
            isSuspicious && IsFinite(awareness) &&
            awareness <= SuspicionReturnThreshold;

        public static bool ShouldBeginSearch(
            bool memoryExpired,
            float memoryConfidence) =>
            memoryExpired || !IsFinite(memoryConfidence) ||
            memoryConfidence <= InvestigationConfidenceThreshold;

        public static bool ShouldFinishSearch(
            bool searchDurationExpired,
            float memoryConfidence) =>
            searchDurationExpired || !IsFinite(memoryConfidence) ||
            memoryConfidence <= SearchConfidenceThreshold;

        public static bool IsLineOfSightClear(
            bool raycastBufferSaturated,
            bool hitFound,
            bool hitBelongsToTarget) =>
            !raycastBufferSaturated && (!hitFound || hitBelongsToTarget);

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
