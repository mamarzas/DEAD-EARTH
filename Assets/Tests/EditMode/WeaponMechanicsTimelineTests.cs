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

        [TestCase(100d, 100.120d, 0.040d, 100.145d, 0.012d, true)]
        [TestCase(100d, 100.025d, 0.040d, 100.080d, 0.012d, false)]
        [TestCase(100d, 100.120d, 0.040d, 100.131d, 0.012d, false)]
        [TestCase(100d, 100.040d, 0.040d, 100.080d, 0.012d, false)]
        [TestCase(100d, 100.040003d, 0.040d, 100.080d, 0.012d, true)]
        [TestCase(100d, 100.120d, 0.040d, 100.132d, 0.012d, false)]
        [TestCase(100d, 100.120d, 0.040d, 100.132002d, 0.012d, true)]
        public void ScheduledCueReplanningUsesAbsoluteDspDeadline(
            double now, double target, double lead, double predicted,
            double tolerance, bool expected)
        {
            Assert.AreEqual(expected,
                WeaponMechanicsTimelineMath.ShouldReplanScheduledCue(
                    now, target, lead, predicted, tolerance));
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
