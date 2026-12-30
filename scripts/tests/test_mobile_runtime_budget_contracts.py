import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


class MobileRuntimeBudgetIntegrationContracts(unittest.TestCase):
    def test_governor_uses_independent_cpu_gpu_and_thermal_availability_policy(self):
        source = (ROOT / "Assets/Scripts/Performance/MobileRuntimeBudgetGovernor.cs").read_text(
            encoding="utf-8"
        )
        self.assertIn("MobileRuntimeBudgetPolicy.CanEvaluateBudget", source)
        self.assertIn("MobileRuntimeBudgetPolicy.HasStableFrameTime", source)
        self.assertNotIn(
            "if (!enoughCpu && thermalStatus == ThermalNotAvailable)",
            source,
            "CPU sample availability must not suppress valid GPU-only timing evidence.",
        )

    def test_governor_uses_a_bounded_freshness_window_for_each_timing_source(self):
        source = (ROOT / "Assets/Scripts/Performance/MobileRuntimeBudgetGovernor.cs").read_text(
            encoding="utf-8"
        )
        self.assertIn("TimingSampleFreshnessSeconds = 2.50f", source)
        self.assertIn("lastCpuSampleAt = Time.unscaledTime", source)
        self.assertIn("lastGpuSampleAt = Time.unscaledTime", source)
        self.assertIn("MobileRuntimeBudgetPolicy.HasFreshSamples", source)
        self.assertIn("cpuSamplesFresh", source)
        self.assertIn("gpuSamplesFresh", source)
        policy = (ROOT / "Assets/Scripts/Performance/MobileRuntimeBudgetPolicy.cs").read_text(
            encoding="utf-8"
        )
        self.assertIn("age >= 0f && age <= maximumAgeSeconds", policy)
        self.assertIn("SampleAgeSeconds", policy)
        self.assertIn("ShouldResetSampleWindow", policy)
        self.assertGreaterEqual(
            source.count("MobileRuntimeBudgetPolicy.ShouldResetSampleWindow("), 2
        )
        self.assertIn("cpuSampleCount = 0", source)
        self.assertIn("gpuSampleCount = 0", source)
        no_evidence = source.index("if (!MobileRuntimeBudgetPolicy.CanEvaluateBudget(")
        reset_pressure = source.index("pressureSince = -1f;", no_evidence)
        reset_recovery = source.index("stableSince = -1f;", reset_pressure)
        early_return = source.index("return;", reset_recovery)
        self.assertLess(no_evidence, reset_pressure)
        self.assertLess(reset_pressure, reset_recovery)
        self.assertLess(reset_recovery, early_return)
        harness = (ROOT / "Tools/MobileRuntimeBudgetPolicyTests/Program.cs").read_text(
            encoding="utf-8"
        )
        self.assertIn("StaleTimingSamplesAreExcludedFromAdaptiveDecisions", harness)

    def test_platform_independent_policy_is_linked_by_the_ci_harness(self):
        project = (
            ROOT / "Tools/MobileRuntimeBudgetPolicyTests/MobileRuntimeBudgetPolicyTests.csproj"
        ).read_text(encoding="utf-8")
        self.assertIn(
            "../../Assets/Scripts/Performance/MobileRuntimeBudgetPolicy.cs", project
        )
        workflow = (ROOT / ".github/workflows/unity-ci.yml").read_text(encoding="utf-8")
        self.assertIn(
            "Tools/MobileRuntimeBudgetPolicyTests/MobileRuntimeBudgetPolicyTests.csproj",
            workflow,
        )


if __name__ == "__main__":
    unittest.main()
