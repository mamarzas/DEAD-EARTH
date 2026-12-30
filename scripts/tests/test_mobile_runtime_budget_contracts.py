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
