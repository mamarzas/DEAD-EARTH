from __future__ import annotations

import json
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MANIFEST = ROOT / "Documentation/Production/ASSET_INTAKE_29_SKETCHFAB_2026-12-27.json"
VALIDATOR = ROOT / "scripts/validate_asset_promotion_gates.py"
REQUIRED = {
    "provenanceAndLicense", "visualDccReview", "technicalValidation",
    "unityImportAndOptimization", "unityMetadata", "runtimeIntegration",
    "unityAndAndroidValidation",
}

class AssetPromotionGateTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))

    def test_every_external_source_has_seven_documented_gates_and_is_blocked(self):
        self.assertEqual(29, len(self.manifest["assets"]))
        for asset in self.manifest["assets"]:
            with self.subTest(asset=asset["file"]):
                gates = asset["productionGates"]
                self.assertEqual(REQUIRED, set(gates))
                self.assertTrue(asset["promotionBlocked"])
                self.assertTrue(all(g["status"] and g["evidence"] for g in gates.values()))

    def test_no_external_source_is_claimed_unity_imported_or_runtime_ready(self):
        for asset in self.manifest["assets"]:
            gates = asset["productionGates"]
            self.assertEqual("NOT_IMPORTED_IN_UNITY", gates["unityImportAndOptimization"]["status"])
            self.assertEqual("NOT_GENERATED_BY_UNITY", gates["unityMetadata"]["status"])
            self.assertEqual("QUARANTINED_NOT_INTEGRATED", gates["runtimeIntegration"]["status"])
            self.assertEqual("NOT_TESTED", gates["unityAndAndroidValidation"]["status"])

    def test_fail_closed_pointer_and_rights_validator_passes_current_quarantine(self):
        result = subprocess.run(
            [sys.executable, str(VALIDATOR), "--verify-lfs-pointers"],
            cwd=ROOT, text=True, capture_output=True, check=False,
        )
        self.assertEqual(0, result.returncode, result.stdout + result.stderr)
        self.assertIn("PASS: 29 unique package records", result.stdout)
        self.assertIn("remain blocked from runtime", result.stdout)

if __name__ == "__main__":
    unittest.main()
