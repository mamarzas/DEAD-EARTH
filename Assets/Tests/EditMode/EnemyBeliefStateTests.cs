using DeadEarth.Combat;
using NUnit.Framework;
using UnityEngine;

namespace DeadEarth.Tests
{
    public sealed class EnemyBeliefStateTests
    {
        [Test]
        public void StrongVisualObservationInitializesBoundedBelief()
        {
            var belief = new EnemyBeliefState();

            Assert.IsTrue(belief.Observe(Vector3.zero, 1f, 0.55f, 0f, 0.055f));
            Assert.IsTrue(belief.IsInitialized);
            Assert.AreEqual(Vector3.zero, belief.Position);
            Assert.AreEqual(1f, belief.Confidence, 0.0001f);
            Assert.Greater(belief.UncertaintyRadius95, 0f);
            Assert.Less(belief.UncertaintyRadius95, 2f);
        }

        [Test]
        public void LowConfidenceDistantAudioDoesNotTeleportStrongVisualBelief()
        {
            var belief = new EnemyBeliefState();
            belief.Observe(Vector3.zero, 1f, 0.55f, 0f, 0.055f);

            Assert.IsTrue(belief.Observe(
                new Vector3(20f, 0f, 0f), 0.25f, 8f, 0.1f, 0.22f));

            Assert.Less(Mathf.Abs(belief.Position.x), 0.1f);
            Assert.Greater(belief.Confidence, 0.98f);
        }

        [Test]
        public void RepeatedReliableObservationReducesPositionalUncertainty()
        {
            var belief = new EnemyBeliefState();
            belief.Observe(Vector3.zero, 1f, 0.55f, 0f, 0.055f);
            float initialRadius = belief.UncertaintyRadius95;

            belief.Observe(Vector3.zero, 1f, 0.55f, 0.5f, 0.055f);

            Assert.Less(belief.UncertaintyRadius95, initialRadius);
        }

        [Test]
        public void UncertaintyGrowsAndConfidenceDecaysWithoutNewEvidence()
        {
            var belief = new EnemyBeliefState();
            belief.Observe(Vector3.zero, 0.8f, 0.55f, 0f, 0.2f);
            float initialRadius = belief.UncertaintyRadius95;

            Assert.IsTrue(belief.AdvanceTo(3f));

            Assert.AreEqual(0.8f * Mathf.Exp(-0.6f), belief.Confidence, 0.0001f);
            Assert.Greater(belief.UncertaintyRadius95, initialRadius);
        }

        [Test]
        public void PredictionDoesNotExtrapolateTargetMotionIndefinitely()
        {
            var belief = new EnemyBeliefState();
            belief.Observe(Vector3.zero, 1f, 0.55f, 0f, 0.055f);
            belief.Observe(new Vector3(4f, 0f, 0f), 1f, 0.55f, 0.5f, 0.055f);
            Vector3 beforeLongPrediction = belief.Position;

            belief.AdvanceTo(20f);

            Assert.LessOrEqual(
                Vector3.Distance(beforeLongPrediction, belief.Position),
                7.5001f);
        }

        [Test]
        public void PredictionHorizonIsCumulativeAcrossFrameUpdates()
        {
            var belief = new EnemyBeliefState();
            belief.Observe(Vector3.zero, 1f, 0.55f, 0f, 0.055f);
            belief.Observe(new Vector3(4f, 0f, 0f), 1f, 0.55f, 0.5f, 0.055f);

            for (int step = 6; step <= 18; step++)
                belief.AdvanceTo(step * 0.1f);

            Vector3 afterPredictionHorizon = belief.Position;
            for (int step = 19; step <= 100; step++)
                belief.AdvanceTo(step * 0.1f);

            Assert.AreEqual(afterPredictionHorizon, belief.Position);
        }

        [Test]
        public void SearchPatternIsStableAndStaysInsideConfiguredRadius()
        {
            var first = new EnemyBeliefState();
            var second = new EnemyBeliefState();
            first.Observe(new Vector3(4f, 0f, 7f), 1f, 0.55f, 0f, 0.055f);
            second.Observe(new Vector3(4f, 0f, 7f), 1f, 0.55f, 0f, 0.055f);

            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(first.TryGetSearchPoint(i, 4, 5.5f, 817, out Vector3 a));
                Assert.IsTrue(second.TryGetSearchPoint(i, 4, 5.5f, 817, out Vector3 b));
                Assert.AreEqual(a, b);
                Assert.LessOrEqual(
                    Vector2.Distance(new Vector2(4f, 7f), new Vector2(a.x, a.z)),
                    5.5001f);
            }
        }

        [Test]
        public void SearchRadiusRespondsToGrowingBeliefUncertainty()
        {
            var belief = new EnemyBeliefState();
            belief.Observe(Vector3.zero, 1f, 0.55f, 0f, 0.055f);
            belief.TryGetSearchPoint(2, 4, 5.5f, 12, out Vector3 initialPoint);
            float initialDistance = new Vector2(initialPoint.x, initialPoint.z).magnitude;

            belief.AdvanceTo(5f);
            belief.TryGetSearchPoint(2, 4, 5.5f, 12, out Vector3 laterPoint);
            float laterDistance = new Vector2(laterPoint.x, laterPoint.z).magnitude;

            Assert.Greater(laterDistance, initialDistance);
        }

        [Test]
        public void InvalidNumericInputsAreRejectedWithoutInitializingState()
        {
            var belief = new EnemyBeliefState();

            Assert.IsFalse(belief.Observe(
                new Vector3(float.NaN, 0f, 0f), 1f, 0.55f, 0f, 0.055f));
            Assert.IsFalse(belief.Observe(
                Vector3.zero, float.PositiveInfinity, 0.55f, 0f, 0.055f));
            Assert.IsFalse(belief.AdvanceTo(float.NaN));
            Assert.IsFalse(belief.IsInitialized);
        }

        [Test]
        public void OutOfOrderObservationCannotRewindBeliefTime()
        {
            var belief = new EnemyBeliefState();
            belief.Observe(Vector3.zero, 1f, 0.55f, 1f, 0.055f);
            Vector3 before = belief.Position;

            Assert.IsFalse(belief.Observe(
                Vector3.right, 1f, 0.55f, 0.5f, 0.055f));
            Assert.AreEqual(before, belief.Position);
        }

        [Test]
        public void LearnedDirectionChangesOnlySearchAngleNotRadialProbability()
        {
            var baseline = new EnemyBeliefState();
            var biased = new EnemyBeliefState();
            baseline.Observe(Vector3.zero, 1f, 0.55f, 0f, 0.055f);
            biased.Observe(Vector3.zero, 1f, 0.55f, 0f, 0.055f);

            Assert.IsTrue(baseline.TryGetSearchPoint(2, 4, 5.5f, 81, out Vector3 plain));
            Assert.IsTrue(biased.TryGetSearchPoint(
                2, 4, 5.5f, 81, Vector2.up, 1f, out Vector3 directed));

            float plainRadius = new Vector2(plain.x, plain.z).magnitude;
            float directedRadius = new Vector2(directed.x, directed.z).magnitude;
            Assert.AreEqual(plainRadius, directedRadius, 0.0001f);
            Assert.AreNotEqual(plain, directed);
        }

        [Test]
        public void ResetClearsAllBeliefState()
        {
            var belief = new EnemyBeliefState();
            belief.Observe(Vector3.one, 1f, 0.55f, 0f, 0.055f);

            belief.Reset();

            Assert.IsFalse(belief.IsInitialized);
            Assert.AreEqual(0f, belief.Confidence);
            Assert.AreEqual(0f, belief.UncertaintyRadius95);
        }
    }
}