#!/usr/bin/env python3
"""Offline, provenance-first MoCap orchestration for DEAD-EARTH.

This tool does not run inside Unity and never writes to Assets/ or a runtime
scene. It audits one calibrated multi-camera take and, on explicit request,
invokes a separately installed Pose2Sim Python environment.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
import os
import re
import subprocess
import sys
import tempfile
import tomllib
from urllib.parse import urlparse
from datetime import datetime, timezone
from pathlib import Path
from typing import Any

SCHEMA = "dead-earth.mocap.capture.v1"
POSE2SIM_UPSTREAM = "https://github.com/perfanalytics/pose2sim"
POSE2SIM_PINNED_COMMIT = "a2c5c32cdf20d72d27193bfa321483848e99263a"
ID_PATTERN = re.compile(r"^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$")
COMMERCIAL_MODEL_LICENSE_ALLOWLIST = {"MIT", "APACHE-2.0", "BSD-2-CLAUSE", "BSD-3-CLAUSE", "ISC", "CC0-1.0", "CC-BY-4.0", "CC-BY-3.0"}
PIPELINE_RUNNER = r"""
import sys
from Pose2Sim.Pose2Sim import Pose2SimPipeline
config_path = sys.argv[1]
skip_calibration = sys.argv[2] == "1"
skip_kinematics = sys.argv[3] == "1"
pipeline = Pose2SimPipeline(config_path)
pipeline.runAll(
    do_calibration=not skip_calibration,
    do_poseEstimation=True,
    do_synchronization=True,
    do_personAssociation=True,
    do_triangulation=True,
    do_filtering=True,
    do_markerAugmentation=True,
    do_kinematics=not skip_kinematics,
)
"""


class MocapValidationError(ValueError):
    """Raised when an input take is incomplete, unsafe or unverifiable."""


def _safe_id(value: Any, label: str) -> str:
    if not isinstance(value, str) or not ID_PATTERN.fullmatch(value):
        raise MocapValidationError(
            f"{label} must match {ID_PATTERN.pattern}; path fragments are not accepted."
        )
    return value


def _relative_file(root: Path, value: Any, label: str) -> Path:
    if not isinstance(value, str) or not value.strip():
        raise MocapValidationError(f"{label} must be a non-empty relative path.")
    candidate = Path(value)
    if candidate.is_absolute():
        raise MocapValidationError(f"{label} must be relative to the take directory.")
    resolved_root = root.resolve()
    resolved = (root / candidate).resolve()
    if resolved != resolved_root and resolved_root not in resolved.parents:
        raise MocapValidationError(f"{label} escapes the take directory.")
    if not resolved.is_file():
        raise MocapValidationError(f"{label} does not exist: {value}")
    if resolved.stat().st_size <= 0:
        raise MocapValidationError(f"{label} is empty: {value}")
    return resolved


def sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def _load_json(path: Path) -> dict[str, Any]:
    try:
        value = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as error:
        raise MocapValidationError(f"Cannot read capture manifest {path}: {error}") from error
    if not isinstance(value, dict):
        raise MocapValidationError("Capture manifest root must be a JSON object.")
    return value


def _load_config(path: Path) -> dict[str, Any]:
    try:
        with path.open("rb") as stream:
            value = tomllib.load(stream)
    except (OSError, tomllib.TOMLDecodeError) as error:
        raise MocapValidationError(f"Cannot parse Pose2Sim Config.toml: {error}") from error
    if not isinstance(value, dict):
        raise MocapValidationError("Pose2Sim Config.toml must contain a TOML table.")
    return value


def _verify_estimator(estimator: Any, root: Path, required: bool) -> dict[str, Any]:
    if not isinstance(estimator, dict):
        estimator = {}
    name = str(estimator.get("name", "")).strip()
    version = str(estimator.get("version", "")).strip()
    license_id = str(estimator.get("license", "")).strip()
    source_url = str(estimator.get("sourceUrl", "")).strip()
    checkpoint_value = estimator.get("checkpoint")
    expected_hash = str(estimator.get("checkpointSha256", "")).lower().strip()

    verified = bool(name and version and license_id and source_url and checkpoint_value and expected_hash)
    checkpoint = None
    actual_hash = None
    reasons: list[str] = []
    if not verified:
        reasons.append("Estimator name/version, model source, license, local checkpoint and SHA-256 are required.")
    else:
        checkpoint = _relative_file(root, checkpoint_value, "estimator.checkpoint")
        actual_hash = sha256_file(checkpoint)
        if not re.fullmatch(r"[0-9a-f]{64}", expected_hash) or actual_hash != expected_hash:
            raise MocapValidationError(
                "Estimator checkpoint SHA-256 does not match the capture manifest; "
                "preview mode cannot bypass a corrupted or tampered model file."
            )
        normalized_license = license_id.upper().replace("_", "-")
        if normalized_license not in COMMERCIAL_MODEL_LICENSE_ALLOWLIST:
            reasons.append(f"Estimator license is not on the reviewed commercial-use allowlist: {license_id}.")
            verified = False
        parsed_source = urlparse(source_url)
        if parsed_source.scheme != "https" or not parsed_source.netloc:
            reasons.append("Estimator sourceUrl must be an auditable HTTPS URL.")
            verified = False
        elif parsed_source.hostname in {"example.com", "example.org", "localhost"}:
            reasons.append("Estimator sourceUrl is a placeholder or local address.")
            verified = False
    if required and not verified:
        raise MocapValidationError("Estimator provenance is not production-cleared: " + " ".join(reasons))
    return {
        "name": name or None,
        "version": version or None,
        "license": license_id or None,
        "sourceUrl": source_url or None,
        "checkpoint": str(checkpoint.relative_to(root)) if checkpoint else None,
        "checkpointSha256Expected": expected_hash or None,
        "checkpointSha256Actual": actual_hash,
        "productionCleared": verified,
        "reasons": reasons,
    }


def validate_capture_manifest(
    take_root: Path,
    manifest: dict[str, Any],
    require_verified_estimator: bool = True,
) -> dict[str, Any]:
    root = take_root.resolve()
    if manifest.get("schema") != SCHEMA:
        raise MocapValidationError(f"schema must be exactly {SCHEMA}.")
    subject_id = _safe_id(manifest.get("subjectId"), "subjectId")
    take_id = _safe_id(manifest.get("takeId"), "takeId")

    frame_rate = manifest.get("frameRate")
    if not isinstance(frame_rate, (int, float)) or isinstance(frame_rate, bool) or not (1.0 <= frame_rate <= 240.0):
        raise MocapValidationError("frameRate must be a numeric value in [1, 240] Hz.")
    scale = manifest.get("lengthUnit")
    if scale != "meter":
        raise MocapValidationError("lengthUnit must be 'meter'; implicit centimetre/millimetre conversion is prohibited.")

    coordinates = manifest.get("coordinates")
    if not isinstance(coordinates, dict):
        raise MocapValidationError("coordinates object is required.")
    expected_axes = {
        "upAxis": "Y",
        "forwardAxis": "Z",
        "handedness": "right",
        "lengthUnit": "meter",
    }
    for key, expected in expected_axes.items():
        if coordinates.get(key) != expected:
            raise MocapValidationError(f"coordinates.{key} must be {expected!r}; convert explicitly before import.")

    cameras = manifest.get("cameras")
    if not isinstance(cameras, list) or len(cameras) < 2:
        raise MocapValidationError("At least two calibrated cameras are mandatory for production 3D capture.")
    camera_ids: set[str] = set()
    audited_cameras: list[dict[str, Any]] = []
    for index, camera in enumerate(cameras):
        if not isinstance(camera, dict):
            raise MocapValidationError(f"cameras[{index}] must be an object.")
        camera_id = _safe_id(camera.get("cameraId"), f"cameras[{index}].cameraId")
        if camera_id in camera_ids:
            raise MocapValidationError(f"Duplicate cameraId: {camera_id}")
        camera_ids.add(camera_id)
        video = _relative_file(root, camera.get("video"), f"cameras[{index}].video")
        video_hash = sha256_file(video)
        supplied_hash = str(camera.get("videoSha256", "")).lower().strip()
        if supplied_hash and supplied_hash != video_hash:
            raise MocapValidationError(f"Video checksum mismatch for camera {camera_id}.")
        audited_cameras.append({
            "cameraId": camera_id,
            "video": str(video.relative_to(root)),
            "videoBytes": video.stat().st_size,
            "videoSha256": video_hash,
        })

    calibration_dir_value = manifest.get("calibrationDirectory")
    if not isinstance(calibration_dir_value, str) or not calibration_dir_value.strip():
        raise MocapValidationError("calibrationDirectory is required.")
    calibration_dir = (root / calibration_dir_value).resolve()
    if calibration_dir != root and root not in calibration_dir.parents:
        raise MocapValidationError("calibrationDirectory escapes the take directory.")
    if not calibration_dir.is_dir() or not any(p.is_file() and p.stat().st_size > 0 for p in calibration_dir.rglob("*")):
        raise MocapValidationError("Calibration directory is absent or contains no non-empty calibration files.")

    config_value = manifest.get("pose2SimConfig", "Config.toml")
    config_path = _relative_file(root, config_value, "pose2SimConfig")
    config = _load_config(config_path)
    project = config.get("project", {})
    pose = config.get("pose", {})
    if not isinstance(project, dict) or not isinstance(pose, dict):
        raise MocapValidationError("Config.toml must contain [project] and [pose] tables.")
    if bool(pose.get("overwrite_pose", False)):
        raise MocapValidationError("Pose2Sim pose.overwrite_pose=true is forbidden for immutable source capture; use a new take output directory.")
    configured_rate = project.get("frame_rate", "auto")
    if isinstance(configured_rate, (int, float)) and abs(float(configured_rate) - float(frame_rate)) > 0.02:
        raise MocapValidationError("Capture manifest frameRate conflicts with Config.toml project.frame_rate.")

    estimator = _verify_estimator(
        manifest.get("estimator"), root, require_verified_estimator
    )
    return {
        "schema": SCHEMA,
        "subjectId": subject_id,
        "takeId": take_id,
        "frameRate": float(frame_rate),
        "cameraCount": len(audited_cameras),
        "cameras": audited_cameras,
        "calibrationDirectory": str(calibration_dir.relative_to(root)),
        "pose2SimConfig": str(config_path.relative_to(root)),
        "pose2SimConfigSha256": sha256_file(config_path),
        "poseModelNameFromConfig": pose.get("pose_model"),
        "estimator": estimator,
        "coordinateConvention": expected_axes,
    }


def validate_bvh(path: Path) -> dict[str, Any]:
    """Validate BVH hierarchy, frame timing, channel counts and finite motion samples."""
    try:
        text = path.read_text(encoding="utf-8-sig")
    except (OSError, UnicodeDecodeError) as error:
        raise MocapValidationError(f"Cannot read exported BVH: {error}") from error
    lines = [line.strip() for line in text.splitlines()]
    try:
        hierarchy_index = lines.index("HIERARCHY")
        motion_index = lines.index("MOTION")
    except ValueError as error:
        raise MocapValidationError("BVH must contain HIERARCHY and MOTION sections.") from error
    hierarchy_lines = lines[hierarchy_index + 1:motion_index]
    if hierarchy_index >= motion_index or not any(line.startswith("ROOT ") for line in hierarchy_lines):
        raise MocapValidationError("BVH hierarchy is malformed or has no ROOT joint.")
    joint_count = sum(line.startswith("JOINT ") for line in hierarchy_lines)
    channel_count = 0
    for line in hierarchy_lines:
        if line.startswith("CHANNELS "):
            parts = line.split()
            if len(parts) < 2:
                raise MocapValidationError("BVH contains a malformed CHANNELS declaration.")
            try:
                declared = int(parts[1])
            except ValueError as error:
                raise MocapValidationError("BVH channel count is not an integer.") from error
            if declared < 0 or len(parts) != declared + 2:
                raise MocapValidationError("BVH CHANNELS declaration count does not match its channel names.")
            channel_count += declared
    if joint_count < 2 or channel_count <= 0:
        raise MocapValidationError("BVH needs at least two child joints and one motion channel.")
    motion_lines = lines[motion_index + 1:]
    if len(motion_lines) < 3 or not motion_lines[0].startswith("Frames:") or not motion_lines[1].startswith("Frame Time:"):
        raise MocapValidationError("BVH MOTION header must declare Frames and Frame Time.")
    try:
        frame_count = int(motion_lines[0].split(":", 1)[1].strip())
        frame_time = float(motion_lines[1].split(":", 1)[1].strip())
    except (ValueError, IndexError) as error:
        raise MocapValidationError("BVH frame count/time metadata is malformed.") from error
    if frame_count < 2 or not (frame_time > 0.0) or not math.isfinite(frame_time):
        raise MocapValidationError("BVH frame count must be >=2 and Frame Time must be finite and positive.")
    values: list[float] = []
    for line in motion_lines[2:]:
        for token in line.split():
            try:
                value = float(token)
            except ValueError as error:
                raise MocapValidationError(f"BVH motion sample is not numeric: {token}") from error
            if not math.isfinite(value):
                raise MocapValidationError("BVH contains NaN or infinite motion samples.")
            values.append(value)
    expected_values = frame_count * channel_count
    if len(values) != expected_values:
        raise MocapValidationError(
            f"BVH sample count mismatch: expected {expected_values}, found {len(values)}."
        )
    return {
        "path": str(path),
        "bytes": path.stat().st_size,
        "frameCount": frame_count,
        "frameTimeSeconds": frame_time,
        "frameRateHz": 1.0 / frame_time,
        "jointCount": joint_count + 1,
        "channelCount": channel_count,
        "sampleValueCount": len(values),
        "sha256": sha256_file(path),
    }


def export_opensim_bvh(
    take_root: Path,
    python_executable: Path,
    model_value: str,
    motion_value: str,
    output_value: str,
) -> dict[str, Any]:
    root = take_root.resolve()
    model_path = _relative_file(root, model_value, "OpenSim model")
    motion_path = _relative_file(root, motion_value, "OpenSim motion")
    if model_path.suffix.lower() != ".osim" or motion_path.suffix.lower() not in {".mot", ".sto"}:
        raise MocapValidationError("OpenSim export requires a .osim model and a .mot or .sto motion file.")
    output_relative = Path(output_value)
    if output_relative.is_absolute() or ".." in output_relative.parts or output_relative.suffix.lower() != ".bvh":
        raise MocapValidationError("BVH output must be a safe relative .bvh path within the take directory.")
    if not output_relative.as_posix().startswith("DEAD_EARTH_MOCAP/RetargetSource/"):
        raise MocapValidationError("BVH output must be under DEAD_EARTH_MOCAP/RetargetSource/.")
    output_path = (root / output_relative).resolve()
    if root not in output_path.parents:
        raise MocapValidationError("BVH output escapes the take directory.")
    if output_path.exists():
        raise MocapValidationError(f"Refusing to overwrite an existing BVH: {output_relative}")
    python = python_executable.resolve()
    if not python.is_file():
        raise MocapValidationError(f"Pose2Sim Python executable does not exist: {python}")
    runner = (
        "import sys; from Pose2Sim.Utilities.osim_to_bvh import export_to_bvh; "
        "export_to_bvh(model_path=sys.argv[1], motion_path=sys.argv[2], output_path=sys.argv[3])"
    )
    output_path.parent.mkdir(parents=True, exist_ok=True)
    completed = subprocess.run(
        [str(python), "-c", runner, str(model_path), str(motion_path), str(output_path)],
        cwd=root,
        check=False,
        text=True,
        stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT,
    )
    (output_path.parent / "opensim_to_bvh.log").write_text(completed.stdout, encoding="utf-8")
    if completed.returncode != 0:
        raise MocapValidationError(
            f"Pose2Sim OpenSim-to-BVH exporter exited with code {completed.returncode}; "
            "inspect DEAD_EARTH_MOCAP/RetargetSource/opensim_to_bvh.log."
        )
    return validate_bvh(output_path)


def _write_json_new(path: Path, data: dict[str, Any]) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    if path.exists():
        raise MocapValidationError(f"Refusing to overwrite an existing report: {path}")
    content = json.dumps(data, ensure_ascii=False, indent=2, sort_keys=True) + "\n"
    with tempfile.NamedTemporaryFile(
        "w", encoding="utf-8", dir=path.parent, delete=False, newline="\n"
    ) as stream:
        temporary = Path(stream.name)
        stream.write(content)
        stream.flush()
        os.fsync(stream.fileno())
    temporary.replace(path)


def _discover_outputs(root: Path, report_directory: Path) -> list[dict[str, Any]]:
    extensions = {".bvh", ".trc", ".mot", ".sto", ".c3d"}
    outputs: list[dict[str, Any]] = []
    for path in sorted(root.rglob("*")):
        if not path.is_file() or path.suffix.lower() not in extensions:
            continue
        try:
            path.relative_to(report_directory)
            continue
        except ValueError:
            pass
        outputs.append({
            "path": str(path.relative_to(root)),
            "bytes": path.stat().st_size,
            "sha256": sha256_file(path),
        })
    return outputs


def probe_pose2sim_version(python_executable: Path) -> str:
    """Read the package version from the exact external interpreter that ran Pose2Sim."""
    probe = subprocess.run(
        [
            str(python_executable.resolve()),
            "-c",
            "import importlib.metadata; print(importlib.metadata.version('pose2sim'))",
        ],
        check=False,
        text=True,
        stdout=subprocess.PIPE,
        stderr=subprocess.DEVNULL,
    )
    if probe.returncode != 0:
        return "unknown"
    version = probe.stdout.strip().splitlines()
    return version[-1] if version else "unknown"


def run_pose2sim(
    take_root: Path,
    audited: dict[str, Any],
    python_executable: Path,
    skip_calibration: bool,
    skip_kinematics: bool,
) -> dict[str, Any]:
    root = take_root.resolve()
    python = python_executable.resolve()
    if not python.is_file():
        raise MocapValidationError(f"Pose2Sim Python executable does not exist: {python}")
    config_path = root / audited["pose2SimConfig"]
    output_dir = root / "DEAD_EARTH_MOCAP"
    output_dir.mkdir(parents=True, exist_ok=False)
    before_hashes = {camera["video"]: camera["videoSha256"] for camera in audited["cameras"]}
    command = [
        str(python), "-c", PIPELINE_RUNNER, str(config_path),
        "1" if skip_calibration else "0",
        "1" if skip_kinematics else "0",
    ]
    completed = subprocess.run(
        command,
        cwd=root,
        check=False,
        text=True,
        stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT,
    )
    log_path = output_dir / "pose2sim.log"
    log_path.write_text(completed.stdout, encoding="utf-8")
    if completed.returncode != 0:
        raise MocapValidationError(
            f"Pose2Sim exited with code {completed.returncode}; inspect {log_path.relative_to(root)}."
        )

    for relative_path, expected_hash in before_hashes.items():
        current_hash = sha256_file(root / relative_path)
        if current_hash != expected_hash:
            raise MocapValidationError(f"Source video changed during Pose2Sim processing: {relative_path}")

    pose2sim_version = probe_pose2sim_version(python)
    outputs = _discover_outputs(root, output_dir)
    return {
        "pose2SimVersion": pose2sim_version,
        "pose2SimUpstream": POSE2SIM_UPSTREAM,
        "pose2SimPinnedReferenceAudited": POSE2SIM_PINNED_COMMIT,
        "command": command[:2] + ["<pipeline arguments redacted from provenance>"],
        "exitCode": completed.returncode,
        "skipCalibration": skip_calibration,
        "skipKinematics": skip_kinematics,
        "log": str(log_path.relative_to(root)),
        "outputs": outputs,
    }


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--take", required=True, type=Path, help="Take directory containing capture_manifest.json and Config.toml.")
    parser.add_argument("--pose2sim-python", type=Path, default=Path(sys.executable), help="Python executable in a separate Pose2Sim environment.")
    parser.add_argument("--run", action="store_true", help="Run Pose2Sim after successful provenance and calibration preflight.")
    parser.add_argument("--allow-unverified-estimator", action="store_true", help="Allow a non-production preview only; result is labelled NOT_PRODUCTION_CLEARED.")
    parser.add_argument("--skip-calibration", action="store_true", help="Use an already calibrated camera setup; calibration files remain mandatory.")
    parser.add_argument("--skip-kinematics", action="store_true", help="Skip OpenSim inverse kinematics; no BVH export is implied.")
    parser.add_argument("--opensim-model", help="Relative .osim model path for explicit BVH export.")
    parser.add_argument("--opensim-motion", help="Relative .mot/.sto motion path for explicit BVH export.")
    parser.add_argument("--export-bvh", help="Output path under DEAD_EARTH_MOCAP/RetargetSource/ for validated BVH export.")
    args = parser.parse_args(argv)

    try:
        take_root = args.take.resolve()
        manifest_path = take_root / "capture_manifest.json"
        manifest = _load_json(manifest_path)
        audited = validate_capture_manifest(
            take_root, manifest,
            require_verified_estimator=not args.allow_unverified_estimator,
        )
        report: dict[str, Any] = {
            "createdUtc": datetime.now(timezone.utc).isoformat(),
            "tool": "DEAD-EARTH Offline MoCap Pipeline",
            "productionStatus": "PRODUCTION_CLEARED_INPUTS" if audited["estimator"]["productionCleared"] else "NOT_PRODUCTION_CLEARED",
            "inputAudit": audited,
            "execution": None,
        }
        export_values = (args.opensim_model, args.opensim_motion, args.export_bvh)
        if any(export_values) and not all(export_values):
            raise MocapValidationError(
                "--opensim-model, --opensim-motion and --export-bvh must be supplied together."
            )
        report_dir = take_root / "DEAD_EARTH_MOCAP"
        if args.export_bvh and not args.run and report_dir.exists():
            raise MocapValidationError(
                "Refusing to reuse an existing DEAD_EARTH_MOCAP directory; use a new processing take."
            )
        if args.run:
            report["execution"] = run_pose2sim(
                take_root, audited, args.pose2sim_python,
                args.skip_calibration, args.skip_kinematics,
            )
        if args.export_bvh:
            report["bvhExport"] = export_opensim_bvh(
                take_root, args.pose2sim_python,
                args.opensim_model, args.opensim_motion, args.export_bvh,
            )
        report_path = report_dir / "provenance_report.json"
        _write_json_new(report_path, report)
        print(json.dumps({
            "status": report["productionStatus"],
            "cameraCount": audited["cameraCount"],
            "report": str(report_path),
            "executed": bool(args.run),
            "outputs": len(report["execution"]["outputs"]) if report["execution"] else 0,
            "bvhFrames": report["bvhExport"]["frameCount"] if report.get("bvhExport") else 0,
        }, indent=2))
        return 0
    except (MocapValidationError, OSError, subprocess.SubprocessError) as error:
        print(f"MoCap pipeline rejected: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    raise SystemExit(main())
