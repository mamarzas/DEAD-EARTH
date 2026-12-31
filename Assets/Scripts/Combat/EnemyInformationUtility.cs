using UnityEngine;

namespace DeadEarth.Combat
{
    /// <summary>
    /// Deterministic information-value estimate for a feasible tactical viewpoint.
    /// It evaluates the enemy's local belief only; it never queries the live player.
    /// </summary>
    public static class EnemyInformationUtility
    {
        public const float MaximumInformationGainNats = 1.5f;
        private const float MinimumMeasurementStdDev = 0.35f;
        private const float MaximumMeasurementStdDev = 20f;

        /// <summary>
        /// Expected differential-entropy reduction for an isotropic 2D Gaussian:
        /// delta-H = ln(1 + P/R), where P is prior per-axis variance and
        /// R is per-axis measurement variance. A detection probability weights
        /// the value because the sensor may return no observation at all.
        /// </summary>
        public static float ExpectedEntropyReduction(
            float priorVarianceM2,
            float measurementStdDevMeters,
            float detectionProbability)
        {
            if (!IsFinite(priorVarianceM2) ||
                !IsFinite(measurementStdDevMeters) ||
                !IsFinite(detectionProbability) ||
                priorVarianceM2 <= 0f ||
                measurementStdDevMeters <= 0f)
                return 0f;

            float variance = Mathf.Clamp(priorVarianceM2, 0f, 225f);
            float standardDeviation = Mathf.Clamp(
                measurementStdDevMeters,
                MinimumMeasurementStdDev,
                MaximumMeasurementStdDev);
            float measurementVariance = standardDeviation * standardDeviation;
            float probability = Mathf.Clamp01(detectionProbability);
            if (variance <= 0f || probability <= 0f)
                return 0f;

            float reduction = Mathf.Log(1f + variance / measurementVariance) * probability;
            return IsFinite(reduction)
                ? Mathf.Clamp(reduction, 0f, MaximumInformationGainNats)
                : 0f;
        }

        /// <summary>
        /// Estimates information from a candidate observer position and the current
        /// belief mean. A blocked mean ray reduces, but does not erase, value because
        /// the uncertainty region may still contain visible sub-areas.
        /// </summary>
        public static float ForViewpoint(
            Vector3 viewpoint,
            Vector3 beliefCenter,
            float priorVarianceM2,
            float measurementStdDevMeters,
            float detectionRangeMeters,
            bool clearLineToBeliefMean)
        {
            if (!IsFinite(viewpoint) || !IsFinite(beliefCenter) ||
                !IsFinite(detectionRangeMeters) || detectionRangeMeters <= 0f)
                return 0f;

            float distance = Vector3.Distance(viewpoint, beliefCenter);
            if (!IsFinite(distance))
                return 0f;

            float range = Mathf.Clamp(detectionRangeMeters, 1f, 100f);
            float normalizedDistance = Mathf.Clamp01(distance / range);
            float detectionProbability = 1f - Mathf.SmoothStep(0.55f, 1f, normalizedDistance);
            if (!clearLineToBeliefMean)
                detectionProbability *= 0.35f;

            return ExpectedEntropyReduction(
                priorVarianceM2,
                measurementStdDevMeters,
                detectionProbability);
        }

        private static bool IsFinite(Vector3 value) =>
            IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}