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
        /// Exact critically-damped scalar spring integration for a constant target over dt.
        /// This analytic solution is frame-rate independent and is shared by weapon sway
        /// and impulse-driven bolt return.
        /// </summary>
        public static void EvaluateCriticalDampedSpring(
            float current,
            float velocity,
            float target,
            float deltaTime,
            float angularFrequency,
            out float nextCurrent,
            out float nextVelocity)
        {
            if (!IsFinite(current) || !IsFinite(velocity) ||
                !IsFinite(target) || !IsFinite(deltaTime) ||
                !IsFinite(angularFrequency) || deltaTime <= 0f ||
                angularFrequency <= 0f)
            {
                nextCurrent = IsFinite(current) ? current : 0f;
                nextVelocity = 0f;
                return;
            }

            float dt = Math.Min(deltaTime, 0.10f);
            float omega = Clamp(angularFrequency, 0.1f, 160f);
            float offset = current - target;
            float velocityTerm = velocity + omega * offset;
            float exponential = (float)Math.Exp(-omega * dt);

            nextCurrent = target +
                (offset + velocityTerm * dt) * exponential;
            nextVelocity =
                (velocity - omega * velocityTerm * dt) * exponential;

            if (!IsFinite(nextCurrent) || !IsFinite(nextVelocity))
            {
                nextCurrent = target;
                nextVelocity = 0f;
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static float Clamp(float value, float minimum, float maximum)
        {
            if (!IsFinite(value)) return minimum;
            if (value <= minimum) return minimum;
            if (value >= maximum) return maximum;
            return value;
        }

        /// <summary>
        /// Computes one cue's DSP target without collapsing its offset when the
        /// device buffer requires a later safe scheduling origin.
        /// </summary>
        public static double FireCueDspTime(
            double sourceDspTime,
            double currentDspTime,
            double minimumLeadSeconds,
            double cueOffsetSeconds)
        {
            if (!IsFinite(sourceDspTime) || !IsFinite(currentDspTime) ||
                !IsFinite(minimumLeadSeconds) || !IsFinite(cueOffsetSeconds) ||
                sourceDspTime < 0d || currentDspTime < 0d ||
                minimumLeadSeconds < 0d || cueOffsetSeconds < 0d)
                return double.NaN;

            double safeBase = Math.Max(sourceDspTime, currentDspTime + minimumLeadSeconds);
            double target = safeBase + cueOffsetSeconds;
            return IsFinite(target) ? target : double.NaN;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static float Clamp01(float value)
        {
            if (float.IsNaN(value)) return 0f;
            if (value <= 0f) return 0f;
            if (value >= 1f) return 1f;
            return value;
        }
    }
}
