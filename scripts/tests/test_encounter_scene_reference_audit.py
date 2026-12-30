import unittest
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts"))

from audit_encounter_scene_references import (  # noqa: E402
    GENERATED_ASSETS, GUID_PATTERN, BUILTIN_GUIDS, PACKAGE_CACHE, package_cache_identity
)


class EncounterSceneReferenceAuditTests(unittest.TestCase):
    def test_guid_parser_finds_serialized_scene_references(self):
        text = "m_Script: {fileID: 11500000, guid: 0123456789abcdef0123456789abcdef, type: 3}"
        self.assertEqual(
            GUID_PATTERN.findall(text),
            ["0123456789abcdef0123456789abcdef"],
        )

    def test_only_documented_unity_builtin_guids_are_exempt(self):
        self.assertIn("0" * 32, BUILTIN_GUIDS)
        self.assertIn("0000000000000000e000000000000000", BUILTIN_GUIDS)
        self.assertIn("0000000000000000f000000000000000", BUILTIN_GUIDS)
        self.assertEqual(len(BUILTIN_GUIDS), 3)

    def test_only_eight_preview_materials_are_allowed_as_new_dependency_assets(self):
        self.assertEqual(len(GENERATED_ASSETS), 8)
        self.assertIn(
            "Assets/GameArt/CC0ShooterLibrary/MapPreviewMaterials/Blockout_Ground.mat",
            GENERATED_ASSETS,
        )
        self.assertNotIn(
            "Assets/Resources/Models/UnexpectedRuntimeModel.bytes",
            GENERATED_ASSETS,
        )

    def test_package_cache_reference_requires_the_package_locked_version(self):
        exact = PACKAGE_CACHE / "com.unity.render-pipelines.universal@17.7.0/Runtime/Test.asset.meta"
        wrong_version = PACKAGE_CACHE / "com.unity.render-pipelines.universal@17.6.0/Runtime/Test.asset.meta"
        dependencies = {
            "com.unity.render-pipelines.universal": {"version": "17.7.0"}
        }
        self.assertTrue(package_cache_identity(exact, dependencies))
        self.assertFalse(package_cache_identity(wrong_version, dependencies))
        self.assertFalse(package_cache_identity(
            PACKAGE_CACHE / "com.unity.unknown@1.0/Runtime/Test.asset.meta", dependencies
        ))


if __name__ == "__main__":
    unittest.main()
