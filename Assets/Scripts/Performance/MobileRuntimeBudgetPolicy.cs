using System;

namespace DeadEarth.Performance
{
    /// <summary>
    /// Platform-independent availability and recovery policy for mobile frame telemetry.
    /// Kept separate from MonoBehaviour code so the exact production policy runs in CI.
    /// </summary>
    public static class MobileRuntimeBudgetPolicy
    {
        public static bool CanEvaluateBudget(
            bool enoughCpuSamples, bool enoughGpuSamples, bool thermalStatusAvailable)
        {
            return enoughCpuSamples || enoughGpuSamples || thermalStatusAvailable;
        }

        /// <summary>
        /// Rejects retained ring-buffer samples when the timing provider has stopped
        /// delivering new frames. A sample is fresh only while its receive timestamp
        /// is monotonic and no older than the configured maximum evidence age.
        /// </summary>
        public static bool HasFreshSamples(
            bool enoughSamples, float nowSeconds, float lastSampleAtSeconds, float maximumAgeSeconds)
        {
            if (!enoughSamples ||
                !IsFinite(nowSeconds) ||
                !IsFinite(lastSampleAtSeconds) ||
                !IsFinite(maximumAgeSeconds) ||
                lastSampleAtSeconds < 0f ||
                maximumAgeSeconds <= 0f)
                return false;

            float age = nowSeconds - lastSampleAtSeconds;
            return IsFinite(age) && age >= 0f && age <= maximumAgeSeconds;
        }

        /// <summary>Returns -1 when no monotonic sample timestamp is available.</summary>
        public static float SampleAgeSeconds(float nowSeconds, float lastSampleAtSeconds)
        {
            if (!IsFinite(nowSeconds) || !IsFinite(lastSampleAtSeconds) ||
                lastSampleAtSeconds < 0f)
                return -1f;

            float age = nowSeconds - lastSampleAtSeconds;
            return IsFinite(age) && age >= 0f ? age : -1f;
        }

        /// <summary>
        /// Discards an accumulated ring-buffer window after a provider gap or clock rewind.
        /// This prevents old samples from remaining in a percentile after a single fresh
        /// sample arrives and makes the source eligible again.
        /// </summary>
        public static bool ShouldResetSampleWindow(
            bool hasPreviousSamples,
            float nowSeconds,
            float lastSampleAtSeconds,
            float maximumAgeSeconds)
        {
            return hasPreviousSamples &&
                   !HasFreshSamples(true, nowSeconds, lastSampleAtSeconds, maximumAgeSeconds);
        }

        public static bool HasStableFrameTime(
            bool enoughCpuSamples,
            float cpuP95Milliseconds,
            bool enoughGpuSamples,
            float gpuP95Milliseconds,
            float frameBudgetMilliseconds,
            float recoveryThreshold)
        {
            if ((!enoughCpuSamples && !enoughGpuSamples) ||
                !IsFinite(frameBudgetMilliseconds) ||
                !IsFinite(recoveryThreshold) ||
                frameBudgetMilliseconds <= 0.01f ||
                recoveryThreshold <= 0f || recoveryThreshold >= 1f)
                return false;

            float recoveryLimit = frameBudgetMilliseconds * recoveryThreshold;
            if (!IsFinite(recoveryLimit) || recoveryLimit <= 0.01f)
                return false;

            if (enoughCpuSamples &&
                (!IsValidFrameSample(cpuP95Milliseconds) ||
                 cpuP95Milliseconds >= recoveryLimit))
                return false;

            if (enoughGpuSamples &&
                (!IsValidFrameSample(gpuP95Milliseconds) ||
                 gpuP95Milliseconds >= recoveryLimit))
                return false;

            return true;
        }

        private static bool IsValidFrameSample(float value) =>
            IsFinite(value) && value > 0.01f && value < 1000f;

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
