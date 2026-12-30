using DeadEarth.Performance;

static class Program
{
    private static int assertions;

    private static void Check(bool condition, string message)
    {
        assertions++;
        if (!condition)
            throw new InvalidOperationException("Mobile runtime budget policy assertion failed: " + message);
    }

    private static void GpuOnlyEvidenceIsSufficient()
    {
        Check(MobileRuntimeBudgetPolicy.CanEvaluateBudget(false, true, false),
            "valid GPU timings must be evaluated when CPU timings and thermal telemetry are unavailable");
        Check(MobileRuntimeBudgetPolicy.HasStableFrameTime(
                false, -1f, true, 20f, 1000f / 30f, 0.68f),
            "GPU-only p95 below the recovery threshold must permit recovery");
        Check(!MobileRuntimeBudgetPolicy.HasStableFrameTime(
                false, -1f, true, 23f, 1000f / 30f, 0.68f),
            "GPU-only p95 above the recovery threshold must block recovery");
    }

    private static void CpuOnlyEvidenceRemainsSupported()
    {
        Check(MobileRuntimeBudgetPolicy.CanEvaluateBudget(true, false, false),
            "CPU-only timing evidence must remain evaluable");
        Check(MobileRuntimeBudgetPolicy.HasStableFrameTime(
                true, 20f, false, -1f, 1000f / 30f, 0.68f),
            "CPU-only p95 below recovery threshold must permit recovery");
    }

    private static void BothAvailableSourcesMustBeStable()
    {
        Check(MobileRuntimeBudgetPolicy.HasStableFrameTime(
                true, 20f, true, 21f, 1000f / 30f, 0.68f),
            "both available metrics below threshold must permit recovery");
        Check(!MobileRuntimeBudgetPolicy.HasStableFrameTime(
                true, 20f, true, 23f, 1000f / 30f, 0.68f),
            "a GPU bottleneck must block recovery even when CPU is stable");
        Check(!MobileRuntimeBudgetPolicy.HasStableFrameTime(
                true, 23f, true, 20f, 1000f / 30f, 0.68f),
            "a CPU bottleneck must block recovery even when GPU is stable");
    }

    private static void StaleTimingSamplesAreExcludedFromAdaptiveDecisions()
    {
        Check(MobileRuntimeBudgetPolicy.HasFreshSamples(true, 10f, 7.5f, 2.5f),
            "a sample exactly on the maximum-age boundary remains fresh");
        Check(!MobileRuntimeBudgetPolicy.HasFreshSamples(true, 10.001f, 7.5f, 2.5f),
            "a sample older than the maximum-age boundary must be excluded");
        Check(!MobileRuntimeBudgetPolicy.HasFreshSamples(false, 10f, 9.9f, 2.5f),
            "a sample source below the minimum count must remain unavailable");
        Check(!MobileRuntimeBudgetPolicy.HasFreshSamples(true, 9f, 9.5f, 2.5f),
            "clock rewind must not turn a future timestamp into valid evidence");
        Check(!MobileRuntimeBudgetPolicy.HasFreshSamples(true, float.NaN, 9f, 2.5f),
            "a non-finite current time must fail closed");
        Check(!MobileRuntimeBudgetPolicy.HasFreshSamples(true, 10f, 9f, float.PositiveInfinity),
            "an unbounded freshness interval must fail closed");
        Check(MobileRuntimeBudgetPolicy.SampleAgeSeconds(10f, 8.5f) == 1.5f,
            "sample age must be measured from the latest received frame");
        Check(MobileRuntimeBudgetPolicy.SampleAgeSeconds(9f, 9.5f) < 0f,
            "sample age must report unavailable after clock rewind");
    }

    private static void ARecoveredTimingProviderStartsAnewPercentileWindow()
    {
        Check(MobileRuntimeBudgetPolicy.ShouldResetSampleWindow(true, 10.01f, 7.5f, 2.5f),
            "a stale CPU or GPU window must be discarded when evidence resumes");
        Check(!MobileRuntimeBudgetPolicy.ShouldResetSampleWindow(true, 10f, 7.5f, 2.5f),
            "a continuously fresh sample window must be retained");
        Check(!MobileRuntimeBudgetPolicy.ShouldResetSampleWindow(false, 10f, -1f, 2.5f),
            "an empty ring buffer does not require a reset");
        Check(MobileRuntimeBudgetPolicy.ShouldResetSampleWindow(true, 9f, 9.5f, 2.5f),
            "a monotonic clock rewind must discard the previous sample window");
    }

    private static void MissingOrInvalidEvidenceFailsClosed()
    {
        Check(!MobileRuntimeBudgetPolicy.CanEvaluateBudget(false, false, false),
            "no timing and no thermal evidence must skip evaluation");
        Check(MobileRuntimeBudgetPolicy.CanEvaluateBudget(false, false, true),
            "thermal-only evidence must still be evaluable");
        Check(!MobileRuntimeBudgetPolicy.HasStableFrameTime(
                false, -1f, false, -1f, 1000f / 30f, 0.68f),
            "recovery requires at least one timing source");
        Check(!MobileRuntimeBudgetPolicy.HasStableFrameTime(
                false, -1f, true, float.NaN, 1000f / 30f, 0.68f),
            "invalid GPU timing must fail closed");
        Check(!MobileRuntimeBudgetPolicy.HasStableFrameTime(
                false, -1f, true, 20f, float.PositiveInfinity, 0.68f),
            "invalid frame budget must fail closed");
        Check(!MobileRuntimeBudgetPolicy.HasStableFrameTime(
                true, 20f, false, -1f, 1000f / 30f, float.NaN),
            "invalid recovery threshold must fail closed");
    }

    public static void Main()
    {
        GpuOnlyEvidenceIsSufficient();
        CpuOnlyEvidenceRemainsSupported();
        BothAvailableSourcesMustBeStable();
        MissingOrInvalidEvidenceFailsClosed();
        StaleTimingSamplesAreExcludedFromAdaptiveDecisions();
        ARecoveredTimingProviderStartsAnewPercentileWindow();
        Console.WriteLine("Mobile runtime budget policy tests: PASS (" + assertions +
            " assertions, production C# policy source linked directly).");
    }
}
