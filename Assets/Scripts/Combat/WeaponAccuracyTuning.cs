using System;

namespace DeadEarth.Combat
{
    /// <summary>
    /// Transfers the actor's bounded neuromotor aiming stability into ballistic cone spread.
    /// This tuning changes only the aimed base cone; hip-fire, weapon bloom, recoil and
    /// existing injury/fatigue spread remain separate contributions owned by WeaponController.
    /// </summary>
    public static class WeaponAccuracyTuning
    {
        public const float MinimumAimSpreadMultiplier = 0.78f;
        public const float MaximumAimSpreadMultiplier = 1.12f;
        public const float MaximumSupportedSpreadDegrees = 90f;

        /// <summary>
        /// Higher neuromotor stability narrows aimed base spread. Hip-fire is unchanged.
        /// Invalid base spread is rejected to zero; invalid stability falls back to
        /// an unstable hold so malformed physiology cannot grant free accuracy.
        /// </summary>
        public static float ApplyAimStability(
            float baseSpreadDegrees,
            float normalizedAimStability,
            bool isAiming)
        {
            if (!IsFinite(baseSpreadDegrees) || baseSpreadDegrees <= 0f)
                return 0f;

            float safeBaseSpread = Math.Min(
                MaximumSupportedSpreadDegrees, baseSpreadDegrees);
            if (!isAiming)
                return safeBaseSpread;

            float stability = IsFinite(normalizedAimStability)
                ? Clamp01(normalizedAimStability)
                : 0f;
            float multiplier = MaximumAimSpreadMultiplier +
                (MinimumAimSpreadMultiplier - MaximumAimSpreadMultiplier) * stability;
            return safeBaseSpread * multiplier;
        }

        private static float Clamp01(float value)
        {
            return Math.Max(0f, Math.Min(1f, value));
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
