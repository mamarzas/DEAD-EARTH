# Roadmap

## Reproducible Unity project
- [x] Pin Unity 6.7.1f1 LTS editor version
- [x] Add Package Manager manifest shell
- [x] Add license-free GitHub repository invariant audit
- [x] Add gated GameCI EditMode/PlayMode and Android build workflow
- [ ] Open project in Unity 6.7.1f1 and commit Editor-generated ProjectSettings
- [ ] Install URP through Package Manager and commit exact manifest + packages-lock
- [ ] Install Android Build Support and verify a local development build

## Runtime foundation
- [x] Third-person CharacterController movement and camera-relative steering
- [x] Orbit camera with basic obstruction handling
- [x] World interaction probe and interface
- [x] Shared mobile input service connected to player, camera, and interaction
- [x] Inventory, quest, dialogue, day/night, pooling, and abstract character runtime modules
- [x] Versioned JSON save data with backup recovery path
- [x] Campaign save schema v2 with backward-compatible v1 loading
- [ ] Convert shared touch/keyboard/gamepad input to Unity Input System action assets
- [ ] Unity scene, prefab, UI, and ScriptableObject asset wiring

## Playable vertical slice
- [ ] Island graybox, landmarks, lighting, and navigation bake
- [ ] Player animations, camera tuning, and mobile HUD/virtual controls
- [ ] Interactable notes, doors, and story objects
- [ ] Inventory and quest UI with persistence integration
- [ ] Dialogue UI, subtitles, and branching narrative content
- [ ] Non-combat companion navigation and authored encounters
- [ ] Checkpoint, pause/resume, and Android background/foreground recovery

## Content and release quality
- [x] Five-chapter / fifteen-mission narrative catalog and stable objective/choice IDs
- [x] Campaign progress runtime, evidence scoring, radio-beat persistence and ending resolver
- [ ] EditMode tests for catalog, objective idempotence, save migration, choice and ending rules
- [ ] PlayMode tests for boot, interaction, checkpoint reload, and mission progression
- [ ] Unity Editor compilation and scene validation
- [ ] Android device profiling, build validation, and release signing

Status: a reproducible Editor version pin, package manifest shell, and repository CI are now in place. The project is still not a playable game build. Unity-generated settings, URP package lock, scenes, prefabs, serialized assets, automated tests, license secrets, compilation, and Android validation remain outstanding.
