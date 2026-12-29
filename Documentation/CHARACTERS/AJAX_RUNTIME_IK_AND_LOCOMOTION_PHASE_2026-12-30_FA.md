# Ajax Runtime IK and Phase-Driven Locomotion — 2026-12-30

## Scope and ownership

This implementation extends the existing Ajax/NAIS animation path. It does not create a second character controller, does not take ownership of the actor root, and does not change the active Ajax player prefab.

- `ThirdPersonExplorer` remains the gameplay movement owner through `CharacterController.Move`.
- `ActorEmbodiment` remains the procedural physiology, balance and authored-pose layer.
- `FieldActor` remains the action/state router and preserves existing reload-duration and DSP scheduling behavior.
- `AjaxAnimationLibraryTools` builds the new controller only for the non-active `AjaxRigged` candidate.
- `Animator.applyRootMotion` stays disabled.

## Phase-driven locomotion

The candidate controller keeps `Idle` as its own looping state and gains a 1D `GroundSpeed` BlendTree for moving gait:

| Child | Threshold (m/s) |
| --- | ---: |
| Walk | 2.2 |
| Run | 3.8 |
| Sprint | 5.0 |

The separate Idle state is intentional: a frozen gait phase must never freeze the character's breathing/idle loop.

The state uses the normalized `LocomotionPhase` time parameter. For player-controlled movement the phase is integrated from measured horizontal speed and the active stride calibration:

```
phase[n+1] = frac(phase[n] + speed * dt / (2 * stride))
```

The factor 2 represents a complete left/right gait cycle containing two strides. The phase freezes while stationary and advances only while grounded. AI actors without a `ThirdPersonExplorer` use the existing deterministic `ActorEmbodiment` gait oscillator as their phase source.

The BlendTree phase clock removes a second speed multiplier from this state; the existing playback-rate scaling remains active for discrete locomotion clips and action states. The authored Walk/Run/Sprint clips still require in-Editor contact-phase review and, where needed, per-clip phase offsets. The source change cannot certify heel-strike alignment without importing and inspecting the actual FBX takes in Unity.

## Humanoid full-body contact IK

`ActorHumanoidContactIK` supplies goals during Unity's `OnAnimatorIK` callback. The generated candidate controller's base layer explicitly enables IK Pass. Unity's Humanoid solver resolves coupled arm/leg chains and their torso response from hand/foot goals and elbow/knee hints. This is a Humanoid full-body IK path, not a custom FABRIK implementation.

- Valid Humanoid Avatar and a runtime Animator Controller are mandatory.
- The solver runs at execution order 11000, after `ActorEmbodiment` (10000), so the procedural pose layer cannot overwrite final contacts.
- Foot probes use a fixed-size `SphereCastNonAlloc` buffer; actor-owned colliders are ignored.
- Contact capture uses measured world-space foot velocity and a bounded ground gap; a planted foot remains nearly stationary in world space while the actor root advances, and the stance target is locked in world space.
- Foot and hand goals use Unity Humanoid IK with knee/elbow hints; Unity resolves the coupled chains rather than directly rotating transforms.
- IK position, rotation and hint weights are reset every callback before active constraints are applied, preventing stale goals after action transitions.
- The lock releases on lift-off, loss of grounding, invalid avatar state, or leg reach overrun.
- Foot orientation follows the sampled surface normal, subject to a minimum walkable-normal threshold.
- Jump/Fall/Dead actions release grounded locks.
- IK never writes the actor root or enables root motion.

This is a runtime Humanoid limb-contact layer, not a general Full-Body IK solver. It does not reproduce the Blender Marionette solver's simultaneous whole-body constraint optimization. A true FBIK solver still needs a separately measured solver design, joint limits, pelvis/root distribution, weighted multi-effector constraints and stability validation.

## Explicit interaction and weapon anchors

`ActorInteractionIKTarget` provides optional left/right hand targets and elbow hints for authored interaction sockets. `ActorWeaponGripTargets` provides a per-weapon left support-hand target and elbow hint.

These components intentionally contain no guessed offsets. Until a prop or weapon prefab has artist-authored and visually validated anchors, the corresponding hand IK remains inactive. Reload and weapon-swap actions suppress the support-hand constraint so it cannot fight magazine/bolt animations. The right primary grip remains governed by the existing weapon mount.

## Not part of this change

- No third-party Animation Rigging package was added. The candidate uses a bounded in-house two-bone solver after the existing procedural pose layer, avoiding an unverified second runtime rig package or package-lock change.
- No monocular video inference model or ML weights were bundled. Commercial-use licensing for pose-estimation source code, checkpoints and training data must be checked independently. The selected capture tool must produce metrically scaled, timestamped motion and preserve source provenance before any take can enter the game.
- No Full-Body IK / Marionette-equivalent solver was claimed.
- No interaction or weapon anchor transforms were invented or authored by script.
- No Editor-generated controller or prefab has been produced in this GitHub-only pass.

## Validation gates

The branch adds deterministic gait-phase checks, EditMode tests, Python source contracts and existing Roslyn/.NET gates. These are source/math checks only. The following still require an appropriately licensed Unity 6000.7.1f1 Editor runner:

1. Import the pinned CC0 animation FBX and generate `AjaxProduction.controller`.
2. Build the `AjaxRigged` candidate and confirm the Humanoid Avatar and IK Pass.
3. Preview walk/run/sprint phase blending at measured speeds on flat and uneven ground.
4. Tune foot capture/release thresholds and leg reach on the actual Ajax skeleton.
5. Author per-weapon support-hand markers and per-interaction hand/elbow sockets.
6. Run EditMode and PlayMode tests, Android IL2CPP build, then device profiling.
7. Verify the active `Assets/Prefabs/Player/Ajax.prefab` hash remains unchanged.

Do not promote the candidate until all gates above pass.
