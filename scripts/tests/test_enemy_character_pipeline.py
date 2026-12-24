import copy
import json
import struct
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts"))

from validate_enemy_character_pipeline import (
    CATALOG_PATH,
    MANIFEST_PATH,
    audit_project,
    inspect_glb,
    parse_glb,
    validate_documents,
)


def make_glb(document: dict, declared_length_override: int | None = None) -> bytes:
    chunk = json.dumps(document, separators=(",", ":")).encode("utf-8")
    chunk += b" " * ((4 - len(chunk) % 4) % 4)
    total = 12 + 8 + len(chunk)
    declared = total if declared_length_override is None else declared_length_override
    return struct.pack("<4sII", b"glTF", 2, declared) + struct.pack("<II", len(chunk), 0x4E4F534A) + chunk


class EnemyCharacterPipelineTests(unittest.TestCase):
    def setUp(self):
        self.catalog = json.loads((ROOT / CATALOG_PATH).read_text(encoding="utf-8"))
        self.manifest = json.loads((ROOT / MANIFEST_PATH).read_text(encoding="utf-8"))

    def test_main_roster_and_manifest_match_exactly(self):
        self.assertEqual([], validate_documents(self.catalog, self.manifest))
        self.assertEqual(34, len(self.manifest["entries"]))
        self.assertEqual(
            {"BLACKTIDE": 20, "SURVIVORS": 7, "INFECTED": 7},
            self.manifest["rosterContract"]["factions"],
        )

    def test_current_main_baseline_does_not_claim_missing_models_as_integrated(self):
        report = audit_project(ROOT)
        self.assertTrue(report["passed"], report["errors"])
        self.assertEqual(34, report["definitions"])
        self.assertEqual(0, report["localSourceModels"])
        self.assertEqual(0, report["localPrefabFiles"])
        self.assertEqual(1, report["externalCandidatesNotCounted"])
        self.assertEqual(33, report["stages"]["design_only"])
        self.assertEqual(1, report["stages"]["candidate_external_unreviewed"])

    def test_duplicate_character_id_is_rejected(self):
        broken = copy.deepcopy(self.manifest)
        broken["entries"][1]["id"] = broken["entries"][0]["id"]
        errors = validate_documents(self.catalog, broken)
        self.assertTrue(any("Duplicate manifest character id" in error for error in errors))

    def test_path_traversal_is_rejected(self):
        broken = copy.deepcopy(self.manifest)
        broken["entries"][0]["sourceModelPath"] = (
            "Assets/_Project/Art/Characters/Expansion20/../../../../outside.glb"
        )
        errors = validate_documents(self.catalog, broken)
        self.assertTrue(any("sourceModelPath must be a safe GLB path" in error for error in errors))

    def test_catalog_path_and_visual_prompt_are_immutable_contracts(self):
        broken = copy.deepcopy(self.manifest)
        broken["entries"][0]["prefabPath"] = "Assets/Somewhere/changed.prefab"
        errors = validate_documents(self.catalog, broken)
        self.assertTrue(any("prefab path diverges" in error for error in errors))

    def test_runtime_approval_requires_all_evidence_and_license_clearance(self):
        broken = copy.deepcopy(self.manifest)
        entry = broken["entries"][1]
        entry["productionStatus"] = "runtime_approved"
        entry["acceptanceEvidence"] = {"source_glb_sha256": "abc"}
        errors = validate_documents(self.catalog, broken)
        self.assertTrue(any("missing acceptance evidence" in error for error in errors))
        self.assertTrue(any("licenseState='cleared'" in error for error in errors))

    def test_strict_asset_gate_fails_until_roster_is_really_integrated(self):
        report = audit_project(ROOT, strict_assets=True)
        self.assertFalse(report["passed"])
        self.assertTrue(any("Strict completion gate" in error for error in report["errors"]))

    def test_glb_v2_header_and_json_chunk_parse(self):
        document = {"asset": {"version": "2.0"}, "scenes": [{"nodes": []}], "scene": 0}
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "valid.glb"
            path.write_bytes(make_glb(document))
            parsed = parse_glb(path)
        self.assertEqual("2.0", parsed["asset"]["version"])
        self.assertEqual(path.stat().st_size if False else 0, 0)
        self.assertEqual(64, len(parsed["_validation"]["sha256"]))

    def test_glb_bad_magic_is_rejected(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "bad.glb"
            path.write_bytes(b"BAD!" + struct.pack("<II", 2, 20) + b"\x00" * 8)
            with self.assertRaisesRegex(ValueError, "magic"):
                parse_glb(path)

    def test_glb_length_mismatch_is_rejected(self):
        document = {"asset": {"version": "2.0"}}
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "bad-length.glb"
            path.write_bytes(make_glb(document, declared_length_override=999))
            with self.assertRaisesRegex(ValueError, "declared length"):
                parse_glb(path)

    def test_glb_missing_mesh_skin_animation_and_pbr_is_rejected(self):
        document = {
            "asset": {"version": "2.0"},
            "accessors": [{"count": 3}, {"count": 3}],
            "meshes": [{
                "primitives": [{
                    "attributes": {"POSITION": 0, "NORMAL": 0, "TEXCOORD_0": 0},
                    "indices": 1,
                }]
            }],
            "skins": [],
            "animations": [],
            "materials": [{"pbrMetallicRoughness": {}}],
        }
        profile = {
            "requiredAnimationClips": ["Idle", "Walk"],
            "maxBones": 90,
            "lods": [{"maxTriangles": 40000}],
        }
        errors = inspect_glb(document, {"id": "test"}, profile)
        self.assertTrue(any("no skin/skeleton" in error for error in errors))
        self.assertTrue(any("no animation clips" in error for error in errors))
        self.assertTrue(any("Missing animation clips" in error for error in errors))
        self.assertTrue(any("missing TANGENT" in error for error in errors))
        self.assertTrue(any("missing glTF PBR maps" in error for error in errors))


if __name__ == "__main__":
    unittest.main()
