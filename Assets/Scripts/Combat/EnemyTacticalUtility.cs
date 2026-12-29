using UnityEngine;

namespace DeadEarth.Combat
{
    /// <summary>
    /// Deterministic utility selector for the tactical layer.
    /// Scores are intentionally explainable and bounded; the caller owns movement,
    /// perception and action execution. The selector never invents unavailable options.
    /// </summary>
    public enum EnemySquadRole { Anchor, Flanker, Support, Heavy, Reserve }
    public enum EnemyTacticalAction { HoldAndFire, MoveToCover, Flank, Advance, Retreat }

    public struct EnemyTacticalContext
    {
        public EnemySquadRole Role;
        public float Health01;
        public float DistanceToThreat;
        public float PreferredRange;
        public float IntelConfidence;
        public bool HasVisualContact;
        public bool UnderFire;
        public bool HasCoverOption;
        public bool HasFlankOption;
        public bool HasRetreatOption;
        public bool IsHeavy;
        public float CoverBias, FlankBias, AdvanceBias, RetreatBias;
        public float RiskTolerance;
        public float CoverInformationGain;
        public float FlankInformationGain;
        public float AdvanceInformationGain;
    }

    public static class EnemyTacticalUtility
    {
        // A small margin prevents action oscillation when two options have nearly equal utility.
        public const float DefaultSwitchMargin = 0.18f;
        private const float MinimumFlankIntelConfidence = 0.35f;

        public static float Score(EnemyTacticalAction action, EnemyTacticalContext context)
        {
            float health = Unit(context.Health01, 1f);
            float confidence = Unit(context.IntelConfidence, 0f);
            float distance = NonNegative(context.DistanceToThreat);
            float preferredRange = Mathf.Max(1f, NonNegative(context.PreferredRange, 1f));
            float rangeError = Mathf.Abs(distance - preferredRange);
            float riskTolerance = context.RiskTolerance > 0f
                ? Unit(context.RiskTolerance, 0.5f)
                : 0.5f;

            switch (action)
            {
                case EnemyTacticalAction.HoldAndFire:
                    return (context.HasVisualContact ? 1.10f : 0.08f) +
                           confidence * 0.25f +
                           (rangeError <= 3f ? 0.18f : -0.12f) -
                           (context.UnderFire ? 0.08f : 0f) -
                           (context.Role == EnemySquadRole.Flanker ? 0.25f : 0f);

                case EnemyTacticalAction.MoveToCover:
                    if (!context.HasCoverOption) return float.NegativeInfinity;
                    return 0.48f +
                           (context.UnderFire ? 0.82f : 0f) +
                           (1f - health) * 0.45f +
                           (context.Role == EnemySquadRole.Anchor ? 0.17f : 0f) -
                           (context.IsHeavy ? 0.10f : 0f) +
                           Bias(context.CoverBias) +
                           (1f - riskTolerance) * 0.08f +
                           InformationBonus(context.CoverInformationGain);

                case EnemyTacticalAction.Flank:
                    if (!context.HasFlankOption ||
                        (!context.HasVisualContact && confidence < MinimumFlankIntelConfidence))
                        return float.NegativeInfinity;
                    return 0.20f +
                           (context.Role == EnemySquadRole.Flanker ? 1.12f : 0f) +
                           (context.HasVisualContact ? 0.10f : 0.28f) +
                           (distance > preferredRange * 0.75f ? 0.15f : 0f) +
                           confidence * 0.12f -
                           (context.IsHeavy ? 0.10f : 0f) +
                           Bias(context.FlankBias) +
                           riskTolerance * 0.18f +
                           InformationBonus(context.FlankInformationGain);

                case EnemyTacticalAction.Advance:
                    if (distance <= preferredRange + 1.5f) return float.NegativeInfinity;
                    float excess = Mathf.Clamp01((distance - preferredRange) / preferredRange);
                    return 0.30f + excess * 0.62f +
                           (context.IsHeavy ? 0.20f : 0f) -
                           (context.UnderFire ? 0.16f : 0f) +
                           Bias(context.AdvanceBias) +
                           riskTolerance * 0.12f +
                           InformationBonus(context.AdvanceInformationGain);

                case EnemyTacticalAction.Retreat:
                    // Retreat is a survival action, not a random alternative at healthy state.
                    if (health >= 0.35f || !context.HasRetreatOption) return float.NegativeInfinity;
                    return 1.15f + (0.35f - health) * 1.60f +
                           (context.UnderFire ? 0.25f : 0f) +
                           Bias(context.RetreatBias) +
                           (1f - riskTolerance) * 0.10f;

                default:
                    return float.NegativeInfinity;
            }
        }

        public static EnemyTacticalAction Choose(EnemyTacticalContext context)
        {
            return Choose(context, EnemyTacticalAction.HoldAndFire, 0f);
        }

        /// <summary>
        /// Selects the best currently feasible action, retaining the current action
        /// unless a challenger wins by switchMargin. Pass zero to disable hysteresis.
        /// </summary>
        public static EnemyTacticalAction Choose(
            EnemyTacticalContext context,
            EnemyTacticalAction currentAction,
            float switchMargin = DefaultSwitchMargin)
        {
            EnemyTacticalAction best = EnemyTacticalAction.HoldAndFire;
            float bestScore = Score(best, context);

            Consider(EnemyTacticalAction.MoveToCover, context, ref best, ref bestScore);
            Consider(EnemyTacticalAction.Flank, context, ref best, ref bestScore);
            Consider(EnemyTacticalAction.Advance, context, ref best, ref bestScore);
            Consider(EnemyTacticalAction.Retreat, context, ref best, ref bestScore);

            float currentScore = Score(currentAction, context);
            float margin = NonNegative(switchMargin);
            if (!float.IsNegativeInfinity(currentScore) &&
                currentAction != best &&
                bestScore < currentScore + margin)
                return currentAction;

            return best;
        }

        private static void Consider(
            EnemyTacticalAction candidate,
            EnemyTacticalContext context,
            ref EnemyTacticalAction best,
            ref float bestScore)
        {
            float score = Score(candidate, context);
            if (score > bestScore)
            {
                best = candidate;
                bestScore = score;
            }
        }

        private static float Unit(float value, float fallback)
        {
            return IsFinite(value) ? Mathf.Clamp01(value) : fallback;
        }

        private static float NonNegative(float value, float fallback = 0f)
        {
            return IsFinite(value) ? Mathf.Max(0f, value) : fallback;
        }

        private static float InformationBonus(float value)
        {
            return IsFinite(value)
                ? Mathf.Clamp(value, 0f, EnemyInformationUtility.MaximumInformationGainNats) * 0.18f
                : 0f;
        }

        private static float Bias(float value)
        {
            return IsFinite(value) ? Mathf.Clamp(value, -0.75f, 0.75f) : 0f;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}