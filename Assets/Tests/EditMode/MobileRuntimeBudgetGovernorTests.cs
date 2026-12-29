using DeadEarth.Performance;
using NUnit.Framework;

namespace DeadEarth.Tests
{
    public sealed class MobileRuntimeBudgetGovernorTests
    {
        [Test]
        public void PercentileUsesNearestRankAndStableBoundedScratch()
        {
            float[] values = { 5f, 1f, 3f, 4f, 2f };
            float[] scratch = new float[5];
            Assert.AreEqual(3f, MobileRuntimeBudgetMath.Percentile(values, 5, 0.50f, scratch));
            Assert.AreEqual(5f, MobileRuntimeBudgetMath.Percentile(values, 5, 0.95f, scratch));
            Assert.AreEqual(-1f, MobileRuntimeBudgetMath.Percentile(values, 0, 0.95f, scratch));
        }

        [Test]
        public void InvalidTimingSamplesAreNotTreatedAsSlowOrFastFrames()
        {
            Assert.IsFalse(MobileRuntimeBudgetMath.IsValidFrameSample(double.NaN));
            Assert.IsFalse(MobileRuntimeBudgetMath.IsValidFrameSample(double.PositiveInfinity));
            Assert.IsFalse(MobileRuntimeBudgetMath.IsValidFrameSample(0d));
            Assert.IsTrue(MobileRuntimeBudgetMath.IsValidFrameSample(16.7d));
        }

        [Test]
        public void GovernorDegradesOneTierForSustainedPressureAndTwoForCriticalThermalState()
        {
            Assert.AreEqual(1, MobileRuntimeBudgetMath.EvaluateNextTier(0, true, false, false));
            Assert.AreEqual(3, MobileRuntimeBudgetMath.EvaluateNextTier(1, false, true, false));
            Assert.AreEqual(3, MobileRuntimeBudgetMath.EvaluateNextTier(3, true, true, false));
        }

        [Test]
        public void GovernorRecoversOnlyWhenTheRecoveryHoldIsSatisfied()
        {
            Assert.AreEqual(2, MobileRuntimeBudgetMath.EvaluateNextTier(3, false, false, true));
            Assert.AreEqual(3, MobileRuntimeBudgetMath.EvaluateNextTier(3, false, false, false));
        }
    }
}
