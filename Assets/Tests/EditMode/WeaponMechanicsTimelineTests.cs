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
