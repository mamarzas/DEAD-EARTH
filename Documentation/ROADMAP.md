# Roadmap

## Runtime foundation
- [x] Third-person CharacterController movement and camera-relative steering
- [x] Orbit camera with basic obstruction handling
- [x] World interaction probe and interface
- [x] Shared mobile input service connected to player, camera, and interaction
- [x] Inventory, quest, dialogue, day/night, pooling, and abstract character runtime modules
- [x] Versioned JSON save data with backup recovery path
- [x] Campaign save schema v2 with backward-compatible v1 loading
- [ ] Unity scene, prefab, UI, and ScriptableObject asset wiring

## Playable vertical slice
- [ ] Island graybox, landmarks, lighting, and navigation bake
- [ ] Player animations, camera tuning, and mobile HUD/virtual controls
- [ ] Interactable notes, doors, and story objects
- [ ] Inventory and quest UI with persistence integration
- [ ] Dialogue UI, subtitles, and branching narrative content
- [ ] Non-combat companion navigation and authored encounters

## Content and release quality
- [x] Five-chapter / fifteen-mission narrative catalog and stable objective/choice IDs
- [x] Campaign progress runtime, evidence scoring, radio-beat persistence and ending resolver
- [ ] Build all chapter scenes, encounters, authored dialogue presentation and environmental storytelling
- [ ] Music, ambience, voice, subtitles, and accessibility
- [ ] EditMode/PlayMode tests and save migration tests
- [ ] Unity Editor compilation and scene validation
- [ ] Android device profiling, build validation, and release signing

Status: campaign content and progression code are now authored, but this repository is still not a playable game build. Unity scenes, prefabs, serialized assets, UI wiring, dialogue/audio presentation, automated tests, compilation and Android validation remain outstanding. Unity scenes, assets, UI wiring, automated tests, and Android validation remain outstanding.
