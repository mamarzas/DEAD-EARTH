using System;

namespace DeadEarth.Characters
{
    /// <summary>
    /// Deterministic animation-rate calibration shared by embodied actors.
    /// Speeds are metres/second; playback rates are dimensionless Animator speed multipliers.
    /// </summary>
    public static class CharacterAnimationTuning
    {
        public const float WalkReferenceSpeed = 2.2f;
        public const float RunReferenceSpeed = 3.8f;
        public const float SprintReferenceSpeed = 5.0f;
        public const float CrouchReferenceSpeed = 1.35f;
        public const float MinimumPlaybackRate = 0.55f;
        public const float MaximumPlaybackRate = 1.55f;

        /// <summary>
        /// Returns the authored clip's nominal linear speed for a resolved state.
        /// These are calibration anchors, not claims about measured clip displacement.
        /// </summary>
        public static float ReferenceSpeedForState(string state)
        {
            if (string.Equals(state, "Sprint", StringComparison.OrdinalIgnoreCase))
                return SprintReferenceSpeed;

            if (string.Equals(state, "Run", StringComparison.OrdinalIgnoreCase))
                return RunReferenceSpeed;

            if (string.Equals(state, "Stalk", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(state, "Crouch", StringComparison.OrdinalIgnoreCase))
                return CrouchReferenceSpeed;

            return WalkReferenceSpeed;
        }

        public static bool IsLocomotionState(string state)
        {
            return string.Equals(state, "Walk", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(state, "Run", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(state, "Sprint", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(state, "Stalk", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(state, "Strafe", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Rate = clamp(v_ground / v_reference, r_min, r_max).
        /// Invalid external values return 1 (neutral speed) rather than poisoning Animator state.
        /// </summary>
        public static float CalculatePlaybackRate(
            float groundSpeedMetersPerSecond,
            float referenceSpeedMetersPerSecond,
            float minimumRate = MinimumPlaybackRate,
            float maximumRate = MaximumPlaybackRate)
        {
            if (!IsFinite(groundSpeedMetersPerSecond) ||
                !IsFinite(referenceSpeedMetersPerSecond) ||
                !IsFinite(minimumRate) ||
                !IsFinite(maximumRate) ||
                referenceSpeedMetersPerSecond <= 0f ||
                minimumRate <= 0f ||
                maximumRate < minimumRate)
                return 1f;

            float ratio = Math.Max(0f, groundSpeedMetersPerSecond) /
                          referenceSpeedMetersPerSecond;

            if (!IsFinite(ratio))
                return 1f;

            return Math.Max(minimumRate, Math.Min(maximumRate, ratio));
        }

        /// <summary>
        /// Advances normalized full gait-cycle phase from actual ground travel.
        /// One complete left/right cycle spans two stride lengths. Invalid inputs
        /// preserve a finite normalized phase; stationary actors do not advance.
        /// </summary>
        public static float AdvanceGaitPhase(
            float normalizedPhase,
            float groundSpeedMetersPerSecond,
            float strideMeters,
            float deltaTimeSeconds)
        {
            if (!IsFinite(normalizedPhase))
                normalizedPhase = 0f;

            float phase = normalizedPhase - (float)Math.Floor(normalizedPhase);
            if (!IsFinite(groundSpeedMetersPerSecond) ||
                !IsFinite(strideMeters) ||
                !IsFinite(deltaTimeSeconds) ||
                groundSpeedMetersPerSecond <= 0.01f ||
                strideMeters <= 0.01f ||
                deltaTimeSeconds <= 0f)
                return phase;

            double advance = (double)groundSpeedMetersPerSecond *
                deltaTimeSeconds / (2.0 * strideMeters);
            if (double.IsNaN(advance) || double.IsInfinity(advance))
                return phase;

            double next = phase + advance;
            return (float)(next - Math.Floor(next));
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
