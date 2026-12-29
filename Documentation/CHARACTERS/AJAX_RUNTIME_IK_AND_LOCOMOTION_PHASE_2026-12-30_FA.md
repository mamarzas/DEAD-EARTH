# Ajax Runtime IK, Animation Rigging and Phase-Driven Locomotion — 2026-12-30

## Scope and ownership

This implementation extends the existing Ajax/NAIS animation path. It does not create a second character controller, does not take ownership of actor root translation, and does not change the active Ajax player prefab.

- `ThirdPersonExplorer` remains the gameplay movement owner through `CharacterController.Move`.
- `ActorEmbodiment` remains the procedural physiology, balance and authored-pose layer.
- `FieldActor` remains the action/state router and preserves existing reload-duration and DSP scheduling behavior.
- `AjaxAnimationLibraryTools` and the rigging builder target only the non-active `AjaxRigged` candidate source.
- `Animator.applyRootMotion` remains disabled.
- Unity 6000.7.1f1 uses the matching `com.unity.animation.rigging` 6.7.0 core package; it is not vendored into the game or duplicated as a local source copy.

## Phase-driven locomotion

The candidate controller keeps `Idle` as its own looping state and gains a 1D `GroundSpeed` BlendTree for moving gait:

| Child | Threshold (m/s) |
| --- | ---: |
| Walk | 2.2 |
| Run | 3.8 |
| Sprint | 5.0 |

The separate Idle state is intentional: a frozen gait phase must never freeze the character's breathing/idle loop.

The locomotion state uses the normalized `LocomotionPhase` time parameter. For player-controlled movement the phase is integrated from measured horizontal speed and the active stride calibration:

```
phase[n+1] = frac(phase[n] + speed * dt / (2 * stride))
```

The factor 2 represents a complete left/right gait cycle containing two strides. The phase freezes while stationary and advances only while grounded. AI actors without a `ThirdPersonExplorer` use the existing deterministic `ActorEmbodiment` gait oscillator as their phase source.

The BlendTree phase clock removes a second speed multiplier from this state; existing playback-rate scaling remains active for discrete locomotion clips and action states. The authored Walk/Run/Sprint clips still require in-Editor contact-phase review and, where needed, per-clip phase offsets. Source/math validation cannot certify heel-strike alignment without importing and inspecting the actual FBX takes in Unity.

## Layered Humanoid IK

### Solver ownership

The candidate runtime now uses Unity Animation Rigging for the final limb and torso constraints. `ActorHumanoidContactIK` remains the semantic goal producer and contact-state owner; `ActorAnimationRiggingRuntime` routes those goals into `TwoBoneIKConstraint` jobs when the generated rig is valid. Unity's built-in Humanoid IK remains a fail-safe path when the candidate has no valid Animation Rigging graph.

The editor builder is deliberately candidate-only:

```
DEAD-EARTH > Characters > Build Layered Full Body Rig On Ajax Candidate
```

It accepts only `Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab`, requires a valid Humanoid Avatar and a concrete AnimatorController, and explicitly protects `Assets/Prefabs/Player/Ajax.prefab`. It regenerates only the dedicated `DE_RuntimeFullBodyRig` and `DE_RuntimeRigTargets` child hierarchies. Existing mesh data, materials, skin weights, bind poses, clips, gameplay components and active-prefab references are outside the write set.

### Limb constraints

Four two-bone constraints bind directly to the Avatar's actual bone transforms:

- Left upper leg → lower leg → foot.
- Right upper leg → lower leg → foot.
- Left upper arm → lower arm → hand.
- Right upper arm → lower arm → hand.

Every chain is validated for complete references and parent hierarchy before saving. No missing finger, twist, shoulder or anatomical joint is fabricated.

The existing contact system continues to produce world-space foot targets from bounded `SphereCastNonAlloc` ground probes, measured world-space foot velocity, ground-normal alignment, contact capture/release thresholds and a reach ceiling. A first-stage `MultiPositionConstraint` named `Balance_Hips` is evaluated before the four limb jobs. It applies only X/Z translation to the real Humanoid Hips transform. Its bounded target is driven by the current world-space planted-foot support center (when contact is locked) plus a small counter-lean term from measured planar acceleration. The correction is projected onto the ground plane, smoothed with an exponential response and clamped to 3.2 cm maximum; the downstream foot constraints then restore the authored ground contacts. It is intentionally a small posture stabilizer, not a full rigid-body center-of-mass solver or a substitute for physics-based balance. Non-finite contact/acceleration samples fail closed. Hand targets continue to originate from explicitly authored interaction or weapon grip markers; missing markers do not trigger guessed mesh-bound offsets. IK target and hint weights are reset every callback before active goals are submitted, and the rig layer is synchronized after those goals are updated.

### Torso and head aim distribution

The builder creates `MultiAimConstraint` components for the available Humanoid Spine, Chest, UpperChest, Neck and Head bones. A bounded `MultiPositionConstraint` for Hips is created before the limb jobs in the same rig layer, ensuring pelvis support correction is evaluated before downstream foot and hand contact solving. Spine and Head are mandatory for the candidate; intermediate links are optional if the Avatar does not map them. Constraints use a shared semantic look target and bounded angular limits. Runtime weights are distributed progressively from spine to head, driven by action state (Aim/Fire, Search/Listen, interaction, locomotion and incapacitated states).

A camera focus target is projected forward rather than aiming at the camera's own position. Explicit object focus uses the target transform. This is a rotational aim-distribution layer: it is not a custom pelvis translation solver, not a balance controller, and not a claim that every possible full-body constraint has been solved.

### Known rig limitations

The staged Ajax source has a 24-joint Humanoid skeleton and no finger bones or blend shapes. The builder will not invent them. The constraints can only deform mapped bones that actually exist in the imported skeleton. Finger articulation, twist distribution, corrective shapes, pelvis/root balance under extreme reach and contact-aware climb traversal remain separate asset/runtime tasks.

## Motion Matching database, runtime search and inertialization

### Offline feature database

`AjaxMotionMatchingDatabaseBaker` samples the existing imported Quaternius source FBX against the staged AjaxRigged Humanoid Avatar. It writes `Assets/Animations/MotionMatching/AjaxMotionMatchingDatabase.asset` and adds `MM_*` states to the candidate `AjaxProduction.controller`. The active Ajax prefab and original source clips are outside the write set.

The current authored feature schema uses 20 candidate Humanoid landmarks when present, reduced only to joints actually mapped by the Avatar. Each sample stores root-relative position and rotation-vector channels (6 values per mapped landmark), finite-difference velocity channels, and three trajectory horizons (0.20, 0.40 and 0.60 seconds). Feature means and standard-deviation scales are stored with the database; query dimensions, finite values, positive scales, clip timing, action tags and the exact Avatar/bone-map signature are checked before runtime activation.

The baker uses a 30 Hz fixed sampling grid and caps duration/sample count to bound authoring memory and processing cost. It selects imported Walk, Jog/Run, Sprint and Crouch locomotion loops by semantic clip-name tokens; it does not fabricate a clip when a token or imported take is missing. A candidate bake is rejected when fewer than three valid locomotion takes are found.

Foot contacts in this first database revision are *heuristic*, estimated from the sampled clip's root-relative foot height and local foot velocity. They are useful for search continuity, but are not ground-truth labels. They must be reviewed against reference footage and corrected by the animation author before a high-fidelity locomotion set is promoted. The current trajectory channels are constant straight-line direction/speed templates derived from the clip's semantic name. They do not yet encode measured curved root trajectories or yaw-turn anticipation.

### Runtime query and action routing

`ActorMotionMatchingRuntime` is attached only to the staged Ajax candidate. It reads the live Avatar's mapped local pose, estimates pose velocity from finite differences, reads the actual camera-relative planar movement vector from `ThirdPersonExplorer.PlanarVelocity`, and includes the semantic left/right foot contact mask from `ActorHumanoidContactIK`. It searches at 10 Hz (0.10-second interval) with action-tag filtering, weighted pose/velocity/trajectory/contact costs, same-clip temporal separation and a clip-switch hysteresis window to reduce state chatter. To reduce typical mobile cost, the runtime keeps a preallocated 64-sample shortlist. The first pass ranks candidates using sparse pose/velocity channels plus full trajectory/contact/continuity. The exact full-dimensional cost is then evaluated for those finalists. A second branch-and-bound scan computes an admissible lower bound for every omitted candidate: sampled squared feature error is divided by the full feature dimension, while the other cost terms are evaluated exactly. Any omitted sample whose lower bound could beat the current exact winner is evaluated in full. Therefore the algorithm preserves the exhaustive global minimum; the 64-entry shortlist is an acceleration hint, not an accuracy cutoff. Worst-case data with weak lower bounds can still require full-pose evaluation across many samples. The search core accepts caller-owned spans and uses no per-query allocations; deterministic harness cases compare a 512-sample set and an adversarial set whose true winner is deliberately outside the shortlist. When the best match remains within the current clip but is over 0.16 normalized phase away, the runtime re-anchors that same Animator state using a short fixed-time transition, no more often than once every 0.48 seconds; circular phase error is used so loop wrap does not trigger a false large jump.

The runtime uses the Animator's actual layer-qualified state path (for example `Base Layer.MM_Walk_Forward`) and `CrossFadeInFixedTime`. Its fixed-time state offset is passed in clip seconds (`match.TimeSeconds` wrapped by clip duration); a separate normalized phase is retained only for circular phase-error comparison. This avoids mixing the API's seconds parameter with a normalized 0–1 phase. It never writes actor root translation. `ThirdPersonExplorer` remains the sole gameplay movement/root-translation owner. The database is rejected if its Avatar signature does not match the live mapped bone set.

### Inertialization boundary

`MotionMatchingInertialization` evaluates the analytic critically-damped response for one scalar offset/velocity channel. Its angular rate is selected so the residual is approximately 1% at the requested settling duration. The current live runtime still uses Animator fixed-time crossfades with clip-switch hysteresis; the analytic inertialization kernel is covered by the .NET deterministic harness but is **not yet applied to live per-bone translation/quaternion pose channels**. A proper Animation C# Job/Playable adapter, velocity capture and post-constraint ordering are still required before describing this as production inertialization.

### Remaining animation-data gates

The branch contains the database schema, editor bake path, runtime query adapter, state integration and source/.NET contracts. Unity 6000.7.1f1 has not yet executed the bake against the actual staged Ajax FBX/Avatar in this session. The following must pass before production use:

- confirm imported clip selection and verify every state is reachable on the actual candidate AnimatorController;
- compare contact masks to source video and manually correct heel/toe contact intervals;
- verify the root-relative coordinate convention and feature variance against the imported FBX scale and Avatar;
- test no state chatter or foot sliding under starts, stops, turns and direction changes;
- add curved trajectory/yaw features and production inertialized pose-channel evaluation;
- run Unity EditMode/PlayMode, Android IL2CPP and target-device profiling.

## Explicit interaction and weapon anchors

`ActorInteractionIKTarget` provides optional left/right hand targets and elbow hints for authored interaction sockets. `ActorWeaponGripTargets` provides a per-weapon left support-hand target and elbow hint.

These components intentionally contain no guessed offsets. Until a prop or weapon prefab has artist-authored and visually validated anchors, the corresponding hand constraint remains inactive. Reload and weapon-swap actions suppress the support-hand constraint so it cannot fight magazine/bolt animations. The right primary grip remains governed by the existing weapon mount.

## Offline multi-camera Motion Capture

The companion offline pipeline is in `Tools/MocapPipeline/mocap_pipeline.py`. It audits multi-camera inputs, timestamps/frame rate, calibration evidence, coordinate units, path safety, video/checkpoint hashes, estimator provenance and model licensing before optional Pose2Sim execution. It rejects monocular production 3D capture and does not bundle ML weights or inference dependencies into Unity.

The pipeline includes a structural BVH validator and an explicit OpenSim-to-BVH export path. This is an offline authoring workflow; it does not automatically certify a captured take, map BVH channels to Ajax or import animation into the runtime library. Every take still requires calibrated source evidence, visual contact review, target-rig retargeting and deformation QA.

## Validation state

The source contracts verify candidate-only scope, package/editor version pin, four limb chain declarations, multi-aim construction and runtime goal routing. Repository CI and Roslyn syntax checks are not equivalent to Unity semantic compilation or visual runtime tests.

The following gates remain mandatory before promotion:

1. Run the new rig builder in Unity 6000.7.1f1 against the actual staged AjaxRigged prefab.
2. Confirm all four two-bone jobs and the spine/head aim jobs bind to the real Avatar, then inspect the AnimationStream in PlayMode.
3. Test foot contact on slopes, stairs, uneven terrain, start/stop, crouch, jump/fall, and high-speed root translation; measure planted-foot drift and limb reach.
4. Test aim distribution at 0°, ±45° yaw and vertical pitch extremes; inspect shoulder, neck and head twist and clipping.
5. Test hand target reach and elbow/knee hint behavior with real weapon/interaction sockets.
6. Run EditMode and PlayMode regression tests, then Android IL2CPP build and target-device profiling.
7. Verify the active `Assets/Prefabs/Player/Ajax.prefab` hash remains unchanged.

The Unity Editor license and project-generated package lock/ProjectSettings artifacts are not available in the present runner. No Unity import, semantic Editor compile, visual PlayMode review or Android/device validation is claimed. Keep the candidate isolated until those gates pass.
