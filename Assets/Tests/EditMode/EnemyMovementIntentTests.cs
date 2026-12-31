using NUnit.Framework;
using DeadEarth.Combat;
using UnityEngine;

namespace DeadEarth.Tests
{
    public sealed class EnemyMovementIntentTests
    {
        [Test]
        public void GaitScalesMatchTheContract()
        {
            Assert.AreEqual(0f, EnemyLocomotionRules.GaitScale(EnemyGait.Idle), 0.0001f);
            Assert.AreEqual(1f, EnemyLocomotionRules.GaitScale(EnemyGait.Walk), 0.0001f);
            Assert.AreEqual(0.72f, EnemyLocomotionRules.GaitScale(EnemyGait.Stalk), 0.0001f);
            Assert.AreEqual(0.80f, EnemyLocomotionRules.GaitScale(EnemyGait.Stalk, true), 0.0001f);
            Assert.AreEqual(1.35f, EnemyLocomotionRules.GaitScale(EnemyGait.Advance), 0.0001f);
            Assert.AreEqual(1.55f, EnemyLocomotionRules.GaitScale(EnemyGait.Flank), 0.0001f);
            Assert.AreEqual(1.25f, EnemyLocomotionRules.GaitScale(EnemyGait.Retreat), 0.0001f);
        }

        [Test]
        public void LocomotionModifiersArePureAndBounded()
        {
            EnemyLocomotionModifiers m = EnemyLocomotionRules.Resolve(EnemyGait.Advance, true, true, true);
            Assert.AreEqual(1.35f * 0.62f * 0.45f, m.SpeedScale, 0.0001f);
            Assert.AreEqual(0.3575f, m.AccelScale, 0.0001f);
            Assert.AreEqual(0.70f, m.TurnScale, 0.0001f);
            Assert.IsFalse(m.AutoBraking);
            Assert.IsFalse(m.StrafeAllowed);
            Assert.IsFalse(EnemyLocomotionRules.Resolve(EnemyGait.Walk, false, false, true).StrafeAllowed);
            Assert.AreEqual(5.5f, EnemyLocomotionRules.BaseAcceleration(true), 0.0001f);
            Assert.AreEqual(260f, EnemyLocomotionRules.BaseAngularSpeed(true), 0.0001f);
        }

        [Test]
        public void SuppressionUsesHoldThenExponentialDecayAndMaxFusion()
        {
            Assert.AreEqual(1f, EnemySuppressionRules.Intensity(1f, 0.35f), 0.0001f);
            Assert.AreEqual(Mathf.Exp(-0.85f * 0.35f),
                EnemySuppressionRules.Intensity(1f, 0.70f), 0.001f);
            Assert.AreEqual(0.25f, EnemySuppressionRules.Intensity(1f, 0.35f + Mathf.Log(4f) / 0.85f), 0.001f);
            Assert.AreEqual(0.60f, EnemySuppressionRules.Combine(0.60f, 0.45f), 0.0001f);
            Assert.AreEqual(0.80f, EnemySuppressionRules.Combine(0.60f, 0.80f), 0.0001f);
        }

        [Test]
        public void SuppressionThresholdsAreExact()
        {
            Assert.AreEqual(1f, EnemySuppressionRules.SpreadMultiplier(0.249f), 0.0001f);
            Assert.AreEqual(1.25f, EnemySuppressionRules.SpreadMultiplier(0.25f), 0.0001f);
            Assert.AreEqual(1.25f, EnemySuppressionRules.SpreadMultiplier(0.50f), 0.0001f);
            Assert.IsFalse(EnemySuppressionRules.BlocksFlankAndStrafe(0.50f));
            Assert.IsTrue(EnemySuppressionRules.BlocksFlankAndStrafe(0.501f));
            Assert.AreEqual(0.40f, EnemySuppressionRules.CoverBias(0.751f, true), 0.0001f);
            Assert.AreEqual(0f, EnemySuppressionRules.CoverBias(0.9f, false), 0.0001f);
        }

        [Test]
        public void FireWindupIsCappedAndRejectsTinyIntervals()
        {
            Assert.IsFalse(EnemyFirePhaseRules.CanSchedule(0.049f));
            Assert.AreEqual(0f, EnemyFirePhaseRules.EffectiveWindup(0.48f, 0.04f, 1f, false), 0.0001f);
            Assert.AreEqual(0.425f, EnemyFirePhaseRules.EffectiveWindup(0.72f, 0.5f, 1f, false), 0.0001f);
            Assert.AreEqual(0.648f, EnemyFirePhaseRules.EffectiveWindup(0.48f, 1.2f, 1f, true), 0.0001f);
            Assert.AreEqual(1.30f, EnemyFirePhaseRules.RecoverEnd(0f, 1.2f, 1.25f), 0.0001f);
            Assert.IsFalse(EnemyFirePhaseRules.CanFireAt(0.47f, 0.48f, 1.48f));
            Assert.IsTrue(EnemyFirePhaseRules.CanFireAt(0.48f, 0.48f, 1.48f));
            Assert.IsFalse(EnemyFirePhaseRules.CanFireAt(1.48f, 0.48f, 1.48f));
            Assert.IsFalse(EnemyFirePhaseRules.CanStartPostShotStrafe(1.09f, 0f, 1.10f, 1.48f));
            Assert.IsTrue(EnemyFirePhaseRules.CanStartPostShotStrafe(1.10f, 0f, 1.10f, 1.48f));
            Assert.IsTrue(EnemyFirePhaseRules.CanStartPostShotStrafe(0.48f, 0f, 0.35f, 1.48f));
            Assert.IsFalse(EnemyFirePhaseRules.CanStartPostShotStrafe(1.48f, 0f, 1.10f, 1.48f));
        }

        [Test]
        public void BallisticLeadUsesDistanceOverProjectileSpeedAndCapsAtPointTwoEight()
        {
            Vector3 origin = Vector3.zero, target = new Vector3(0f, 0f, 24f);
            Vector3 velocity = new Vector3(6f, 0f, 0f);
            Assert.AreEqual(target + Vector3.up * 1.1f, EnemyBallistics.LeadPoint(target, velocity, origin, false));
            Vector3 lead = EnemyBallistics.LeadPoint(target, velocity, origin, true);
            Assert.AreEqual(1.2f, lead.x, 0.002f);
            Assert.AreEqual(1.1f, lead.y, 0.0001f);
            Assert.AreEqual(24f, lead.z, 0.0001f);
            Vector3 invalid = EnemyBallistics.LeadPoint(target, new Vector3(float.NaN, 0f, 0f), origin, true);
            Assert.AreEqual(target + Vector3.up * 1.1f, invalid);
            Vector3 capped = EnemyBallistics.LeadPoint(new Vector3(0f, 0f, 100f), velocity, origin, true);
            Assert.AreEqual(1.68f, capped.x, 0.001f);
        }

        [Test]
        public void SearchDirectionUsesForwardPlusMinusSeventyAndOneForty()
        {
            Vector3 origin = Vector3.zero, velocity = Vector3.right;
            Assert.IsTrue(EnemySearchRules.TryGetDirectionalPoint(0, origin, velocity, 5.5f, out Vector3 p0));
            Assert.IsTrue(EnemySearchRules.TryGetDirectionalPoint(1, origin, velocity, 5.5f, out Vector3 p1));
            Assert.IsTrue(EnemySearchRules.TryGetDirectionalPoint(2, origin, velocity, 5.5f, out Vector3 p2));
            Assert.IsTrue(EnemySearchRules.TryGetDirectionalPoint(3, origin, velocity, 5.5f, out Vector3 p3));
            Assert.IsTrue(EnemySearchRules.TryGetDirectionalPoint(4, origin, velocity, 5.5f, out Vector3 p4));
            Assert.AreEqual(5.5f, p0.magnitude, 0.001f);
            Assert.Greater(p1.z, 0f); Assert.Less(p2.z, 0f);
            Assert.Less(p3.z, p1.z); Assert.Greater(p4.z, p2.z);
            Assert.Less(p3.x, 0f); Assert.Less(p4.x, 0f);
            Assert.IsFalse(EnemySearchRules.TryGetDirectionalPoint(0, origin, Vector3.zero, 5.5f, out _));
        }

        [Test]
        public void SearchConfidenceNarrowsRadiusAndExtendsPause()
        {
            Assert.Greater(EnemySearchRules.RadiusScale(0f), EnemySearchRules.RadiusScale(1f));
            Assert.Less(EnemySearchRules.PauseScale(0f), EnemySearchRules.PauseScale(1f));
        }

        [Test]
        public void ExistingBrainPublicApiRemainsAvailableAlongsideIntent()
        {
            System.Type t = typeof(EnemyCombatBrain);
            string[] properties =
            {
                "Alerted", "Searching", "Investigating", "InCover", "Peeking",
                "Suspicious", "MovingTactically", "Awareness", "PlayerDistance",
                "SquadRole", "RoutineAnimation", "Telegraphing", "Wounded",
                "Suppressed", "RoutinePaused", "PerceptionEnabled",
                "CharacterProfile", "MemoryRecordCount", "Intent", "CurrentGait", "FirePhase"
            };
            for (int i=0;i<properties.Length;i++)
                Assert.IsNotNull(t.GetProperty(properties[i]), "Missing public property " + properties[i]);
            Assert.IsNotNull(t.GetMethod("Configure"));
            Assert.IsNotNull(t.GetMethod("SetTarget"));
            Assert.IsNotNull(t.GetMethod("SetPerceptionEnabled"));
            Assert.IsNotNull(t.GetEvent("Shot"));
        }

        [Test]
        public void ExistingDecisionGuardsRemainADataDrivenTransitionContract()
        {
            Assert.IsTrue(EnemyCombatDecisionRules.ShouldEnterSuspicious(true, true, 0.5f));
            Assert.IsFalse(EnemyCombatDecisionRules.ShouldEnterSuspicious(false, true, 0.5f));
            Assert.IsFalse(EnemyCombatDecisionRules.ShouldEnterSuspicious(true, false, 0.5f));
            Assert.IsFalse(EnemyCombatDecisionRules.ShouldEnterSuspicious(true, true, 1f));
            Assert.IsTrue(EnemyCombatDecisionRules.ShouldBeginSearch(true, 0.9f));
            Assert.IsTrue(EnemyCombatDecisionRules.ShouldBeginSearch(false, 0.05f));
            Assert.IsTrue(EnemyCombatDecisionRules.ShouldFinishSearch(true, 0.9f));
            Assert.IsTrue(EnemyCombatDecisionRules.ShouldConsumeSquadIntel(false, false, false));
            Assert.IsFalse(EnemyCombatDecisionRules.ShouldConsumeSquadIntel(true, false, false));
            Assert.IsFalse(EnemyCombatDecisionRules.ShouldConsumeSquadIntel(false, true, true));
        }

        [Test]
        public void MissingAnimatorControllerOrParametersAreAValidNoOp()
        {
            EnemyAnimatorRig rig = default;
            EnemyAnimatorBinding.Apply(ref rig, default, false, 0f);
            Assert.IsNull(EnemyAnimatorBinding.ResolveState(0u, "Search"));
            Assert.AreEqual("Look", EnemyAnimatorBinding.ResolveAnimationName(
                0u, 0u, default, false, false, false, false, false,
                false, false, false, "Look"));
        }

        [Test]
        public void TacticalCommitDeadlineIsStrictAndDeterministic()
        {
            TacticalCommit commit = new TacticalCommit(EnemyTacticalAction.Flank,
                Vector3.one, 2f, 7.5f, 18f);
            Assert.IsFalse(commit.IsExpired(7.49f));
            Assert.IsTrue(commit.IsExpired(7.5f));
            TacticalCommit invalid = new TacticalCommit(EnemyTacticalAction.Flank,
                Vector3.one, 1f, float.NaN, 5f);
            Assert.IsTrue(invalid.IsExpired(1.1f));
        }

        [Test]
        public void IntentSnapshotSanitizesNonFiniteValuesAndClampsRanges()
        {
            EnemyMovementIntent intent = new EnemyMovementIntent(
                EnemyGait.Walk, new Vector2(float.NaN, 2f), 1.4f,
                float.PositiveInfinity, 270f, EnemyFirePhase.Windup,
                float.NaN, new Vector2(float.PositiveInfinity, 0f),
                false, false, false, false, false);
            Assert.AreEqual(Vector2.zero, intent.LocalPlanarVelocity);
            Assert.AreEqual(1f, intent.Speed01, 0.0001f);
            Assert.AreEqual(0f, intent.TurnRateDegrees, 0.0001f);
            Assert.AreEqual(-90f, intent.AimYawDegrees, 0.0001f);
            Assert.AreEqual(0f, intent.HitSecondsRemaining, 0.0001f);
            Assert.AreEqual(Vector2.zero, intent.HitDirectionLocal);
        }

        [Test]
        public void FlankCancellationRequiresVisibleTargetTurnOverThirtyFiveDegreesTowardActor()
        {
            Assert.IsTrue(EnemyFlankRules.ShouldCancelOnTargetTurn(0f, 40f, 0.1f, 0.8f, true));
            Assert.IsFalse(EnemyFlankRules.ShouldCancelOnTargetTurn(0f, 34.9f, 0.1f, 0.8f, true));
            Assert.IsFalse(EnemyFlankRules.ShouldCancelOnTargetTurn(0f, 45f, 0.8f, 0.1f, true));
            Assert.IsFalse(EnemyFlankRules.ShouldCancelOnTargetTurn(0f, 45f, 0.1f, 0.8f, false));
            Assert.IsFalse(EnemyFlankRules.ShouldCancelOnTargetTurn(0f, 45f, 0.1f, 0.4f, true));
            Assert.IsFalse(EnemyFlankRules.ShouldCancelOnTargetTurn(0f, 45f, 0.1f, 0.8f, true, false));
        }

        [Test]
        public void HitRegionInitialSuppressionMatchesAuthoredImpactSeverity()
        {
            Assert.AreEqual(1f, EnemySuppressionRules.InitialForRegion(EnemyHitRegion.Head), 0.0001f);
            Assert.AreEqual(0.70f, EnemySuppressionRules.InitialForRegion(EnemyHitRegion.Torso), 0.0001f);
            Assert.AreEqual(0.45f, EnemySuppressionRules.InitialForRegion(EnemyHitRegion.Arm), 0.0001f);
            Assert.AreEqual(0.45f, EnemySuppressionRules.InitialForRegion(EnemyHitRegion.Leg), 0.0001f);
            Assert.AreEqual(0.55f, EnemySuppressionRules.InitialForRegion((EnemyHitRegion)(-1)), 0.0001f);
        }

        [Test]
        public void CombatRangeBandBoundariesAreExplicit()
        {
            Assert.AreEqual(EnemyCombatRangeBand.Critical, EnemyCombatGeometry.ClassifyBand(2.49f, 11.5f, 19f, 0.35f));
            Assert.AreEqual(EnemyCombatRangeBand.Close, EnemyCombatGeometry.ClassifyBand(2.5f, 11.5f, 19f, 0.35f));
            Assert.AreEqual(EnemyCombatRangeBand.Effective, EnemyCombatGeometry.ClassifyBand(5.175f, 11.5f, 19f, 0.35f));
            Assert.AreEqual(EnemyCombatRangeBand.Extended, EnemyCombatGeometry.ClassifyBand(14.375f, 11.5f, 19f, 0.35f));
            Assert.AreEqual(EnemyCombatRangeBand.Beyond, EnemyCombatGeometry.ClassifyBand(19f, 11.5f, 19f, 0.35f));
            Assert.AreEqual(EnemyCombatRangeBand.Beyond, EnemyCombatGeometry.ClassifyBand(10.5f, 11.5f, 10f, 0.35f));
            Assert.AreEqual(EnemyCombatRangeBand.Effective, EnemyCombatGeometry.ClassifyBand(9.9f, 11.5f, 10f, 0.35f));
        }
    }
}