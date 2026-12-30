from __future__ import annotations

import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts"))

from audit_character_runtime_admission import (  # noqa: E402
    CharacterAdmissionError,
    parse_custom_glb,
    run_audit,
    validate_runtime_representation_contract,
)


class CharacterRuntimeAdmissionTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.report = run_audit(ROOT, ROOT / "Documentation/Production/CharacterMobileTierAdmission.json")

    def test_six_generated_mobile_pairs_pass_measured_payload_and_animation_gates(self):
        pairs = self.report["mobilePairs"]
        self.assertEqual(6, len(pairs))
        for pair in pairs:
            with self.subTest(model=pair["model"]):
                self.assertGreater(pair["vertexReduction"], 0.35)
                self.assertGreater(pair["byteReduction"], 0.30)
                self.assertEqual(18, pair["animationClips"])
                self.assertEqual(216, pair["animationChannels"])
                self.assertTrue(pair["hierarchyParity"])
                self.assertTrue(pair["animationParity"])

    def test_variants_do_not_inflate_unique_character_family_count(self):
        self.assertEqual(10, self.report["baseFamilyCount"])
        self.assertEqual(10, self.report["fullDetailPayloadCount"])
        self.assertEqual(10, self.report["mobileTierCount"])
        self.assertEqual(10, self.report["runtimeResolvableTierCount"])
        self.assertEqual(6, self.report["newlyAdmittedMobileTierCount"])
        self.assertEqual(0, self.report["newUniqueBaseFamilyCount"])
        self.assertTrue(self.report["not_a_new_base_family"])

    def test_unhydrated_lfs_pointer_is_a_hard_admission_failure(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "model.bytes"
            path.write_text(
                "version https://git-lfs.github.com/spec/v1\n"
                "oid sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\n"
                "size 1024\n",
                encoding="utf-8"
            )
            with self.assertRaises(CharacterAdmissionError):
                parse_custom_glb(path)

    def test_mobile_performance_tier_is_explicitly_selected_by_field_models(self):
        source = (ROOT / "Assets/Scripts/World/FieldModels.cs").read_text(encoding="utf-8")
        self.assertIn("ResolveMobileVariant", source)
        self.assertIn("Application.isMobilePlatform", source)
        self.assertIn("GameSettings.Current.qualityLevel", source)
        self.assertIn("MobileRuntimeBudgetGovernor.PreferMobileCharacterTiers", source)
        self.assertIn('Resources.Load<TextAsset>("Models/" + mobileName)', source)
        self.assertIn("name = ResolveMobileVariant(name)", source)

    def test_mobile_tiers_are_explicitly_classified_as_rigid_transform_animated_not_skinned_humanoids(self):
        manifest = ROOT / "Documentation/Production/CharacterMobileTierAdmission.json"
        import json
        data = json.loads(manifest.read_text(encoding="utf-8"))
        contract = data["runtimeRepresentationContract"]
        self.assertEqual("rigid_hierarchy_transform_animated", contract["classification"])
        self.assertFalse(contract["skinnedMeshRenderer"])
        self.assertFalse(contract["humanoidAvatar"])
        self.assertEqual("not_supported", contract["vertexSkinning"])
        self.assertEqual("UnityEngine.Animation (legacy)", contract["animationComponent"])
        self.assertTrue(all(
            record["runtimeRepresentation"] == "rigid_hierarchy_transform_animated" and
            record["vertexSkinning"] is False and
            record["skinnedMeshRenderer"] is False
            for record in data["mobileTiers"]
        ))
        runtime = validate_runtime_representation_contract(ROOT, data)
        self.assertFalse(runtime["skinnedMeshRenderer"])
        self.assertFalse(runtime["humanoidAvatar"])
        self.assertEqual(["POSITION", "COLOR_0"], runtime["sourceAttributes"])

    def test_pair_audit_does_not_claim_unmeasured_runtime_certification(self):
        self.assertIn("Unity Editor import", " ".join(self.report["limitations"]))
        self.assertIn("Android", " ".join(self.report["limitations"]))


if __name__ == "__main__":
    unittest.main()
