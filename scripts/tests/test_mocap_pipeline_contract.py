import hashlib
import importlib.util
import json
import pathlib
import tempfile
import unittest
from unittest import mock
import sys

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
                "sourceUrl": "https://github.com/open-mmlab/mmpose",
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


    def test_pose2sim_version_is_probed_in_the_external_python_environment(self):
        completed = mock.Mock(returncode=0, stdout="3.2.1\\n", stderr="")
        with mock.patch.object(MOCAP.subprocess, "run", return_value=completed) as run:
            version = MOCAP.probe_pose2sim_version(pathlib.Path(sys.executable))
        self.assertEqual(version, "3.2.1")
        command = run.call_args.args[0]
        self.assertEqual(command[0], str(pathlib.Path(sys.executable).resolve()))
        self.assertIn("importlib.metadata.version('pose2sim')", command[2])

    def test_external_pose2sim_version_probe_fails_to_unknown(self):
        completed = mock.Mock(returncode=1, stdout="", stderr="package not found")
        with mock.patch.object(MOCAP.subprocess, "run", return_value=completed):
            self.assertEqual(
                MOCAP.probe_pose2sim_version(pathlib.Path(sys.executable)),
                "unknown",
            )

    def test_bvh_validator_checks_exact_frame_channel_sample_cardinality(self):
        bvh = self.root / "sample.bvh"
        bvh.write_text(
            "HIERARCHY\nROOT Hips\n{\n OFFSET 0 0 0\n CHANNELS 6 Xposition Yposition Zposition Zrotation Xrotation Yrotation\n"
            " JOINT LeftFoot\n {\n  OFFSET 0 -1 0\n  CHANNELS 3 Zrotation Xrotation Yrotation\n }\n"
            " JOINT RightFoot\n {\n  OFFSET 0 -1 0\n  CHANNELS 3 Zrotation Xrotation Yrotation\n }\n}\n"
            "MOTION\nFrames: 2\nFrame Time: 0.0166667\n"
            "0 0 0 0 0 0 0 0 0 0 0 0\n"
            "0 0 0 1 0 0 0 0 0 0 0 0\n",
            encoding="utf-8",
        )
        result = MOCAP.validate_bvh(bvh)
        self.assertEqual(result["frameCount"], 2)
        self.assertEqual(result["jointCount"], 3)
        self.assertEqual(result["channelCount"], 12)
        self.assertAlmostEqual(result["frameRateHz"], 60.0, delta=0.01)

    def test_bvh_validator_rejects_truncated_frame_data(self):
        bvh = self.root / "truncated.bvh"
        bvh.write_text(
            "HIERARCHY\nROOT Hips\n{\n CHANNELS 1 Xposition\n"
            " JOINT LeftFoot\n {\n CHANNELS 1 Xrotation\n }\n"
            " JOINT RightFoot\n {\n CHANNELS 1 Xrotation\n }\n}\n"
            "MOTION\nFrames: 2\nFrame Time: 0.0333333\n0 0 0\n",
            encoding="utf-8",
        )
        with self.assertRaisesRegex(MOCAP.MocapValidationError, "sample count mismatch"):
            MOCAP.validate_bvh(bvh)

    def test_bvh_validator_rejects_nonfinite_motion_values(self):
        bvh = self.root / "nonfinite.bvh"
        bvh.write_text(
            "HIERARCHY\nROOT Hips\n{\n CHANNELS 1 Xposition\n"
            " JOINT LeftFoot\n {\n CHANNELS 1 Xrotation\n }\n"
            " JOINT RightFoot\n {\n CHANNELS 1 Xrotation\n }\n}\n"
            "MOTION\nFrames: 2\nFrame Time: 0.0333333\n0 0 0\nNaN 0 0\n",
            encoding="utf-8",
        )
        with self.assertRaisesRegex(MOCAP.MocapValidationError, "NaN"):
            MOCAP.validate_bvh(bvh)

    def test_unknown_estimator_license_is_not_production_cleared_even_in_preview(self):
        self.manifest["estimator"]["license"] = "CUSTOM-RESEARCH-ONLY"
        result = self.validate(require_verified=False)
        self.assertFalse(result["estimator"]["productionCleared"])
        self.assertTrue(any("allowlist" in reason for reason in result["estimator"]["reasons"]))

    def test_bvh_export_rejects_unsafe_output_before_invoking_external_python(self):
        model = self.root / "Models" / "subject.osim"
        motion = self.root / "Models" / "subject.mot"
        model.write_text("model", encoding="utf-8")
        motion.write_text("motion", encoding="utf-8")
        with self.assertRaisesRegex(MOCAP.MocapValidationError, "safe relative"):
            MOCAP.export_opensim_bvh(
                self.root, pathlib.Path(sys.executable),
                "Models/subject.osim", "Models/subject.mot", "../outside.bvh"
            )

if __name__ == "__main__":
    unittest.main()
