# Stability & Modernization Pass

Branch: `codex/stability-modernization-2026-12`  
Base: `main`

This pass is additive: it keeps the existing campaign, combat, stealth, save, input and narrative systems. It does not remove game features or replace the project direction.

## Changes in this pass

- **Health safety:** damage and healing now reject NaN/infinite values before they can corrupt the health state.
- **Enemy perception and combat:** perception/fire raycasts now use a reusable non-alloc buffer and ignore the enemy's own colliders. This prevents a character's own collider from hiding the player or absorbing its shot.
- **Enemy navigation:** investigation and patrol recover when a NavMesh path is absent, rather than waiting forever for a remaining-distance value.
- **Enemy feedback:** attack wind-up cancellation remains centralized, and rotation uses frame-rate-independent exponential smoothing.
- **Documentation:** this record distinguishes source-level improvements from engine/device validation.

## Intentionally not changed

- Unity editor baseline, URP package versions, campaign IDs, save schema, mission content and existing player/combat tuning.
- The legacy input bridge remains available. Moving to the new Input System requires Editor-generated action assets and a tested migration; changing the manifest alone would leave touch/keyboard bindings incomplete.
- No scenes, prefabs, serialized assets, missions, weapons, enemies or narrative content were deleted.

## Validation boundary

These are source changes committed through GitHub. The connected GitHub tools do not run the Unity Editor, bake NavMesh data, execute PlayMode tests, build IL2CPP, or install an APK on a physical Android device. Those gates remain required before calling this release-ready.


## Follow-up — weapon reliability and indie workflow patterns

- Weapon raycasts now filter the complete configured owner hierarchy (with an explicit owner override) rather than only the weapon object's subtree, reducing self-hits when the weapon is mounted under a player rig.
- Aim spread is applied in camera-local space for more consistent aiming across camera orientations.
- Impact feedback can use the existing `DeadEarth.Utilities.ObjectPool`; the original instantiate/destroy path remains as a fallback when no pool is assigned.
- Reload audio is stopped when the weapon component is disabled.
- Added `Documentation/INDIE_DEVELOPER_PATTERNS.md` summarizing practical patterns from small Unity projects: data-driven definitions, small systems, mobile-first feedback, pooling, vertical-slice validation, and honest feature status. No third-party code or assets were copied.

### Validation boundary

The updated source and documentation were committed and re-read through GitHub. The owner-root assignment and optional impact-pool wiring still need to be configured and exercised in the Unity Editor. Unity compilation, EditMode/PlayMode tests, Android IL2CPP build, and device profiling remain unrun.

- Delayed impact-effect release is now owned by the pool itself, so disabling the weapon component cannot strand an active pooled effect. A pool can be assigned without duplicating the impact prefab reference.


## Follow-up — portrait mobile controls, movement feel and enemy tuning

- Added a mobile-only portrait orientation lock; desktop/editor orientation is untouched.
- Added pointer-safe action-button, analog joystick and look-drag components. UI touches no longer also become raw movement/look touches; separate fingers can move, aim/fire and drag the camera.
- Added persistent HUD layout items with drag/scale support, edit-mode controller and reset support. Scene buttons still need to be connected in the Unity Editor.
- Player speed now scales with joystick travel, allowing a very small push to walk and a deeper push to run without relying only on a sprint toggle.
- Reduced default camera look sensitivity and weapon recoil for more controllable mobile aiming.
- Increased EnemyCombatBrain's default sight/memory/combat response and added an enemy-only health multiplier. This multiplier does not change player health.
- Added `Documentation/MOBILE_CONTROLS_AND_HUD_SETUP.md` with exact scene wiring and device QA steps.

### Not yet completed

- Existing scene/prefab UI wiring, settings-screen integration, enemy spawn-count changes and serialized enemy health overrides still require the complete Unity project assets. No spawn points or missions were deleted or fabricated.
- Unity compilation, PlayMode tests, NavMesh validation, Android build and real-device QA have not been run. Verify all new components and pointer behavior in the Unity Editor before shipping.
