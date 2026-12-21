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


## Storytelling pass — let the body tell the scene

The next quality gain is not to add a long list of disconnected animations. The same small set of poses should communicate what a character has noticed, what they care about and what they are doing without a permanent HUD prompt.

### Chapter 01 vignette: “The coast remembers”

Ajax reaches the relay wreck. The interaction is not treated as a generic button press: the mission interaction asks for an **Inspect** pose. The signal-reconstruction screen then resolves into a short moment of **Reflect** when control returns to the world. The player has just learned that a patrol was dispatched before the crash; Ajax's lowered head and held posture provide a quiet beat before the next decision.

When Cypher or another operator speaks over the radio, Ajax briefly shifts into **Listen**. It is a small attention change, not a cutscene: the shoulders settle, the head tilts, and one arm moves toward the radio. When Ajax is the speaker, the body uses **Reflect** instead of pretending to listen to its own line.

Dr. Eldraski becomes more than a model that slides behind the player. During the escort objective he follows the established trailing offset, uses **Escort** while stopped, and checks back toward Ajax. The saved squad-trust score (currently clamped by the campaign between -5 and 10) now adjusts his personal space: higher trust closes the gap; low trust keeps him slightly farther away and uses **Listen** rather than a familiar escort posture. When Eldraski is the speaker, a brief **Signal** gesture gives his important lines a readable visual beat. The existing dialogue and objective order remain unchanged.

Blacktide patrols now communicate the AI state through posture:
- **Suspicious / Investigating:** a restrained **Listen** pose; the guard appears to be evaluating a sound or uncertain clue.
- **Searching:** a slow head-and-neck sweep using **Search**; it does not track the player through walls.
- **Engaged / visibly alert:** the existing **Alert** posture remains tied to actual target acquisition.
- **In cover:** the existing low posture remains in charge.

The world interaction system now has an optional `IActorEmbodimentCue` contract. Items can request **Pickup**, clues can request **Inspect**, and mission objects can request their own action and duration without hard-coding every prop type into the player controller. The contract exposes both a success flag and an optional focus target: an actor only performs the cue after a successful interaction, then briefly turns its head/neck toward the actual object. A full inventory or invalid clue does not produce a false gesture. Focus is temporary and falls back to the actor's normal gaze target when the cue expires.

`ActorEmbodiment.SetNarrativeTone(tension, confidence)` adds a second, persistent channel. It makes small changes to chest/spine posture, breathing, head drift, arm set and finger curl while leaving the active locomotion/action state intact. Chapter 01 drives this from mission pressure and saved squad trust. Blacktide awareness states also feed the channel, so a suspicious guard carries a different baseline from an idle patrol without changing the AI's detection rules.

### New reusable action vocabulary

| Cue | Intended story use |
|---|---|
| Listen | radio, distant sound, an uncertain clue |
| Inspect | a physical clue, receiver, map, or important object |
| Search | patrols checking an area after losing a clear observation |
| Signal | a companion or NPC punctuating a spoken instruction |
| Escort | a companion waiting, checking back, or keeping pace |
| Reflect | a short beat after a revelation or difficult line |

These are poses layered over the existing clips, not replacements for authored animation. Their angles are deliberately restrained and rig-dependent. They should be tuned after viewing the actual models at the shoulder-camera distance. When an interaction supplies a focus transform, the head/neck can orient toward that source for the cue's lifetime; this is not eye tracking, IK or a guarantee of gaze contact on every rig.

### Storytelling pass 2 — attention, trust and emotional continuity

The second pass makes the body communicate not only the current verb, but also the character's continuing state:

- **Attention has an address.** A successful pickup, Echo Trace or mission-object inspection passes the real object's transform into the cue. Ajax turns toward the clue instead of performing a generic look-down gesture. The transform is cached before story progression can swap the active objective, and the focus expires with the cue.
- **Mood does not cancel motion.** Narrative tension and confidence are blended independently from the action state. A character can keep walking while carrying a cautious or reassured baseline; an interaction can still temporarily take priority.
- **The chapter has an emotional gradient.** Chapter 01 raises the protagonist's underlying pressure from coast to forest to escape, with discovered evidence adding a small increment. Eldraski's saved trust score shifts his tension/confidence baseline as well as his existing escort spacing.
- **Perception is visible before a full state change.** Blacktide suspicion, investigation, search and alert levels feed a restrained awareness tone in addition to the current Listen/Search/Alert body action. This remains presentation only; it does not extend detection range or change enemy decisions.

The intent follows environmental-storytelling practice: let a character's gaze and movement help the player read a space, while leaving the player to infer meaning rather than adding another permanent marker. These micro-poses should remain subtle and optional at normal camera distance.

### Next narrative expansions

1. **Environmental witness reactions:** let nearby characters react after the player archives a clue, using authored range/visibility gates so the reaction is not triggered through walls or across the whole level. This is not active yet.
2. **Animal witness:** when a properly rigged dog is eventually imported, use the quadruped resolver for alert, listening, searching, retreating and reunion beats. Do not claim this is active in Chapter 01 until a real animal model and its bone map are validated.
3. **Context-specific object handling:** define different cues for a folded map, radio handset, medkit, keycard and heavy container. The present contract is ready for these additions, but it does not yet provide contact-aware hand IK or object-specific grip fitting.

### Design references and implementation boundary

The design is informed by established game-design and Unity animation patterns:

- Harvey Smith and Matthias Worch's GDC talk, [What Happened Here? Environmental Storytelling](https://www.gdcvault.com/play/1012696/contactUs), treats game spaces and dynamic system reactions as narrative devices that invite the player to infer meaning rather than relying only on exposition.
- Unity 6's [Animation Layers documentation](https://docs.unity.com/en-us/engine/6000.7/manual/animation-section/animation-mecanim/animation-animator-controller/animation-state-machines/animation-layers) describes combining upper/lower body motion with additive or override layers. This branch follows the same separation-of-concerns idea, but uses its existing procedural pose layer and legacy clips rather than changing the project's Animator Controller assets.
- Unity's [Animation Rigging manual](https://docs.unity.cn/Packages/com.unity.animation.rigging%401.3/manual/index.html) documents Rig Builder, constraints, Aim and IK as a future route for contact-aware interactions. It is a reference for the next rigging stage, not a package dependency added by this change.

The current implementation deliberately avoids introducing a new runtime package before the pinned Unity project has been opened and its package lock/settings have been generated by the Editor. For now, the focus target is a restrained head/neck cue, not full eye tracking or hand-to-object IK. The next step toward production-grade interaction is to validate the actual character rigs, then add a small set of contact-aware constraints only where the model and camera benefit from them.

### Implemented versus planned

**Implemented in this pass:** Listen / Inspect / Search / Signal / Escort / Reflect pose channels; successful mission-object, loot and Echo Trace cues; object-specific head/neck focus during inspection; smooth narrative tension/confidence independent of locomotion; chapter-pressure and saved-trust body tone; trust-dependent Eldraski spacing; Eldraski speaker gesture; Blacktide awareness tone and posture mapping; EditMode source tests for timed overrides, focus targets and distinct interaction cues.

**Still planned:** nearby witness reactions after archived evidence, animated reactions inside the full-screen evidence UI, contact-aware hand IK, physical object attachment, authored face/eye animation, and actual imported dog/wolf content. These need their own gameplay data, animation assets and Unity-side validation.


## NeuroBody physiology layer — first implementation

The procedural embodiment now owns a lightweight, deterministic physiology model through
`ActorPhysiologyModel`. It advances from the actor's sampled locomotion speed, health ratio
and narrative pressure, then exposes an immutable `ActorPhysiologySnapshot` containing:

- heart-rate estimate (BPM);
- stress and adrenaline (normalized 0–1);
- accumulated muscle fatigue (normalized 0–1);
- body-temperature estimate (°C);
- balance reserve (normalized 0–1);
- breathing rate (breaths per minute).

The model is deliberately presentation-oriented, not a medical simulator. It uses bounded,
smoothed state transitions and no per-frame allocations. Physical damage adds a short impact
and autonomic-response impulse. Rest reduces fatigue and cardiorespiratory load over time.
Fatigue, balance, breathing, stress and adrenaline feed the existing procedural pose layer:
breathing changes chest motion, fatigue subtly changes gait and torso posture, balance loss
adds restrained sway, and stress/adrenaline influence grip tension.

World systems can supply ambient temperature, surface wetness and carried-load intensity via
`ActorEmbodiment.SetEnvironment(temperatureC, wetness01, carriedLoad01)`. Threat or blast
systems can add a short response via `AddStressImpulse(amount01)`. These inputs are optional;
the defaults preserve the existing actor behavior when no environment provider is connected.

The snapshot is available at runtime through `ActorEmbodiment.Physiology`. The current game
wiring automatically supplies movement, health and damage. A weather/surface provider and
equipment-weight provider still need to call `SetEnvironment` before cold, wet-ground and
heavy-load effects can be driven by live world data.

### Model boundary

Heart rate, breathing and temperature are game-state estimates, not clinical values. This
pass does not implement oxygen saturation, blood pressure, muscle-fiber simulation, motor-unit
recruitment, neural conduction, anatomical injury localization, or facial action units. It
also does not claim that a posture change equals realistic skin or muscle deformation.

 
## NeuroBody integrated systems pass

The physiology layer now drives more than pose decoration. The production model is engine-independent
and is linked directly into a small .NET validation runner so its numerical behavior can be checked
without loading a scene.

### Regional injury and treatment
- Damage points are mapped to the nearest semantic anatomy slot and classified as head, torso,
  left/right arm, or left/right leg injury.
- Regional injury accumulates independently and is exposed in the immutable physiology snapshot.
- Arm injury changes protective arm posture, grip presentation, firing spread, recoil response and
  reload duration. Leg injury produces asymmetric gait, reduced stride, lower movement speed and
  slower turning. Torso/head injuries alter protective posture.
- A medical treatment restores health and clears localized injury state. Minor passive recovery is
  intentionally much slower than treatment.

### Environment and equipment
- `ActorEnvironmentProbe` samples the nearest ground collider and recognizes water, wet, mud,
  snow/ice and shore/sand naming conventions. It estimates ambient temperature from the day/night
  cycle and publishes normalized wetness and carried load.
- Live weather can override the estimate through `ActorEnvironmentProbe.SetClimate`.
- Inventory slots contribute mass through `InventoryService.TotalWeightKg`; the active weapon
  contributes its configured `WeaponDefinition.WeightKg`.
- Fatigue, leg injury and load reduce locomotion speed. Wet surfaces reduce acceleration and turning
  response; the body pose layer also increases balance sway.

### Threat response
- Local combat noise is published for player and hostile gunfire.
- Nearby hostile noise adds a stress impulse and a short-lived threat level. Enemy actors also
  receive threat input from their own suspicious, investigating and engaged AI states.
- Threat raises the modeled stress/adrenaline response and feeds the existing procedural pose and
  weapon handling layers.

### Validation
The standalone project at `Tools/NeuroBody.Validation` compiles the exact production
`ActorPhysiologyModel.cs` and runs ten behavioral contracts covering rest, exertion, recovery,
temperature/wetness/load, impacts, threat, regional injury, treatment and input bounds.
The EditMode suite mirrors the runtime model contracts for the full project test assembly.

### Current boundaries
The model remains a bounded gameplay approximation. Oxygen saturation, blood pressure, actual
muscle-fiber and motor-unit simulation, nerve conduction, facial action units, contact-aware IK,
and physical skinned-mesh deformation are not implemented. Surface wetness uses collider/tag/
material naming unless a live weather provider supplies authoritative climate data.
