# DEAD EARTH — Product, Engineering & Quality Audit

Audit baseline: `feature/modern-combat-foundation`, commit lineage from PR #5.
Scope: every tracked C# runtime file and the current product/architecture/Android documents visible in this repository.
Important: this is a source and repository audit. It is not a Unity compile, Play Mode test, Android build, or physical-device QA report.

## Executive assessment

The repository is a useful code foundation, not a complete game. The largest risks are not a lack of flashy features: they are conflicting product documents, duplicate runtime models, missing Unity project/scene assets, incomplete save-to-gameplay integration, and the absence of an executable test/build pipeline.

The combat prototype and exploration foundation were developed as separate slices. This audit aligns the direction to the intended offline, single-player, third-person cinematic survival shooter. Existing work should be consolidated rather than replaced with a pile of unrelated systems.

## Source audit findings

| Area | Finding | Priority | Action / acceptance |
|---|---|---:|---|
| Compilation | `InventoryModel.cs` declared a second `DeadEarth.Inventory.ItemDefinition`, while `ItemDefinition.cs` already declares that type in the same namespace. This is a duplicate-type compile blocker. | P0 | Removed the duplicate declaration; one authoritative item definition remains. Compile in the actual Unity Editor is still required. |
| New game/save | `DeleteSave` previously removed only the primary JSON. A leftover `.bak` could be loaded on the next launch and resurrect an old run. | P0 | Cleanup now includes primary, backup and temp files; new game refuses to continue if cleanup fails. Verify on device. |
| Scene flow | The app flow could remain in `Loading` after a successful scene load, and had no safe handling for a missing scene/load exception. | P1 | Scene-loaded events now synchronize Boot/Intro/Menu/Credits/Gameplay; load failures return to menu with a diagnostic. |
| Player feel | Movement had no acceleration/deceleration and the exposed jump input was not consumed by the player controller. | P1 | Added acceleration, braking, camera-relative movement, exponential turning and jump-height/gravity handling. Tune in Play Mode. |
| Camera | The mobile input path returned before pitch clamping, allowing unbounded camera pitch. | P1 | Pitch is clamped after all input paths. |
| Weapon raycast | A player-owned collider could be the first raycast hit and block a valid enemy/world hit behind it, even when self-damage was skipped. | P1 | Switched to a fixed-size `RaycastNonAlloc` buffer and selects the nearest non-owner collider. Test layer masks and high-collider scenes. |
| Enemy telegraph | Leaving attack range cleared the wind-up boolean but did not stop the charge VFX/audio. | P2 | Range exit now uses the shared wind-up cancellation path. |
| Inventory | Two inventory implementations existed, and `InventoryService.Add` could partially mutate then return false. | P1 | Removed the unused legacy `InventoryModel`; `InventoryService` is canonical and now preflights capacity so additions are atomic. |
| Quest systems | Two quest models existed in different namespaces, with incomplete objective completion behavior. | P1 | Removed the unused `DeadEarth.Quests` pair; `DeadEarth.Progression.QuestJournal` is canonical and now caps progress and completes objectives/quests deterministically. Save integration and tests remain. |
| Duplicate ownership | Separate `GameState`, `DialogueSequence/DialoguePlayer`, and legacy quest/inventory models overlapped the app-flow, branching-dialogue, and service models. | P1 | Removed the unused duplicate files; `GameFlowController`, `DialogueRunner`, `Progression.QuestJournal`, and `InventoryService` are the intended owners. Confirm no external scene/prefab references in Unity. |\n| Save integration | Save data exists, and Echo Trace IDs are now stored in the save snapshot, but player capture/restore, quest state, inventory state, and checkpoint ownership are not fully wired into a playable scene. | P0 | Implement one checkpoint contract and test cold launch, process death, corrupt primary, backup recovery, and new-game reset. |
| Runtime content | No Unity scenes, prefabs, ScriptableObject content, animation controllers, audio/VFX assets, or Android build configuration are present in the audited tree. | P0 | Create the vertical-slice project content in Unity; code alone cannot make the game playable. |
| Validation | No Unity compile/test/build workflow has run for this branch. The repository does not yet include a complete Unity project manifest and test assemblies. | P0 | Add pinned project/package versions, EditMode/PlayMode tests, build validation and a physical-device test matrix. |

## Product direction: make it recognizably DEAD EARTH

### Signature experience — "Echo Trace" (پژواک)

A handheld field recorder / signal scanner reveals fragments of the island's past at specific locations. The player does not receive a floating quest icon that gives away the answer. Instead:
- The device reacts with restrained sound, waveform movement and directional audio as the player approaches a trace.
- Holding the scan reveals a short spatial reconstruction: a voice fragment, radio burst, machinery sequence or environmental silhouette.
- The player connects evidence in a physical investigation board / journal; conflicting evidence can change a later dialogue choice.
- Some traces are optional and can reveal safer routes, hidden caches, enemy routines or a different interpretation of a character.
- Every trace is authored, replayable and available offline; no generative AI or network call is required at runtime. The first code slice now includes `EchoTraceDefinition`, `EchoTraceInteractable`, and persistent discovered-trace IDs; the actual waveform/transcript UI and authored assets remain to be built.

This is the game's signature mechanic: exploration, narrative, navigation and tactical preparation use the same system rather than four disconnected HUD widgets.

### Combat with intent, not arcade clutter

- Weapon handling: stable camera-relative aim, responsive ADS transition, controllable recoil recovery, per-shot spread bloom, distinct weapon identities, reload timing and clear hit feedback.
- Enemy perception: line of sight, hearing/noise investigation, memory of last known position, readable attack wind-up, disengage/reposition and difficulty-aware accuracy.
- Encounters: deliberate sightlines, cover opportunities, flanking routes, stealth bypasses and multiple viable solutions; not endless waves.
- Audio-first feedback: direction and material of incoming fire, distant patrols, reload state, nearby machinery and environmental hazards should be communicated through sound as well as visuals.
- Combat UI stays minimal: reticle, ammo, health and only the currently relevant action. Avoid permanent floating damage numbers, giant button labels and redundant icons.

### Modern product capabilities worth adopting

1. **Contextual touch UI:** show only actions currently possible; keep controls inside thumb-safe zones and allow left-handed layout, scale and sensitivity changes.
2. **Accessibility as a system:** subtitle size/background, adjustable camera shake, reduced motion, high-contrast interaction prompts, hold/toggle options, remappable controls and clear non-color-only cues.
3. **Offline-first reliability:** no login, no network gate, deterministic local progression, robust save recovery and an explicit manual checkpoint option.
4. **Adaptive performance:** 30 FPS as the stable baseline, optional 60 FPS, quality tiers and thermal-aware reduction of expensive effects. Do not promise 60 FPS on every mid-range phone.
5. **Responsive audio/haptics:** independent music/effects/voice levels, subtle optional vibration for meaningful events, and audio cues that complement—not replace—visual information.
6. **Production observability without tracking players:** development-only performance overlay and local QA logs for frame time, GC allocations, memory, load/save duration and errors. No analytics SDK or telemetry by default.
7. **Content-driven architecture:** ScriptableObject-authored weapons, enemies, quests, dialogue, chapter metadata and interaction traces; stable IDs and versioned save migrations.
8. **Safe navigation:** one authoritative app-flow state machine, modal/back-stack rules, scene-load failure recovery, and no UI state that can trap the player.
9. **Localization-ready UI:** Persian-first RTL shaping and mirrored layout tested with long text, plus English fallback. Right-aligning unshaped Persian text is not enough.
10. **Build discipline:** pinned Unity/editor/package versions, reproducible Android builds, automated source/content checks and release gates.

## Recommended technical direction

- Keep the project offline and single-player. Avoid cloud saves, accounts, remote config, live-service systems and network-dependent AI unless the product direction explicitly changes.
- Use Unity LTS and pin the exact editor and package versions. Unity 6.7 LTS is now available; evaluate it in a separate upgrade branch after a real Unity project manifest exists. Do not silently change editor versions in the middle of gameplay integration.
- Keep URP and device-scaled quality tiers. Test baked lighting and conservative real-time effects first. Newer rendering/texture technologies are options to profile, not automatic wins on every Android GPU.
- Use pooling for frequent transient objects (impacts, shell casings, audio one-shots, UI toasts) after measuring allocation pressure.
- Use Addressables only when the content scale justifies the dependency and loading complexity; async scene loading is still needed for transitions.
- Keep AI decision logic separate from animation and navigation. The Chapter 01 BLACKTIDE review branch adds sound investigation, utility-scored cover/flank and patrol-group radio memory; validate transitions, fairness and performance in Unity before extending to suppression or grenade tactics.
- Make all saveable systems expose versioned plain-data snapshots. Scene objects should not serialize Unity object references into JSON.

## Delivery sequence — quality before breadth

### Gate 0 — Stabilize foundation
- [x] Remove duplicate inventory item-definition declaration.
- [x] Prevent backup-save resurrection when starting a new game.
- [x] Synchronize app state with scene load completion/failure.
- [x] Clamp camera pitch for touch and desktop input.
- [x] Add smoothed player acceleration/deceleration and consume jump input.
- [x] Skip player-owned colliders when resolving weapon hits.
- [x] Stop enemy wind-up feedback when the target leaves range.\n- [x] Add data-driven Echo Trace interaction and persistent discovery IDs.\n- [x] Remove duplicate/unused inventory, quest, dialogue and app-state runtime models.\n- [x] Make inventory additions atomic and quest objective completion deterministic.
- [ ] Unity Editor compile with zero errors/warnings that affect runtime.
- [ ] Add EditMode tests for save, inventory, settings, quest and dialogue invariants.

### Gate 1 — Playable vertical slice
- [ ] Create actual Boot, Menu, Prologue, Chapter01 and Pause scenes.
- [ ] Wire one persistent bootstrap and remove duplicate singleton instances.
- [ ] Wire player, camera, mobile controls, weapon, health, enemy and NavMesh.
- [ ] Add one complete 15–20 minute level loop with checkpoint and one Echo Trace.
- [ ] Connect weapon ammo to inventory and persist chapter/quest/checkpoint state.
- [ ] Add at least one enemy archetype with patrol, hearing, investigation, attack and death states.
- [ ] Add PlayMode tests for the critical loop and scene transitions.

### Gate 2 — Content and identity
- [ ] Five chapters with distinct landmarks, environmental puzzles, optional evidence and meaningful choices.
- [ ] Original environment, character, weapon, UI, sound and music assets.
- [ ] Animation state machines for locomotion, aim, fire, reload, hit reaction, death and interactions.
- [ ] Persian RTL + English localization, subtitles and accessibility settings.
- [ ] No placeholder icons or copied visual identity in release UI.

### Gate 3 — Android release candidate
- [ ] Pin Unity LTS, Android SDK/NDK/JDK and package versions.
- [ ] Development APK on minimum, mid-range and high-end test devices.
- [ ] Profile CPU/GPU/GC/memory/load time/thermal behavior in a real build.
- [ ] 30 FPS sustained baseline in representative worst-case scenes on the agreed minimum device.
- [ ] Verify save recovery, process death, background/foreground, low storage and airplane mode.
- [ ] Signed AAB, store assets, privacy/data-safety review and release checklist.

## Definition of "done"

A feature is not done when a script exists. It is done only when:
1. It compiles in the pinned Unity Editor.
2. It is connected to its real scene/prefab/data dependencies.
3. It passes automated tests for normal, boundary and failure cases.
4. It works with touch on the target Android device.
5. It meets performance and accessibility acceptance criteria.
6. It is documented with setup requirements and known limitations.

## Research references

- Unity 6.7 LTS release and tooling overview: https://unity.com/blog/unity-6.7-lts-is-now-available
- Unity 6 release support and LTS policy: https://unity.com/releases/unity-6/support
- Unity Adaptive Performance CPU/GPU control: https://docs.unity.com/en-us/engine/6000.6/manual/analysis/runtime-performance-scaling/adaptive-performance/performance-optimization-strategies/cpu-gpu-performance-control
- Apple game design guidance on clear controls, haptics and spatial audio: https://developer.apple.com/design/human-interface-guidelines/designing-for-games
- Research review on cognitive accessibility in games: https://link.springer.com/article/10.1007/s10209-025-01231-5
