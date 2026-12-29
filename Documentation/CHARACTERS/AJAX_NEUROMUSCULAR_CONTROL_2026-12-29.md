# Ajax Neuro-Musculoskeletal Control Layer

Date: 2026-12-29  
Target: DEAD-EARTH / Ajax  
Status: source implementation + deterministic regression tests authored; Unity Editor and device validation still required.

## Decision

Advance the existing character through a neuromuscular control layer rather than treating a larger bone count as the primary route to realism. The skinned mesh still requires an anatomically sound skeleton; the neural layer is the controller that coordinates those existing joints. It does not replace the skeleton, fabricate missing hand/finger joints, or take ownership of character translation.

## Runtime ownership

The current chain remains:

`ThirdPersonExplorer / CharacterController → FieldActor → Animator → ActorEmbodiment → ActorNeuroMotorSystem → existing humanoid joints`

`Animator.applyRootMotion` remains disabled. The motor controller adds bounded secondary joint offsets after the authored clip has been evaluated. Gameplay movement, collision, navmesh and weapon authority remain outside this controller.

## Biological signal flow

The new deterministic controller consumes the existing `ActorPhysiologySnapshot`: heart rate, breathing frequency, fatigue, stress, adrenaline, balance, temperature, wetness, carried load and region-specific injury (head, torso, each arm and each leg). It also consumes local velocity, local acceleration, vertical speed, ground contact, current action and gait phase.

The controller computes:
- Alternating locomotor drive from a central-pattern phase.
- Slow/fast motor-unit recruitment with fatigue-dependent force capacity.
- Reciprocal inhibition between left/right flexor drive.
- 45 ms stretch/vestibular correction, 115 ms postural stabilization and 165 ms voluntary grip response.
- Protective co-contraction and regional guarding from balance deficit, load, threat and injury.
- Action-specific motor programs: jump increases fast-unit recruitment; carry increases grip and axial bracing; impact/landing increases co-contraction and ankle support; inspection/listening/search/signal stabilizes the neck and damps breathing-driven pose motion.
- Weapon-state motor programs: Aim drives sightline stabilization, support-hand grip and respiratory damping; Reload reduces manual dexterity when the arms are injured or fatigued; Fire creates a fast attack / slower release recoil pulse that is layered into the chest and weapon arm.
- The neuromotor AimStability signal also transfers into the aimed ballistic cone: stable holds narrow the base aim cone, unstable holds widen it slightly. Movement speed, lateral motion/acceleration, airborne state, yaw rotation, balance reserve and the post-shot recoil transient all reduce the stability signal. Hip-fire, accumulated weapon bloom and pre-existing injury/fatigue spread are deliberately kept separate.
- Wet-surface lateral response and ankle support, plus cardiac-load and torso-injury modulation of bracing, tremor and respiratory coupling.
- Predictive pre-impact landing absorption while the actor is descending, with feed-forward knee flexion, ankle stiffness and antagonist co-contraction.
- Slip-risk estimation from normalized lateral velocity/acceleration, wetness, carried load and balance reserve. The signal increases protective co-contraction and ankle stabilization but never modifies the authoritative movement root.
- Vestibulo-ocular and vestibulo-collic counter-rotation driven by measured actor angular velocity. Eye/head transforms are touched only when genuine left/right eye bones are mapped.
- Anticipatory trunk pitch/roll to counter linear acceleration and lateral slip before the posture error becomes visually obvious.
- Deterministic 8.5–12 Hz tremor envelope modulated by stress, adrenaline, fatigue and cold exposure.
- Respiratory coupling tied to the existing breaths-per-minute signal.

The time constants are controller tuning assumptions for responsive game animation, not claims of clinical measurement or patient-specific medical simulation. All outputs are finite and bounded. Tremor is deliberately a low-amplitude secondary signal, not randomized shake.

## Joint application

Outputs are fed through the pre-existing `ActorEmbodiment` pose channels on pelvis, spine, chest, neck/head, optional left/right eye transforms, shoulders, upper/lower arms, thighs, shins, feet and any real finger joints discovered by `ActorAnatomyRig`. No joint is invented. If a target transform is absent, its channel is skipped.

## Performance and safety boundaries

The update uses scalar math, a fixed number of state variables, no per-frame heap allocations, no external inference runtime, no package addition, no physics query, and no root transform write. This is suitable for the offline Android target in design, but device performance is not yet measured. It must still be profiled in Unity 6000.7.1f1 on target Android hardware.

## Validation gates

The weapon reload clock is calculated from the same injury/fatigue-adjusted duration used by the WeaponController coroutine. `FieldActor` forwards normalized progress to `ActorEmbodiment`, which phases support-hand reach, magazine transfer and bolt/settle submotions against that real duration; both Legacy Animation and Animator playback rates use the same adjusted reload duration.

The authored EditMode suite contains 20 neuromotor behavior cases covering output bounds under malformed/extreme inputs, fatigue-dependent force capacity, unilateral injury guarding, opposing vestibular correction, deterministic repeated signal histories, alternating hip recruitment, task-specific jump/carry/landing/precision behavior, VOR counter-rotation, predictive landing absorption, wet lateral slip response, anticipatory trunk counter-lean, movement/recoil-sensitive aim stability, reload dexterity, firing recoil recovery and reset behavior. The separate `WeaponAccuracyTuningTests` suite adds 3 cases for aimed spread transfer, monotonicity/clamping and invalid-input handling. Python source contracts and Roslyn syntax are CI gates. Unity EditMode/PlayMode, Humanoid deformation, Animator interaction, visual review and Android profiling remain required before production approval.
