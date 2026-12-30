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
