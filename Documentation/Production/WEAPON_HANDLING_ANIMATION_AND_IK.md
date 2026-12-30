# DEAD-EARTH Weapon Handling, Animation and IK

Status: implementation in PR #164 draft; Unity Editor validation remains a release gate.

## Runtime architecture

The imported firearm GLBs intentionally remain unskinned static geometry. Their mechanical pieces are independent transform nodes, not skeletal rigs or imported animation clips. DEAD-EARTH animates these authored nodes procedurally through a weapon-specific mechanical profile; it does not claim that animation clips exist in the source GLBs.

The active weapon keeps the existing FieldActor weapon mount and WeaponController gameplay authority. BindVisuals creates two transform layers:

1. WeaponPresentationPivot owns camera inertia and recoil.
2. WeaponActionPivot owns weapon-specific aim/equip/idle motion, mechanical nodes and the support-hand grip marker.

The two pivots prevent competing systems from writing the same local transform. Gameplay ammunition, firing cadence, damage, weapon IDs and save data remain in WeaponController/WeaponDefinition and are not recalculated by the visual layer.

## Actor rig requirements

The support-hand rig requires an Animator with a runtime controller and a connected anatomical chain:

- LeftUpperArm -> LeftLowerArm -> LeftHand
- Each segment must have non-zero world length.
- All three bones must be descendants of the bound Animator.
- Generic rigs may use the existing ActorAnatomyRig alias map; Humanoid avatars use Unity's HumanBodyBones mapping.

The right hand continues to own the existing weapon mount. Both the player path and the NPC FieldActor path initialize the same support-arm rig from their resolved Animator/anatomy. NPC mechanical actions and local second-order recoil are driven by EnemyCombatBrain shot events; AI shot timing/damage/accuracy remain owned by EnemyCombatBrain. Player recoil remains externally driven by WeaponController so the local response is not applied twice. The left arm uses Unity Animation Rigging 6.7.0 TwoBoneIKConstraint, with a weapon-local target and a pole-vector elbow hint. WeaponHandlingRig runs before RigBuilder's Update synchronization. ActorEmbodiment relinquishes its upper/lower-arm procedural channels while the IK constraint owns the weapon pose; this prevents its late procedural pass from overwriting the animation-job result. Finger flexion remains in the existing physiology/grip layer.

Update order is explicit so target transforms stay in phase with the Animation Rigging graph:
- MobileInputService: execution order -400 (samples desktop/touch input before weapon state).
- WeaponController: execution order -300 (processes shot/reload state, commits ammo markers and advances recoil/camera springs).
- WeaponMechanicalAnimator: execution order -200 (updates weapon/action pivot and grip marker).
- WeaponHandlingRig: execution order -100 (reads the current grip marker, constrains reach and updates the elbow pole).
- RigBuilder: default Update order 0 (synchronizes scene targets and constraint data before Animator evaluates the graph).
- ActorEmbodiment: execution order 10000 (runs after animation; arm channels are relinquished while IK owns the grip).

When IK first takes ownership, ActorEmbodiment removes any previously applied procedural arm offsets before it stops writing those channels. Rebinding and component disable reset ownership safely.

The target is clamped to the limb's reachable annulus before it is passed to the IK job:

- d_min = |L_upper - L_lower| + epsilon
- d_max = L_upper + L_lower - epsilon
- d = clamp(|target - root|, d_min, d_max)

The elbow hint is derived from the current elbow's perpendicular projection onto the root-to-target axis. Degenerate pole vectors use an orthogonal fallback axis. This avoids singular straight/folded solutions and keeps the bend direction stable.

## Weapon-specific mechanical profiles

| Gameplay ID | Imported mesh nodes | Handling behavior |
| --- | --- | --- |
| K9 | slide, trigger, magazine | pistol slide cycle, two-hand support grip, detachable magazine presentation |
| AR4 | bolt, charging_handle, trigger, magazine | bolt/charging-handle cycle and fore-end support grip |
| SentinelAR | bolt, trigger, magazine | bolt cycle and long fore-end support grip |
| ViperSMG | bolt, charging_handle, trigger, magazine | compact action stroke and close-in support grip |
| Breach12 | bolt, trigger | semi-automatic action, tube-fed shell-by-shell hand motion; no fictitious detachable magazine node |
| Longwatch | bolt, trigger, magazine | slower extended bolt-mesh action presentation and precision-rifle support grip |

Each profile contains its own grip point, grip orientation, reload hand path, mechanical action stroke, action duration and ammo-commit fraction. The Longwatch bolt mesh has a longer visual stroke; a separate right-hand bolt-handle IK action and manual rechamber gameplay gate are not part of this slice. The muzzle-forward axis in the imported weapon sources is -Z; grip points are specified in model-origin metres and are not screen-space offsets.

## Animation channels

- Equip/unequip: smoothed transition on the action pivot; switch still observes existing FieldActor/WeaponController state and input lock.
- Idle: low-amplitude breathing and micro-sway.
- Aim: lower-amplitude motion and a distinct ready-pose pitch.
- Fire: profile-specific slide/bolt and trigger pulses, driven by weapon RPM.
- Reload: support hand leaves its grip, magazine motion is staged where the imported model has a separate magazine node, then insertion/action cycling returns the parts to bind pose. Breach12 uses a tube-fed repeated hand path and does not invent a magazine mesh.
- Recoil: position and angular impulses feed a damped second-order response. Camera angular velocity creates bounded counter-sway.
- Support-hand IK: target follows the moving weapon grip marker through aim, fire and reload so the wrist remains attached to the weapon pose.

The second-order response solves, for a locally constant target:

x'' + 2*zeta*omega*x' + omega^2*(x-target) = 0, where omega = 2*pi*f.

The implementation uses the closed-form discrete solution for the critical and under-damped cases; it does not use explicit Euler integration. The reload timeline and event thresholds are quantized to a 10 ms grid and advanced in WeaponController.Update rather than a coroutine. This keeps ammo commit, weapon mechanism pose, recoil root and IK target inside one deterministic pre-RigBuilder frame phase. The reload duration remains based on WeaponDefinition.ReloadSeconds and the existing physiology/fatigue penalty. Magazine ammo is committed once at the profile's insertion threshold; Breach12 commits each shell at its own marker.

## Validation and release limitations

The code-level contract checks verify package pinning, actor wiring, all six mechanical profiles, the source GLB node names, spring/IK math hooks and phase-driven reload. The Unity EditMode tests cover the second-order spring, target reach annulus, centisecond event grid and profile calibration.

A successful static/Roslyn check is not equivalent to Unity Editor semantic compilation, Animation Rigging playable-graph evaluation, PlayMode hand-contact review, Android IL2CPP or device profiling. The repository currently has no generated Packages/packages-lock.json and no licensed Unity Editor is available in this execution environment. Therefore those runtime/editor/device gates must remain explicitly unverified until the Unity 6000.7.1f1 project is opened and tested on a licensed runner/device.

## References

- Unity Animation Rigging package 6.7.0: https://docs.unity.com/en-us/engine/6000.7/manual/packages-list/packages-all/pack-core/com-unity-animation-rigging
- Unity 6.7.0 API: https://docs.unity3d.com/Packages/com.unity.animation.rigging@6.7/api/UnityEngine.Animations.Rigging.TwoBoneIKConstraint.html
