using DeadEarth.Combat;
using NUnit.Framework;
using UnityEngine;

namespace DeadEarth.Tests
{
    public sealed class EnemySearchProgressRulesTests
    {
        [Test]
        public void PendingPathCannotBeCountedAsReached()
        {
            Assert.IsFalse(EnemySearchProgressRules.HasReachedDestination(
                true, true, Vector3.zero, Vector3.zero, 0f, 0.2f, 0.4f));
        }

        [Test]
        public void CompletePathAtTheDestinationCountsAsReached()
        {
            Assert.IsTrue(EnemySearchProgressRules.HasReachedDestination(
                false, true, new Vector3(0.2f, 0f, 0f), Vector3.zero, 0.2f, 0.2f, 0.4f));
        }

        [Test]
        public void PathThatStillHasMeaningfulDistanceCannotAdvanceSearch()
        {
            Assert.IsFalse(EnemySearchProgressRules.HasReachedDestination(
                false, true, Vector3.zero, Vector3.right * 5f, 4.8f, 0.2f, 0.4f));
        }

        [Test]
        public void DisappearedPathDoesNotCountAsReachedWhenActorIsFarAway()
        {
            Assert.IsFalse(EnemySearchProgressRules.HasReachedDestination(
                false, false, Vector3.zero, Vector3.forward * 5f,
                float.PositiveInfinity, 0.2f, 0.4f));
        }

        [Test]
        public void DisappearedPathCountsOnlyWhenActorIsPhysicallyAtTheWaypoint()
        {
            Assert.IsTrue(EnemySearchProgressRules.HasReachedDestination(
                false, false, Vector3.right * 0.4f, Vector3.zero,
                float.PositiveInfinity, 0.2f, 0.4f));
        }

        [Test]
        public void NonFinitePathDistanceCannotCountAsReachedWhilePathExists()
        {
            Assert.IsFalse(EnemySearchProgressRules.HasReachedDestination(
                false, true, Vector3.zero, Vector3.zero,
                float.PositiveInfinity, 0.2f, 0.4f));
        }

        [Test]
        public void NonFinitePositionsAndSettingsAreRejected()
        {
            Assert.IsFalse(EnemySearchProgressRules.HasReachedDestination(
                false, false, new Vector3(float.NaN, 0f, 0f), Vector3.zero,
                0f, 0.2f, 0.4f));
            Assert.IsFalse(EnemySearchProgressRules.HasReachedDestination(
                false, false, Vector3.zero, Vector3.zero,
                0f, float.NaN, 0.4f));
        }
    }
}
