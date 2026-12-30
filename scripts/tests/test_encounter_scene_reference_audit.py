import tempfile
import unittest
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts"))

from audit_encounter_scene_references import GUID_PATTERN, BUILTIN_GUIDS  # noqa: E402


class EncounterSceneReferenceAuditTests(unittest.TestCase):
    def test_guid_parser_finds_serialized_scene_references(self):
        text = "m_Script: {fileID: 11500000, guid: 0123456789abcdef0123456789abcdef, type: 3}"
        self.assertEqual(
            GUID_PATTERN.findall(text),
            ["0123456789abcdef0123456789abcdef"],
        )

    def test_only_documented_unity_builtin_guids_are_exempt(self):
        self.assertIn("0000000000000000e000000000000000", BUILTIN_GUIDS)
        self.assertIn("0000000000000000f000000000000000", BUILTIN_GUIDS)
        self.assertEqual(len(BUILTIN_GUIDS), 2)


if __name__ == "__main__":
    unittest.main()
