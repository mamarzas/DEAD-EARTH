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
        Console.WriteLine("Mobile runtime budget policy tests: PASS (" + assertions +
            " assertions, production C# policy source linked directly).");
    }
}
