# Vertical Slice Runtime Completion — Implementation Record

## Scope

This milestone hardens the source runtime for the approved offline coastal-to-forest slice. It does not claim that Unity scenes, prefabs, serialized assets, UI, audio presentation, or a playable Android build exist.

## Player movement and camera

- Added a short jump buffer and coyote-time window so jump input is not lost on the exact grounded frame.
- Added desktop sprint/jump fallback when the shared input service is absent.
- Added a deterministic movement reset for checkpoint recovery.
- Connected existing look-sensitivity and invert-Y settings to the orbit camera.
- Made camera obstruction radius and minimum distance tunable.

## Checkpoint and recovery

- Extended the existing v2 save payload additively with separate resume-position and checkpoint snapshots, validity flags, scene IDs, and a stable checkpoint ID. The new fields are optional in old JSON; schema v1/v2 data remains readable.
- Added a checkpoint interaction using the existing IInteractable contract.
- Added player checkpoint restoration, app background/quit capture, and same-scene death respawn.
- Movement, weapon firing, and interaction are locked during the respawn delay and restored after health recovery.
- Cross-scene respawn writes the chosen checkpoint as the explicit resume destination before loading the scene, preventing a stale autosave position from overriding the checkpoint. The transition is routed through `GameFlowController`, and a missing flow owner triggers a safe control/health recovery instead of leaving the player permanently locked.
- Chapter changes clear stale position/checkpoint snapshots; mission changes within the same chapter preserve the current scene and checkpoint.
- The player prefab must include HealthComponent, CharacterController, ThirdPersonExplorer, and PlayerCheckpointController. HealthComponent must have destroyOnDeath disabled for this recovery path.

## Tactical stealth and enemy perception

- Added a lightweight local noise-event bus with finite-value and radius validation.
- Player weapon fire emits an authored per-weapon audible radius.
- Walking and sprinting emit separate footstep radii on a cadence rather than every frame.
- Enemies can hear these stimuli, reduce effective range behind an obstruction, cancel a telegraphed attack, and investigate the last known noise position.
- This is a first perception layer, not a finished stealth simulation: animation-driven footsteps, crouch, surface materials, enemy alert sharing, and audio occlusion tuning remain future work.

## Campaign integrity

- Re-entering the current mission no longer clears its completed objective IDs.
- Objective completion guards against malformed mission objective arrays.
- Choices are restricted to their authored mission IDs, preventing out-of-order UI calls from resolving future campaign decisions.
- Mission advancement now reports failure if the next mission could not actually be entered.

## Integration checklist

1. Add PlayerCheckpointController to the Ajax player root.
2. Place CheckpointInteractable on the coastal checkpoint and assign a unique stable ID.
3. Ensure the player has HealthComponent with destroyOnDeath disabled.
4. Bind the checkpoint prompt and activation event to the HUD.
5. Verify the scene names stored by checkpoints match Build Settings scene names exactly.
6. Test death, app background/resume, process termination, and save recovery in Unity before relying on this path.

## Verification status

- Static repository validator: source-contract coverage extended in this change.
- Unity C# compilation, EditMode/PlayMode tests, Android build, and physical-device validation: not yet run.
