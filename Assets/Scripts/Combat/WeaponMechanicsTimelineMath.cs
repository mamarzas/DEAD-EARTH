using System;

namespace DeadEarth.Combat
{
    /// <summary>
    /// Pure normalized-phase functions shared by Unity runtime and the license-free
    /// production-math validation harness.
    /// </summary>
    public static class WeaponMechanicsTimelineMath
    {
        public static float SmoothStep01(float value)
        {
            float t = Clamp01(value);
            return t * t * (3f - 2f * t);
        }

        public static float MagazineOffset(float phase)
        {
            float p = Clamp01(phase);
            if (p < 0.13f) return 0f;
            if (p < 0.25f) return SmoothStep01((p - 0.13f) / 0.12f);
            if (p < 0.58f) return 1f;
            if (p < 0.70f) return 1f - SmoothStep01((p - 0.58f) / 0.12f);
            return 0f;
        }

        public static float BoltOffset(float phase)
        {
            float p = Clamp01(phase);
            if (p < 0.78f) return 0f;
            if (p < 0.855f) return SmoothStep01((p - 0.78f) / 0.075f);
            if (p < 0.88f) return 1f;
            if (p < 0.95f) return 1f - SmoothStep01((p - 0.88f) / 0.07f);
            return 0f;
        }

        /// <summary>
        /// Determines whether a reserved DSP cue can still be moved without violating
        /// the output device's scheduling lead. This deliberately does not inspect
        /// AudioSource.isPlaying: PlayScheduled voices can report active before onset.
        /// </summary>
        private const double DspReplanComparisonEpsilonSeconds = 0.000001d;

        public static bool ShouldReplanScheduledCue(
            double currentDspTime,
            double targetDspTime,
            double minimumLeadSeconds,
            double predictedDspTime,
            double toleranceSeconds)
        {
            if (!IsFinite(currentDspTime) || !IsFinite(targetDspTime) ||
                !IsFinite(minimumLeadSeconds) || !IsFinite(predictedDspTime) ||
                !IsFinite(toleranceSeconds))
                return false;

            double remainingSeconds = targetDspTime - currentDspTime;
            double targetShiftSeconds = Math.Abs(predictedDspTime - targetDspTime);
            if (!IsFinite(remainingSeconds) || !IsFinite(targetShiftSeconds))
                return false;

            // Double precision subtraction around absolute DSP times can land a few
            // sub-microseconds above an exact decimal boundary. Keep the 12ms drift
            // and device-lead thresholds stable instead of churning reservations.
            return remainingSeconds >
                       Math.Max(0d, minimumLeadSeconds) + DspReplanComparisonEpsilonSeconds &&
                   targetShiftSeconds >
                       Math.Max(0d, toleranceSeconds) + DspReplanComparisonEpsilonSeconds;
        }

        private static bool IsFinite(double value) =>
            !double.IsNaN(value) && !double.IsInfinity(value);

        private static float Clamp01(float value)
        {
            if (float.IsNaN(value)) return 0f;
            if (value <= 0f) return 0f;
            if (value >= 1f) return 1f;
            return value;
        }
    }
}
