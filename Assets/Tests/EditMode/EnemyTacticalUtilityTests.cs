using NUnit.Framework;
using DeadEarth.Combat;
using UnityEngine;

namespace DeadEarth.Tests
{
    public sealed class EnemyTacticalUtilityTests
    {
        [Test]
        public void AnchorUnderFirePrefersAvailableCover()
        {
            var context = new EnemyTacticalContext
            {
                Role = EnemySquadRole.Anchor,
                Health01 = 0.9f,
                DistanceToThreat = 12f,
                PreferredRange = 11.5f,
                IntelConfidence = 0.8f,
                HasVisualContact = true,
                UnderFire = true,
                HasCoverOption = true,
                HasFlankOption = false,
                IsHeavy = false
            };

            Assert.AreEqual(EnemyTacticalAction.MoveToCover, EnemyTacticalUtility.Choose(context));
        }

        [Test]
        public void FlankerUsesFlankWhenAReachableLaneExists()
        {
            var context = new EnemyTacticalContext
            {
                Role = EnemySquadRole.Flanker,
                Health01 = 0.95f,
                DistanceToThreat = 15f,
                PreferredRange = 11.5f,
                IntelConfidence = 0.9f,
                HasVisualContact = true,
                UnderFire = false,
                HasCoverOption = false,
                HasFlankOption = true,
                IsHeavy = false
            };

            Assert.AreEqual(EnemyTacticalAction.Flank, EnemyTacticalUtility.Choose(context));
        }

        [Test]
        public void CriticallyWoundedEnemyRetreatsUnderPressure()
        {
            var context = new EnemyTacticalContext
            {
                Role = EnemySquadRole.Support,
                Health01 = 0.08f,
                DistanceToThreat = 8f,
                PreferredRange = 11.5f,
                IntelConfidence = 1f,
                HasVisualContact = true,
                UnderFire = true,
                HasCoverOption = false,
                HasFlankOption = false,
                HasRetreatOption = true,
                IsHeavy = false
            };

            Assert.AreEqual(EnemyTacticalAction.Retreat, EnemyTacticalUtility.Choose(context));
        }

        [Test]
        public void EnemyDoesNotSelectUnavailableFlankOrCover()
        {
            var context = new EnemyTacticalContext
            {
                Role = EnemySquadRole.Flanker,
                Health01 = 0.9f,
                DistanceToThreat = 8f,
                PreferredRange = 11.5f,
                IntelConfidence = 0.7f,
                HasVisualContact = true,
                UnderFire = false,
                HasCoverOption = false,
                HasFlankOption = false,
                IsHeavy = false
            };

            var action = EnemyTacticalUtility.Choose(context);
            Assert.AreNotEqual(EnemyTacticalAction.MoveToCover, action);
            Assert.AreNotEqual(EnemyTacticalAction.Flank, action);
        }

        [Test]
        public void FlankerCanChooseAnIntelLedFlankWithoutCurrentVisualContact()
        {
            var context = new EnemyTacticalContext
            {
                Role = EnemySquadRole.Flanker,
                Health01 = 0.82f,
                DistanceToThreat = 16f,
                PreferredRange = 11.5f,
                IntelConfidence = 0.68f,
                HasVisualContact = false,
                UnderFire = false,
                HasCoverOption = true,
                HasFlankOption = true,
                IsHeavy = false
            };

            Assert.AreEqual(EnemyTacticalAction.Flank, EnemyTacticalUtility.Choose(context));
        }

        [Test]
        public void LowConfidenceCannotAuthorizeAnUnseenFlank()
        {
            var context = new EnemyTacticalContext
            {
                Role = EnemySquadRole.Flanker,
                Health01 = 0.9f,
                DistanceToThreat = 18f,
                PreferredRange = 11.5f,
                IntelConfidence = 0.12f,
                HasVisualContact = false,
                HasFlankOption = true
            };

            Assert.AreNotEqual(EnemyTacticalAction.Flank, EnemyTacticalUtility.Choose(context));
        }

        [Test]
        public void CurrentFeasibleActionIsRetainedWhenScoresAreNearlyTied()
        {
            var context = new EnemyTacticalContext
            {
                Role = EnemySquadRole.Anchor,
                Health01 = 0.9f,
                DistanceToThreat = 12f,
                PreferredRange = 11.5f,
                IntelConfidence = 0.8f,
                HasVisualContact = true,
                UnderFire = true,
                HasCoverOption = true
            };

            Assert.AreEqual(EnemyTacticalAction.HoldAndFire,
                EnemyTacticalUtility.Choose(context, EnemyTacticalAction.HoldAndFire, 0.2f));
            Assert.AreEqual(EnemyTacticalAction.MoveToCover,
                EnemyTacticalUtility.Choose(context, EnemyTacticalAction.HoldAndFire, 0f));
        }

        [Test]
        public void HysteresisNeverRetainsAnActionWhosePrerequisiteDisappeared()
        {
            var context = new EnemyTacticalContext
            {
                Role = EnemySquadRole.Flanker,
                Health01 = 0.9f,
                DistanceToThreat = 12f,
                PreferredRange = 11.5f,
                IntelConfidence = 0.9f,
                HasVisualContact = true,
                HasFlankOption = false
            };

            Assert.AreNotEqual(EnemyTacticalAction.Flank,
                EnemyTacticalUtility.Choose(context, EnemyTacticalAction.Flank, 10f));
        }

        [Test]
        public void NonFiniteInputsDoNotPoisonDecisionScores()
        {
            var context = new EnemyTacticalContext
            {
                Health01 = float.NaN,
                DistanceToThreat = float.PositiveInfinity,
                PreferredRange = float.NaN,
                IntelConfidence = float.NaN,
                CoverBias = float.NaN,
                FlankBias = float.PositiveInfinity,
                AdvanceBias = float.NegativeInfinity,
                RetreatBias = float.NaN
            };

            Assert.AreEqual(EnemyTacticalAction.HoldAndFire, EnemyTacticalUtility.Choose(context));
        }


        [Test]
        public void RiskToleranceChangesFlankAndCoverPreferenceWithoutOverridingFeasibility()
        {
            var cautious = new EnemyTacticalContext
            {
                Role = EnemySquadRole.Flanker,
                Health01 = 0.8f,
                DistanceToThreat = 18f,
                PreferredRange = 11.5f,
                IntelConfidence = 0.8f,
                HasVisualContact = true,
                HasCoverOption = true,
                HasFlankOption = true,
                RiskTolerance = 0.1f
            };
            var bold = cautious;
            bold.RiskTolerance = 0.9f;

            Assert.Greater(EnemyTacticalUtility.Score(EnemyTacticalAction.Flank, bold),
                EnemyTacticalUtility.Score(EnemyTacticalAction.Flank, cautious));
            Assert.Greater(EnemyTacticalUtility.Score(EnemyTacticalAction.MoveToCover, cautious),
                EnemyTacticalUtility.Score(EnemyTacticalAction.MoveToCover, bold));
        }

        [Test]
        public void HeavyRoleReceivesTheAuthoredCoverAndFlankTradeoff()
        {
            var light = new EnemyTacticalContext
            {
                Role = EnemySquadRole.Flanker,
                Health01 = 0.8f,
                DistanceToThreat = 16f,
                PreferredRange = 11.5f,
                IntelConfidence = 0.8f,
                HasVisualContact = true,
                HasCoverOption = true,
                HasFlankOption = true,
                IsHeavy = false
            };
            var heavy = light;
            heavy.Role = EnemySquadRole.Heavy;
            heavy.IsHeavy = true;

            Assert.Less(EnemyTacticalUtility.Score(EnemyTacticalAction.MoveToCover, heavy),
                EnemyTacticalUtility.Score(EnemyTacticalAction.MoveToCover, light));
            Assert.Less(EnemyTacticalUtility.Score(EnemyTacticalAction.Flank, heavy),
                EnemyTacticalUtility.Score(EnemyTacticalAction.Flank, light));
        }

        [Test]
        public void RetreatIsInfeasibleWithoutAReachableEscapeDestination()
        {
            var context = new EnemyTacticalContext
            {
                Role = EnemySquadRole.Support,
                Health01 = 0.05f,
                DistanceToThreat = 7f,
                PreferredRange = 11.5f,
                IntelConfidence = 0.9f,
                HasVisualContact = true,
                UnderFire = true,
                HasRetreatOption = false
            };

            Assert.IsTrue(float.IsNegativeInfinity(
                EnemyTacticalUtility.Score(EnemyTacticalAction.Retreat, context)));
            Assert.AreNotEqual(EnemyTacticalAction.Retreat, EnemyTacticalUtility.Choose(context));
        }

        [Test]
        public void SuppressionReducesTheUtilityOfAdvancing()
        {
            var context = new EnemyTacticalContext
            {
                Role = EnemySquadRole.Heavy,
                Health01 = 0.9f,
                DistanceToThreat = 24f,
                PreferredRange = 11.5f,
                IntelConfidence = 0.8f,
                HasVisualContact = true,
                UnderFire = false,
                IsHeavy = true
            };
            float safeAdvanceScore = EnemyTacticalUtility.Score(EnemyTacticalAction.Advance, context);
            context.UnderFire = true;
            float suppressedAdvanceScore = EnemyTacticalUtility.Score(EnemyTacticalAction.Advance, context);

            Assert.Less(suppressedAdvanceScore, safeAdvanceScore);
        }

        [Test]
        public void TacticalChoiceIsDeterministicForTheSameEvidence()
        {
            var context = new EnemyTacticalContext
            {
                Role = EnemySquadRole.Flanker,
                Health01 = 0.55f,
                DistanceToThreat = 19f,
                PreferredRange = 11.5f,
                IntelConfidence = 0.6f,
                HasVisualContact = false,
                UnderFire = false,
                HasCoverOption = true,
                HasFlankOption = true,
                IsHeavy = false
            };

            Assert.AreEqual(EnemyTacticalUtility.Choose(context), EnemyTacticalUtility.Choose(context));
        }

        [Test]
        public void ExpectedInformationGainImprovesAFeasibleTacticalOption()
        {
            var context = new EnemyTacticalContext
            {
                Role = EnemySquadRole.Anchor,
                Health01 = 0.8f,
                DistanceToThreat = 12f,
                PreferredRange = 11.5f,
                IntelConfidence = 0.8f,
                HasVisualContact = true,
                HasCoverOption = true,
                CoverInformationGain = 0.1f
            };

            float lowInformation = EnemyTacticalUtility.Score(
                EnemyTacticalAction.MoveToCover, context);
            context.CoverInformationGain = 1.2f;
            float highInformation = EnemyTacticalUtility.Score(
                EnemyTacticalAction.MoveToCover, context);

            Assert.Greater(highInformation, lowInformation);
        }

        [Test]
        public void InformationGainCannotMakeAnUnavailableTacticalOptionFeasible()
        {
            var context = new EnemyTacticalContext
            {
                Role = EnemySquadRole.Flanker,
                Health01 = 0.9f,
                DistanceToThreat = 18f,
                PreferredRange = 11.5f,
                IntelConfidence = 0.9f,
                HasVisualContact = true,
                HasFlankOption = false,
                FlankInformationGain = EnemyInformationUtility.MaximumInformationGainNats
            };

            Assert.IsTrue(float.IsNegativeInfinity(
                EnemyTacticalUtility.Score(EnemyTacticalAction.Flank, context)));
        }

        [Test]
        public void NonFiniteInformationGainContributesNoTacticalBonus()
        {
            var context = new EnemyTacticalContext
            {
                Role = EnemySquadRole.Anchor,
                Health01 = 0.8f,
                DistanceToThreat = 12f,
                PreferredRange = 11.5f,
                HasCoverOption = true,
                CoverInformationGain = float.NaN
            };

            Assert.AreEqual(EnemyTacticalUtility.Score(
                    EnemyTacticalAction.MoveToCover,
                    new EnemyTacticalContext
                    {
                        Role = context.Role,
                        Health01 = context.Health01,
                        DistanceToThreat = context.DistanceToThreat,
                        PreferredRange = context.PreferredRange,
                        HasCoverOption = true
                    }),
                EnemyTacticalUtility.Score(EnemyTacticalAction.MoveToCover, context),
                0.0001f);
        }

        [Test]
        public void PatrolRolesAreAssignedPerAuthoredGroupNotAcrossTheWholeIsland()
        {
            var coordinatorObject = new GameObject("Squad coordinator test");
            var coordinator = coordinatorObject.AddComponent<EnemySquadCoordinator>();
            var beachAnchorObject = new GameObject("Beach anchor");
            var beachFlankerObject = new GameObject("Beach flanker");
            var stationAnchorObject = new GameObject("Station anchor");
            var wardenObject = new GameObject("Station heavy");

            try
            {
                var beachAnchor = beachAnchorObject.AddComponent<EnemyCombatBrain>();
                var beachFlanker = beachFlankerObject.AddComponent<EnemyCombatBrain>();
                var stationAnchor = stationAnchorObject.AddComponent<EnemyCombatBrain>();
                var warden = wardenObject.AddComponent<EnemyCombatBrain>();

                coordinator.Register(beachAnchor, "beach.a", false);
                coordinator.Register(beachFlanker, "beach.b", false);
                coordinator.Register(stationAnchor, "station.a", false);
                coordinator.Register(warden, "station.b", true);

                Assert.AreEqual(EnemySquadRole.Anchor, coordinator.RoleFor(beachAnchor, false));
                Assert.AreEqual(EnemySquadRole.Flanker, coordinator.RoleFor(beachFlanker, false));
                Assert.AreEqual(EnemySquadRole.Anchor, coordinator.RoleFor(stationAnchor, false));
                Assert.AreEqual(EnemySquadRole.Heavy, coordinator.RoleFor(warden, true));
                Assert.AreEqual(4, coordinator.MemberCount);
            }
            finally
            {
                Object.DestroyImmediate(beachAnchorObject);
                Object.DestroyImmediate(beachFlankerObject);
                Object.DestroyImmediate(stationAnchorObject);
                Object.DestroyImmediate(wardenObject);
                Object.DestroyImmediate(coordinatorObject);
            }
        }
    }
}