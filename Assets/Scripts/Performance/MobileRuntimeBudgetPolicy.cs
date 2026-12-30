using System;

namespace DeadEarth.Performance
{
    /// <summary>
    /// Platform-independent availability and recovery policy for mobile frame telemetry.
    /// Kept separate from MonoBehaviour code so the exact production policy can run in CI.
    /// </summary>
    public static class MobileRuntimeBudgetPolicy
    {
        public static bool CanEvaluateBudget(
            bool enoughCpuSamples, bool enoughGpuSamples, bool thermalStatusAvailable)
        {
            // Initial CPU-only gate. Regression tests require independent GPU evidence too.
            return enoughCpuSamples || thermalStatusAvailable;
        }

        public static bool HasStableFrameTime(
            bool enoughCpuSamples,
            float cpuP95Milliseconds,
            bool enoughGpuSamples,
            float gpuP95Milliseconds,
            float frameBudgetMilliseconds,
            float recoveryThreshold)
        {
            if (!enoughCpuSamples ||
                !IsFinite(cpuP95Milliseconds) ||
                !IsFinite(frameBudgetMilliseconds) ||
                !IsFinite(recoveryThreshold) ||
                frameBudgetMilliseconds <= 0.01f ||
                recoveryThreshold <= 0f || recoveryThreshold >= 1f ||
                cpuP95Milliseconds <= 0.01f ||
                cpuP95Milliseconds >= frameBudgetMilliseconds * recoveryThreshold)
                return false;

            if (enoughGpuSamples &&
                (!IsFinite(gpuP95Milliseconds) ||
                 gpuP95Milliseconds <= 0.01f ||
                 gpuP95Milliseconds >= frameBudgetMilliseconds * recoveryThreshold))
                return false;

            return true;
        }

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
