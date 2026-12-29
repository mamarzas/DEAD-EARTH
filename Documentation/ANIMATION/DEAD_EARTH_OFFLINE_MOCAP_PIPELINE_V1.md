# DEAD-EARTH Offline Motion Capture — v1

## Scope and runtime boundary

This pipeline is an offline authoring tool. It never ships with the Unity player, never runs inference on a production device and never writes to `Assets/`, a Unity scene or a live prefab. Its job is to turn a **calibrated multi-camera take** into provenance-tracked motion data that can be reviewed and retargeted for DEAD-EARTH characters.

The intended downstream path is:

1. Record synchronized, overlapping camera views of the actor.
2. Calibrate all cameras in a common world coordinate frame.
3. Run Pose2Sim: pose estimation → synchronization → person association → triangulation → filtering → marker augmentation → OpenSim kinematics.
4. Review the reconstructed motion and export a BVH from the generated OpenSim model/motion using Pose2Sim's `osim_to_bvh` utility where appropriate.
5. Clean the BVH in Blender using the separately installed BVH Motion Retargeter; review all foot/palm contacts against the source footage.
6. Retarget to the actual Ajax/DEAD-EARTH skeleton using a project-owned mapping. Validate scale, handedness, forward/up axes, root offset, joint limits, contact residuals and skin deformation before an animation is allowed into the runtime library.

No generated motion becomes a production take solely because the pipeline exited successfully.

## Why multiple cameras are mandatory

A single monocular video does not uniquely determine metric depth. This tool therefore rejects fewer than two calibrated cameras for production capture. Multi-view reconstruction still requires synchronization, sufficient camera baseline, shared field of view, calibration quality and stable subject association. A 3D result is not automatically ground truth: occlusion, motion blur, camera geometry and estimator confidence must be reviewed.

## External tool and licensing policy

Pose2Sim is an external, separately installed Python tool. The current reviewed source is BSD-3-Clause and requires Python 3.11+ in its current project metadata. The integration pin audited here is `a2c5c32cdf20d72d27193bfa321483848e99263a`. Do not install its large scientific dependency tree into Unity or the game runtime.

Pose2Sim's pose-estimation backend may download or load third-party checkpoints. Model code, weight files, datasets and inference runtimes have independent licenses. The capture manifest must record the estimator version, exact checkpoint path, SHA-256, license and upstream source URL. Unknown or non-commercial model licenses are not production-cleared. A preview-only override exists for technical evaluation and labels its report `NOT_PRODUCTION_CLEARED`.

The Blender BVH Motion Retargeter is a separate optional artist tool (MIT, Blender 4.2+ in the reviewed v5.0 README). Do not copy its add-on into the runtime project without a separate dependency and maintenance decision.

## Take directory

Every take is self-contained and immutable after recording:

```text
Take_XXXX/
  capture_manifest.json
  Config.toml
  Calibration/
    <camera calibration images and calibration outputs>
  Videos/
    cam01.mp4
    cam02.mp4
  Models/
    pose_checkpoint.onnx
  DEAD_EARTH_MOCAP/       # created by the orchestrator; never overwrite
    pose2sim.log
    provenance_report.json
```

All file paths in the manifest are relative to the take directory. Camera IDs must be unique. At least two non-empty videos and a non-empty calibration directory are required. The manifest uses meters, right-handed coordinates, +Y up and +Z forward; any coordinate conversion must be explicit and separately reviewed.

## Capture manifest

`capture_manifest.json` must include:

- `schema`: `dead-earth.mocap.capture.v1`.
- `subjectId`, `takeId`: path-safe stable identifiers, not personal names.
- `frameRate`: numeric 1–240 Hz; must agree with the Pose2Sim config when a numeric rate is set.
- `lengthUnit`: exactly `meter`.
- `coordinates`: `upAxis=Y`, `forwardAxis=Z`, `handedness=right`, `lengthUnit=meter`.
- `calibrationDirectory`, `pose2SimConfig`.
- `cameras[]`: unique `cameraId`, video path and optionally the expected `videoSha256`.
- `estimator`: model name/version, checkpoint path and SHA-256, SPDX-like license identifier and source URL.

Example (replace every placeholder with real measurements and verified evidence):

```json
{
  "schema": "dead-earth.mocap.capture.v1",
  "subjectId": "ACTOR_01",
  "takeId": "RED_BAY_WALK_0001",
  "frameRate": 60.0,
  "lengthUnit": "meter",
  "coordinates": {
    "upAxis": "Y",
    "forwardAxis": "Z",
    "handedness": "right",
    "lengthUnit": "meter"
  },
  "calibrationDirectory": "Calibration",
  "pose2SimConfig": "Config.toml",
  "cameras": [
    {"cameraId": "CAM_A", "video": "Videos/cam01.mp4"},
    {"cameraId": "CAM_B", "video": "Videos/cam02.mp4"}
  ],
  "estimator": {
    "name": "RTMPose",
    "version": "PINNED_VERSION",
    "checkpoint": "Models/pose_checkpoint.onnx",
    "checkpointSha256": "REPLACE_WITH_64_HEX_SHA256",
    "license": "REVIEWED_LICENSE_ID",
    "sourceUrl": "https://REPLACE_WITH_UPSTREAM_MODEL_SOURCE"
  }
}
```

The example is intentionally not runnable until the placeholder hash, model version, actual camera assets and license evidence have been replaced.

## Running

Use a separate virtual environment following the upstream installation guide. Python 3.11+ is required by the reviewed current Pose2Sim project metadata.

```bash
python Tools/MocapPipeline/mocap_pipeline.py --take /absolute/path/to/Take_XXXX
python Tools/MocapPipeline/mocap_pipeline.py --take /absolute/path/to/Take_XXXX --run
```

The first command performs a preflight only. The second runs the full Pose2Sim pipeline and requires production-cleared estimator provenance. Use `--pose2sim-python` to point to the external environment's Python executable.

`--allow-unverified-estimator` is strictly for preview/engineering evaluation; the output is explicitly marked as not production-cleared. `--skip-calibration` is allowed only when the manifest's calibration folder is already populated. `--skip-kinematics` does not export BVH and must not be interpreted as a complete motion-capture take.

The orchestrator refuses to overwrite an existing `DEAD_EARTH_MOCAP/` report directory. Use a new take directory for each processing revision.

## Retargeting acceptance

A captured take must pass all of these reviews before import:

- camera sync residuals and per-camera reprojection error reviewed;
- triangulation quality, occlusion intervals and confidence gaps reviewed;
- metric scale and subject-height agreement checked;
- BVH hierarchy, frame rate, root track and coordinate convention verified;
- Ajax mapping uses actual authored joints only—never fabricate finger bones or missing anatomical joints;
- contact intervals are explicitly confirmed from video; toe/heel/palm contact points are not inferred only from low joint height;
- source-relative and contact residuals reported before/after any correction;
- clip checked for joint limits, foot sliding, penetration, self-collision, velocity/acceleration spikes and skinning artifacts;
- license evidence for model code, checkpoints and datasets is recorded.

The pipeline currently supplies preflight, provenance and orchestration. It does **not** yet certify a capture, generate a DEAD-EARTH-ready BVH by itself, or perform the final Ajax retarget. Those are separate, explicit QA gates.
