using NUnit.Framework;
using DeadEarth.Combat;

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
    }
}