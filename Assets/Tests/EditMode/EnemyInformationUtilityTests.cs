using DeadEarth.Combat;
using NUnit.Framework;
using UnityEngine;

namespace DeadEarth.Tests
{
    public sealed class EnemyInformationUtilityTests
    {
        [Test]
        public void ExpectedInformationGainIsZeroWithoutAChanceToDetect()
        {
            Assert.AreEqual(0f,
                EnemyInformationUtility.ExpectedEntropyReduction(25f, 2f, 0f),
                0.0001f);
        }

        [Test]
        public void GreaterBeliefUncertaintyCreatesGreaterPotentialInformationGain()
        {
            float low = EnemyInformationUtility.ExpectedEntropyReduction(1f, 2f, 0.9f);
            float high = EnemyInformationUtility.ExpectedEntropyReduction(16f, 2f, 0.9f);

            Assert.Greater(high, low);
            Assert.LessOrEqual(high, EnemyInformationUtility.MaximumInformationGainNats);
        }

        [Test]
        public void BetterMeasurementPrecisionCreatesGreaterInformationGain()
        {
            float noisy = EnemyInformationUtility.ExpectedEntropyReduction(9f, 5f, 0.8f);
            float precise = EnemyInformationUtility.ExpectedEntropyReduction(9f, 1.5f, 0.8f);

            Assert.Greater(precise, noisy);
        }

        [Test]
        public void DetectionProbabilityScalesTheExpectedGain()
        {
            float uncertain = EnemyInformationUtility.ExpectedEntropyReduction(12f, 2f, 0.25f);
            float likely = EnemyInformationUtility.ExpectedEntropyReduction(12f, 2f, 0.9f);

            Assert.Greater(likely, uncertain);
        }

        [Test]
        public void ViewpointGainFallsWithDistanceAndOcclusion()
        {
            Vector3 belief = Vector3.zero;
            float nearOpen = EnemyInformationUtility.ForViewpoint(
                new Vector3(5f, 0f, 0f), belief, 16f, 2f, 24f, true);
            float farOpen = EnemyInformationUtility.ForViewpoint(
                new Vector3(23f, 0f, 0f), belief, 16f, 2f, 24f, true);
            float nearOccluded = EnemyInformationUtility.ForViewpoint(
                new Vector3(5f, 0f, 0f), belief, 16f, 2f, 24f, false);

            Assert.Greater(nearOpen, farOpen);
            Assert.Greater(nearOpen, nearOccluded);
            Assert.GreaterOrEqual(nearOccluded, 0f);
        }

        [Test]
        public void NonFiniteInputsCannotPoisonTheScore()
        {
            float result = EnemyInformationUtility.ExpectedEntropyReduction(
                float.NaN, float.PositiveInfinity, float.NaN);
            Assert.AreEqual(0f, result);
        }
    }
}