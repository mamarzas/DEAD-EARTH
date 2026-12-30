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

    public sealed class MobileRuntimeBudgetPolicyUnityTests
    {
        [Test]
        public void GpuOnlyEvidenceCanDriveEvaluationAndRecovery()
        {
            Assert.IsTrue(MobileRuntimeBudgetPolicy.CanEvaluateBudget(false, true, false));
            Assert.IsTrue(MobileRuntimeBudgetPolicy.HasStableFrameTime(
                false, -1f, true, 20f, 1000f / 30f, 0.68f));
            Assert.IsFalse(MobileRuntimeBudgetPolicy.HasStableFrameTime(
                false, -1f, true, 23f, 1000f / 30f, 0.68f));
        }

        [Test]
        public void EveryAvailableTimingSourceMustBeStableForRecovery()
        {
            Assert.IsTrue(MobileRuntimeBudgetPolicy.HasStableFrameTime(
                true, 20f, true, 21f, 1000f / 30f, 0.68f));
            Assert.IsFalse(MobileRuntimeBudgetPolicy.HasStableFrameTime(
                true, 20f, true, 23f, 1000f / 30f, 0.68f));
            Assert.IsFalse(MobileRuntimeBudgetPolicy.HasStableFrameTime(
                true, 23f, true, 20f, 1000f / 30f, 0.68f));
        }

        [Test]
        public void StaleRetainedTimingSamplesCannotTriggerPressureOrRecovery()
        {
            Assert.IsTrue(MobileRuntimeBudgetPolicy.HasFreshSamples(true, 10f, 7.5f, 2.5f));
            Assert.IsFalse(MobileRuntimeBudgetPolicy.HasFreshSamples(true, 10.01f, 7.5f, 2.5f));
            Assert.IsFalse(MobileRuntimeBudgetPolicy.HasFreshSamples(true, 9f, 9.5f, 2.5f));
            Assert.AreEqual(1.5f, MobileRuntimeBudgetPolicy.SampleAgeSeconds(10f, 8.5f));
            Assert.AreEqual(-1f, MobileRuntimeBudgetPolicy.SampleAgeSeconds(9f, 9.5f));
        }

        [Test]
        public void TimingProviderRecoveryStartsASeparatePercentileWindow()
        {
            Assert.IsTrue(MobileRuntimeBudgetPolicy.ShouldResetSampleWindow(true, 10.01f, 7.5f, 2.5f));
            Assert.IsFalse(MobileRuntimeBudgetPolicy.ShouldResetSampleWindow(true, 10f, 7.5f, 2.5f));
            Assert.IsFalse(MobileRuntimeBudgetPolicy.ShouldResetSampleWindow(false, 10f, -1f, 2.5f));
            Assert.IsTrue(MobileRuntimeBudgetPolicy.ShouldResetSampleWindow(true, 9f, 9.5f, 2.5f));
        }

        [Test]
        public void MissingOrCorruptTimingEvidenceFailsClosed()
        {
            Assert.IsFalse(MobileRuntimeBudgetPolicy.CanEvaluateBudget(false, false, false));
            Assert.IsTrue(MobileRuntimeBudgetPolicy.CanEvaluateBudget(false, false, true));
            Assert.IsFalse(MobileRuntimeBudgetPolicy.HasStableFrameTime(
                false, -1f, false, -1f, 1000f / 30f, 0.68f));
            Assert.IsFalse(MobileRuntimeBudgetPolicy.HasStableFrameTime(
                false, -1f, true, float.NaN, 1000f / 30f, 0.68f));
            Assert.IsFalse(MobileRuntimeBudgetPolicy.HasStableFrameTime(
                false, -1f, true, 20f, 1000f / 30f, 1f));
        }
    }
}
