import hashlib
import importlib.util
import json
import pathlib
import tempfile
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
MODULE_PATH = ROOT / "Tools/MocapPipeline/mocap_pipeline.py"
SPEC = importlib.util.spec_from_file_location("dead_earth_mocap_pipeline", MODULE_PATH)
MOCAP = importlib.util.module_from_spec(SPEC)
assert SPEC.loader is not None
SPEC.loader.exec_module(MOCAP)


class MocapPipelineContracts(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.root = pathlib.Path(self.temp.name)
        (self.root / "Calibration").mkdir()
        (self.root / "Videos").mkdir()
        (self.root / "Models").mkdir()
        (self.root / "Calibration" / "calibration.toml").write_text(
            "calibration_revision = 1\n", encoding="utf-8"
        )
        self.video_a = self.root / "Videos" / "cam01.mp4"
        self.video_b = self.root / "Videos" / "cam02.mp4"
        self.video_a.write_bytes(b"camera-a-source-video")
        self.video_b.write_bytes(b"camera-b-source-video")
        self.checkpoint = self.root / "Models" / "pose.onnx"
        self.checkpoint.write_bytes(b"pinned-model-weights")
        (self.root / "Config.toml").write_text(
            '[project]\nframe_rate = 60.0\n'
            '[pose]\npose_model = "Body_with_feet"\noverwrite_pose = false\n',
            encoding="utf-8",
        )
        self.manifest = {
            "schema": MOCAP.SCHEMA,
            "subjectId": "ACTOR_01",
            "takeId": "RED_BAY_WALK_0001",
            "frameRate": 60.0,
            "lengthUnit": "meter",
            "coordinates": {
                "upAxis": "Y",
                "forwardAxis": "Z",
                "handedness": "right",
                "lengthUnit": "meter",
            },
            "calibrationDirectory": "Calibration",
            "pose2SimConfig": "Config.toml",
            "cameras": [
                {"cameraId": "CAM_A", "video": "Videos/cam01.mp4"},
                {"cameraId": "CAM_B", "video": "Videos/cam02.mp4"},
            ],
            "estimator": {
                "name": "RTMPose",
                "version": "1.0.0-pinned",
                "checkpoint": "Models/pose.onnx",
                "checkpointSha256": hashlib.sha256(self.checkpoint.read_bytes()).hexdigest(),
                "license": "Apache-2.0",
                "sourceUrl": "https://example.org/audited-model-source",
            },
        }

    def tearDown(self):
        self.temp.cleanup()

    def validate(self, require_verified=True):
        return MOCAP.validate_capture_manifest(
            self.root, self.manifest, require_verified_estimator=require_verified
        )

    def test_two_camera_metric_capture_passes_with_hash_provenance(self):
        result = self.validate()
        self.assertEqual(result["cameraCount"], 2)
        self.assertEqual(result["frameRate"], 60.0)
        self.assertTrue(result["estimator"]["productionCleared"])
        self.assertEqual(
            result["cameras"][0]["videoSha256"],
            hashlib.sha256(self.video_a.read_bytes()).hexdigest(),
        )
        self.assertEqual(result["coordinateConvention"]["lengthUnit"], "meter")

    def test_monocular_input_is_rejected_for_production_3d(self):
        self.manifest["cameras"] = self.manifest["cameras"][:1]
        with self.assertRaisesRegex(MOCAP.MocapValidationError, "At least two"):
            self.validate()

    def test_duplicate_camera_ids_are_rejected(self):
        self.manifest["cameras"][1]["cameraId"] = "CAM_A"
        with self.assertRaisesRegex(MOCAP.MocapValidationError, "Duplicate cameraId"):
            self.validate()

    def test_path_traversal_is_rejected_before_hashing(self):
        self.manifest["cameras"][0]["video"] = "../outside.mp4"
        with self.assertRaisesRegex(MOCAP.MocapValidationError, "escapes"):
            self.validate()

    def test_source_video_checksum_mismatch_is_rejected(self):
        self.manifest["cameras"][0]["videoSha256"] = "0" * 64
        with self.assertRaisesRegex(MOCAP.MocapValidationError, "Video checksum mismatch"):
            self.validate()

    def test_checkpoint_checksum_mismatch_is_rejected(self):
        self.manifest["estimator"]["checkpointSha256"] = "0" * 64
        with self.assertRaisesRegex(MOCAP.MocapValidationError, "SHA-256"):
            self.validate(require_verified=False)

    def test_unknown_or_noncommercial_estimator_license_is_rejected(self):
        for license_id in ("Unknown", "CC-BY-NC-4.0", "PROPRIETARY-UNVERIFIED"):
            with self.subTest(license=license_id):
                self.manifest["estimator"]["license"] = license_id
                with self.assertRaisesRegex(MOCAP.MocapValidationError, "not production-cleared"):
                    self.validate()
        self.manifest["estimator"]["license"] = "Apache-2.0"

    def test_unverified_estimator_can_only_be_preview_labelled(self):
        del self.manifest["estimator"]["checkpoint"]
        del self.manifest["estimator"]["checkpointSha256"]
        result = self.validate(require_verified=False)
        self.assertFalse(result["estimator"]["productionCleared"])
        self.assertTrue(result["estimator"]["reasons"])

    def test_overwrite_pose_is_forbidden(self):
        (self.root / "Config.toml").write_text(
            '[project]\nframe_rate = 60.0\n'
            '[pose]\npose_model = "Body_with_feet"\noverwrite_pose = true\n',
            encoding="utf-8",
        )
        with self.assertRaisesRegex(MOCAP.MocapValidationError, "overwrite_pose=true"):
            self.validate()

    def test_capture_coordinate_units_must_be_explicit_meters(self):
        self.manifest["lengthUnit"] = "centimeter"
        with self.assertRaisesRegex(MOCAP.MocapValidationError, "lengthUnit"):
            self.validate()

    def test_calibration_directory_must_contain_nonempty_evidence(self):
        (self.root / "Calibration" / "calibration.toml").unlink()
        with self.assertRaisesRegex(MOCAP.MocapValidationError, "Calibration directory"):
            self.validate()

    def test_pose2sim_frame_rate_must_match_capture_manifest(self):
        (self.root / "Config.toml").write_text(
            '[project]\nframe_rate = 30.0\n'
            '[pose]\npose_model = "Body_with_feet"\noverwrite_pose = false\n',
            encoding="utf-8",
        )
        with self.assertRaisesRegex(MOCAP.MocapValidationError, "frameRate conflicts"):
            self.validate()

    def test_report_writer_fails_closed_instead_of_overwriting(self):
        report = self.root / "DEAD_EARTH_MOCAP" / "provenance_report.json"
        report.parent.mkdir()
        report.write_text('{"existing":true}\n', encoding="utf-8")
        with self.assertRaisesRegex(MOCAP.MocapValidationError, "Refusing to overwrite"):
            MOCAP._write_json_new(report, {"new": True})
        self.assertEqual(json.loads(report.read_text(encoding="utf-8")), {"existing": True})


if __name__ == "__main__":
    unittest.main()
