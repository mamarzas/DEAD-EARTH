using UnityEngine;

namespace DeadEarth.Combat
{
    /// <summary>
    /// Small, deterministic utility selector for the Chapter 01 tactical layer.
    /// The high-level lifecycle remains an explicit state machine.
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
        public bool IsHeavy;
        public float CoverBias, FlankBias, AdvanceBias, RetreatBias;
    }

    public static class EnemyTacticalUtility
    {
        public static float Score(EnemyTacticalAction action, EnemyTacticalContext context)
        {
            float health = Mathf.Clamp01(context.Health01);
            float confidence = Mathf.Clamp01(context.IntelConfidence);
            float preferredRange = Mathf.Max(1f, context.PreferredRange);
            float rangeError = Mathf.Abs(context.DistanceToThreat - preferredRange);

            switch (action)
            {
                case EnemyTacticalAction.HoldAndFire:
                    return (context.HasVisualContact ? 1.10f : 0.08f) +
                           confidence * 0.25f +
                           (rangeError <= 3f ? 0.18f : -0.12f) -
                           (context.UnderFire ? 0.08f : 0f) -
                           (context.Role == EnemySquadRole.Flanker ? 0.25f : 0f);

                case EnemyTacticalAction.MoveToCover:
                    if (!context.HasCoverOption) return -1f;
                    return 0.48f +
                           (context.UnderFire ? 0.82f : 0f) +
                           (1f - health) * 0.45f +
                           (context.Role == EnemySquadRole.Anchor ? 0.17f : 0f) -
                           (context.IsHeavy ? 0.10f : 0f) + context.CoverBias;

                case EnemyTacticalAction.Flank:
                    if (!context.HasFlankOption) return -1f;
                    return 0.20f +
                           (context.Role == EnemySquadRole.Flanker ? 1.12f : 0f) +
                           (context.HasVisualContact ? 0.10f : 0.28f) +
                           (context.DistanceToThreat > preferredRange * 0.75f ? 0.15f : 0f) +
                           confidence * 0.12f -
                           (context.IsHeavy ? 0.10f : 0f) + context.FlankBias;

                case EnemyTacticalAction.Advance:
                    if (context.DistanceToThreat <= preferredRange + 1.5f) return -0.15f;
                    float excess = Mathf.Clamp01(
                        (context.DistanceToThreat - preferredRange) / preferredRange);
                    return 0.30f + excess * 0.62f +
                           (context.IsHeavy ? 0.20f : 0f) -
                           (context.UnderFire ? 0.16f : 0f) + context.AdvanceBias;

                case EnemyTacticalAction.Retreat:
                    if (health >= 0.35f) return -0.60f;
                    return 1.15f + (0.35f - health) * 1.60f +
                           (context.UnderFire ? 0.25f : 0f) + context.RetreatBias;

                default:
                    return -1f;
            }
        }

        public static EnemyTacticalAction Choose(EnemyTacticalContext context)
        {
            EnemyTacticalAction best = EnemyTacticalAction.HoldAndFire;
            float bestScore = Score(best, context);

            float candidate = Score(EnemyTacticalAction.MoveToCover, context);
            if (candidate > bestScore) { best = EnemyTacticalAction.MoveToCover; bestScore = candidate; }

            candidate = Score(EnemyTacticalAction.Flank, context);
            if (candidate > bestScore) { best = EnemyTacticalAction.Flank; bestScore = candidate; }

            candidate = Score(EnemyTacticalAction.Advance, context);
            if (candidate > bestScore) { best = EnemyTacticalAction.Advance; bestScore = candidate; }

            candidate = Score(EnemyTacticalAction.Retreat, context);
            if (candidate > bestScore) best = EnemyTacticalAction.Retreat;

            return best;
        }
    }
}