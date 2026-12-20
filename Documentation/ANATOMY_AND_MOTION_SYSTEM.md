# Actor anatomy and procedural motion runtime

**Canonical project:** root Unity project  
**Target:** Unity 6000.7.1f1, URP 17.7.0, Android/offline  
**Status:** runtime code and EditMode source tests added; Unity Editor validation and device profiling remain required.

## Goal

Give the character runtime one shared body contract so biped humans, infected humanoids and quadruped animals can use the same movement/action interface while keeping anatomy-specific landmarks and gait behavior.

This is a **game animation system inspired by biomechanics**, not a medical simulator. It does not simulate nerves, muscle fibers, tendons, skin, injury pathology or biological reflex arcs. It derives plausible secondary poses from gameplay motion, actions and damage events.

## Runtime components

### `ActorAnatomyRig`

Resolves a character hierarchy once during binding and exposes semantic slots through `ActorBone`.

- Humanoid `Animator` avatars use Unity's `HumanBodyBones` mapping for hips, spine/chest, neck/head, arms, hands, legs and feet.
- Generic and legacy-animation hierarchies use normalized bone-name aliases (for example `Hips`, `Spine`, `LeftUpperArm`, `LeftForeArm`, `LeftHand`, `LeftUpLeg`, `LeftLeg`, `LeftFoot`).
- Individual finger joints are collected from Humanoid finger slots or names containing a digit and joint segment (for example `LeftIndexProximal`).
- Quadrupeds use front/hind left/right leg slots and optional muzzle/tail slots.
- Species can be inferred from hierarchy/identity names or explicitly selected as `Human`, `Infected` or `Quadruped`. `Auto` is the default.

The resolver is **not visual recognition**. It does not inspect a rendered mesh, infer bone locations from pixels or invent a missing skeleton. Unknown rigs must be renamed, mapped or explicitly calibrated.

### `ActorEmbodiment`

An additive secondary-pose layer that runs after the authored animation update. It samples the current `CharacterController` or `NavMeshAgent` velocity (with a transform-motion fallback) and blends pose offsets over existing clips.

Current procedural states:

| State | Runtime response |
|---|---|
| Idle / Alert | subtle balance, optional look-target head/neck tracking |
| Walk / Run | alternating leg swing, counter-swinging arms, pelvis bob and acceleration lean |
| Crouch / Sit | lower-body bend, adjusted pelvis/spine posture and knee flexion |
| Jump / Fall | airborne foot/leg posture and arm balance based on vertical velocity |
| Land | short landing compression and recovery pulse |
| Hit | brief, non-graphic directional response; nearest mapped semantic landmark is used when available |
| Interact / Pickup | reaching posture and finger curl where finger joints exist |
| Carry | sustained generic arm/finger support pose when a gameplay system requests it |
| Quadruped gait | four-limb gait offsets, spine/head balance and optional tail follow-through |
| Infected | a restrained hunched/arm-hang variation while retaining the humanoid rig contract |

Finger curl is joint-aware at a simple level: thumb, index, middle, ring and little fingers use different weights; distal segments can be tuned; thumb opposition and curl axis are inspector settings. This does not create grasp contact, finger collision, hand IK or object-specific grip fitting.

### Existing gameplay wiring

- `FieldActor` creates and binds `ActorEmbodiment` for the live player and spawned enemy actors.
- Player motion binds to `CharacterController` and `ThirdPersonExplorer`; enemy motion binds to `NavMeshAgent`.
- Health damage events pass their world point and incoming direction to the body layer.
- `InteractionProbe` publishes a successful interaction event. Existing `WorldLootPickup` interactions select the pickup pose; other interactables select the general interaction pose.
- The legacy `Animation` clips remain the primary action animation source. The procedural layer adds secondary offsets and falls back safely when a semantic bone is missing.

## Setup and tuning

For a standalone scene character:

1. Add `ActorEmbodiment` to the actor root.
2. Ensure the visual hierarchy contains an `Animator` with a valid Humanoid Avatar, or a Generic/legacy hierarchy with discoverable semantic bone names.
3. Assign a species override only when automatic hierarchy/identity detection is insufficient.
4. Bind movement and health sources through `Bind(...)`, or let the component auto-bind root components.
5. Tune the locomotion, posture, secondary-motion and finger fields in the Inspector.

For a short authored interaction, call `TriggerAction(ActorAction.Pickup, duration)`, `TriggerAction(ActorAction.Interact, duration)`, `TriggerAction(ActorAction.Sit, duration)` or `TriggerAction(ActorAction.Carry, duration)`. Use `SetAction` for a persistent state when no higher-level actor controller is replacing the base state. `ClearActionOverride()` clears a timed override.

Editor helpers are available under:

- `DEAD-EARTH → Characters → Validate selected anatomy rigs`
- `DEAD-EARTH → Characters → Add procedural body driver to selected scene actors`

The add-driver command affects selected scene instances only; it does not rewrite prefab assets. Validation writes a semantic-bone report to the Console, including mapped-bone count, finger count and core-rig completeness.

## Important asset-pipeline boundary

The current `FieldModels` custom `.bytes` reader is a narrow GLB-derived loader. It builds transform hierarchies and simple mesh renderers/legacy clips, but it does not implement a general `SkinnedMeshRenderer` pipeline with glTF skin joints, bind poses and `JOINTS_0`/`WEIGHTS_0` skin weights.

Therefore this code can rotate discovered transforms, but it **cannot manufacture realistic continuous skin deformation** for a single skinned body mesh that the current importer does not support. A model made from rigid mesh parts will move by its hierarchy, but may show hard seams or pivot limitations. Proper muscle/skin deformation requires a correctly rigged and weighted character imported through Unity's supported FBX/glTF path, plus calibrated animation clips and/or an IK/constraint solution.

The current playable roster still uses its existing Ajax/Sentry/Warden model pipeline. The resolver and quadruped gait are implemented as reusable runtime capabilities, but no production dog/wolf character has been imported and wired into Chapter 01 by this change.

## Test and release gates

Added EditMode tests cover:
- generic humanoid landmark and finger-name resolution;
- front/hind quadruped classification and mapping;
- explicit species override;
- null/missing hierarchy safety.

The tests are committed but have **not** been run in the Unity Editor from this environment. The following still require the pinned Unity Editor and device:
- verify all actual Ajax/Sentry/Warden bone names and rig completeness with the new Editor validator;
- inspect the additive offsets on every existing animation clip (especially legacy clips with different local bone axes);
- import a properly skinned animal/infected model before claiming smooth deformation on those actors;
- run all EditMode/PlayMode tests, an Android development build and physical-device profiling;
- tune pose values per character rig and camera distance.

Do not treat a successful source audit as proof of compile, animation quality, anatomical accuracy or Android performance.
