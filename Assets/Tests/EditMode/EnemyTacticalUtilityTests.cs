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