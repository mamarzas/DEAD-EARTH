using NUnit.Framework;
using DeadEarth.Combat;

namespace DeadEarth.Tests.EditMode
{
    public sealed class WeaponMechanicsTimelineTests
    {
        [TestCase(0f, 0f)]
        [TestCase(0.12f, 0f)]
        [TestCase(0.25f, 1f)]
        [TestCase(0.40f, 1f)]
        [TestCase(0.58f, 1f)]
        [TestCase(0.70f, 0f)]
        [TestCase(1f, 0f)]
        public void MagazineTimelineHasBoundedRestAndEjectPhases(float phase, float expected)
        {
            Assert.That(WeaponMechanicsTimelineMath.MagazineOffset(phase),
                Is.EqualTo(expected).Within(0.0001f));
        }

        [Test]
        public void MagazineTimelineMovesOutThenReturnsWithoutOvershoot()
        {
            float previous = 0f;
            for (int i = 0; i <= 1000; i++)
            {
                float value = WeaponMechanicsTimelineMath.MagazineOffset(i / 1000f);
                Assert.That(value, Is.InRange(0f, 1f));
                if (i <= 580) Assert.That(value + 0.0001f, Is.GreaterThanOrEqualTo(previous));
                previous = value;
            }
            Assert.That(WeaponMechanicsTimelineMath.MagazineOffset(0.70f), Is.EqualTo(0f));
        }

        [TestCase(0f, 0f)]
        [TestCase(0.77f, 0f)]
        [TestCase(0.855f, 1f)]
        [TestCase(0.88f, 1f)]
        [TestCase(0.95f, 0f)]
        [TestCase(1f, 0f)]
        public void BoltTimelineIsBoundedAndReturnsToRest(float phase, float expected)
        {
            Assert.That(WeaponMechanicsTimelineMath.BoltOffset(phase),
                Is.EqualTo(expected).Within(0.0001f));
        }

        [Test]
        public void MagazineEjectAndReturnSegmentsAreMonotonic()
        {
            float previous = 0f;
            for (int i = 0; i <= 1000; i++)
            {
                float phase = 0.13f + 0.12f * i / 1000f;
                float value = WeaponMechanicsTimelineMath.MagazineOffset(phase);
                Assert.That(value + 0.000001f, Is.GreaterThanOrEqualTo(previous));
                previous = value;
            }

            previous = 1f;
            for (int i = 0; i <= 1000; i++)
            {
                float phase = 0.58f + 0.12f * i / 1000f;
                float value = WeaponMechanicsTimelineMath.MagazineOffset(phase);
                Assert.That(value, Is.LessThanOrEqualTo(previous + 0.000001f));
                previous = value;
            }
        }

        [Test]
        public void BoltRearwardAndReturnSegmentsAreMonotonic()
        {
            float previous = 0f;
            for (int i = 0; i <= 1000; i++)
            {
                float phase = 0.78f + 0.075f * i / 1000f;
                float value = WeaponMechanicsTimelineMath.BoltOffset(phase);
                Assert.That(value + 0.000001f, Is.GreaterThanOrEqualTo(previous));
                previous = value;
            }

            previous = 1f;
            for (int i = 0; i <= 1000; i++)
            {
                float phase = 0.88f + 0.07f * i / 1000f;
                float value = WeaponMechanicsTimelineMath.BoltOffset(phase);
                Assert.That(value, Is.LessThanOrEqualTo(previous + 0.000001f));
                previous = value;
            }
        }

        [Test]
        public void FireCueDspTargetsPreserveRelativeOffsetsAfterSafeLead()
        {
            double rear = WeaponMechanicsTimelineMath.FireCueDspTime(
                100.0d, 100.0d, 0.050d, 0.006d);
            double returning = WeaponMechanicsTimelineMath.FireCueDspTime(
                100.0d, 100.0d, 0.050d, 0.038d);
            Assert.That(rear, Is.EqualTo(100.056d).Within(0.0000001d));
            Assert.That(returning, Is.EqualTo(100.088d).Within(0.0000001d));
            Assert.That(returning - rear, Is.EqualTo(0.032d).Within(0.0000001d));

            double futureSource = WeaponMechanicsTimelineMath.FireCueDspTime(
                100.200d, 100.000d, 0.050d, 0.006d);
            Assert.That(futureSource, Is.EqualTo(100.206d).Within(0.0000001d));
            Assert.IsTrue(double.IsNaN(WeaponMechanicsTimelineMath.FireCueDspTime(
                double.NaN, 100d, 0.05d, 0.006d)));
        }

        [Test]
        public void CriticalDampedSpringSettlesToTargetWithoutOvershoot()
        {
            float position = 0f;
            float velocity = 120f;
            float maximum = 0f;
            for (int i = 0; i < 240; i++)
            {
                WeaponMechanicsTimelineMath.EvaluateCriticalDampedSpring(
                    position, velocity, 0f, 1f / 240f, 70f,
                    out position, out velocity);
                Assert.That(position, Is.InRange(0f, 1f));
                maximum = System.Math.Max(maximum, position);
            }

            Assert.That(maximum, Is.InRange(0.45f, 0.95f));
            Assert.That(position, Is.LessThan(0.005f));
            Assert.That(System.Math.Abs(velocity), Is.LessThan(0.05f));
        }

        [Test]
        public void CriticalDampedSpringIsTimeStepInvariantAndStableAcrossLongFrames()
        {
            WeaponMechanicsTimelineMath.EvaluateCriticalDampedSpring(
                0.35f, -0.8f, 0.10f, 0.20f, 16f,
                out float oneStepPosition, out float oneStepVelocity);

            float splitPosition = 0.35f;
            float splitVelocity = -0.8f;
            for (int i = 0; i < 20; i++)
            {
                WeaponMechanicsTimelineMath.EvaluateCriticalDampedSpring(
                    splitPosition, splitVelocity, 0.10f, 0.01f, 16f,
                    out splitPosition, out splitVelocity);
            }

            Assert.That(splitPosition, Is.EqualTo(oneStepPosition).Within(0.00001f));
            Assert.That(splitVelocity, Is.EqualTo(oneStepVelocity).Within(0.0001f));

            WeaponMechanicsTimelineMath.EvaluateCriticalDampedSpring(
                0.8f, 2f, 0.2f, 5f, 16f,
                out float longFramePosition, out float longFrameVelocity);
            Assert.That(float.IsNaN(longFramePosition) || float.IsInfinity(longFramePosition), Is.False);
            Assert.That(float.IsNaN(longFrameVelocity) || float.IsInfinity(longFrameVelocity), Is.False);
            Assert.That(longFramePosition, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(longFrameVelocity, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void TimelineInterpolationIsMonotonicAndFinite()
        {
            float previous = 0f;
            for (int i = 0; i <= 1000; i++)
            {
                float value = WeaponMechanicsTimelineMath.SmoothStep01(i / 1000f);
                Assert.That(float.IsNaN(value) || float.IsInfinity(value), Is.False);
                Assert.That(value + 0.000001f, Is.GreaterThanOrEqualTo(previous));
                previous = value;
            }
        }
    }
}
