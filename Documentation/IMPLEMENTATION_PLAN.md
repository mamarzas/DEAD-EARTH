# Implementation plan, dependencies and acceptance

## Milestones
### M1 — Product shell (current commit)
- App state machine and boot/intro routing.
- Offline settings persistence.
- Main menu action adapter.
- Quest, dialogue and non-combat inventory data/runtime models.
Acceptance: scripts compile in supported Unity Editor; boot reaches menu; settings survive restart; invalid save falls back safely; quest/dialogue tests pass.

### M2 — Real UI and scenes
- Create Boot, MainMenu, Prologue, Chapter01, Credits scenes.
- Build reusable Canvas prefabs, safe-area fitter, modal/confirmation/toast.
- Wire buttons and back stack; implement Continue disabled state.
Acceptance: all screen-flow paths traversable with touch; no dead-end/back-stack bug.

### M3 — Narrative vertical slice
- One 15–20 minute chapter slice with 3 exploration objectives, 2 NPC conversations, 5 discoverable journal records, 1 environmental puzzle, checkpoint and chapter summary.
Acceptance: full loop playable offline; all progression survives app force-close at checkpoint.

### M4 — Content and polish
- Five chapters, localization, original art/audio, intro cinematic and external trailer.
- Accessibility, input remapping, graphics presets and settings UI.
Acceptance: content checklist signed; no missing localization keys; all cinematic content skippable.

### M5 — Android release candidate
- Android build pipeline, device matrix, profiling, crash/thermal/memory checks.
Acceptance: no blocker/high bugs; 30 FPS target sustained in representative scene on agreed minimum device; load and save reliability verified.

## Suggested project structure
Assets/
  Art/{Characters,Environment,UI,Icons,VFX}
  Audio/{Music,SFX,Ambience,Voice}
  Cinematics/{Intro,ChapterTransitions}
  Data/{Chapters,Quests,Dialogues,Items,Localization}
  Prefabs/{App,UI,Player,NPC,Interactables}
  Scenes/{Boot,Menus,Chapters}
  Scripts/{App,Camera,Input,Interaction,Inventory,Player,Progression,Save,Settings,Story,UI}
  Tests/{EditMode,PlayMode}
Documentation/
ProjectSettings/
Packages/

## Required tests
- Settings: clamp bounds, serialize/deserialize, default fallback, persistence.
- Save: empty/corrupt/older-version payload, valid checkpoint, scene fallback.
- Quest: duplicate start, missing IDs, progress monotonicity, completion idempotence.
- Dialogue: empty sequence, advance to end, null event at end.
- Inventory: capacity, invalid counts, stack limit, removal, no negative values.
- Flow: duplicate bootstrap singleton, pause/resume timeScale, scene load resets timeScale.
- Device: Android back behavior, safe areas/notches, 30/60 cap, background/foreground save, low-memory scene transition.

## Performance targets (provisional; validate on hardware)
- 30 FPS baseline on minimum agreed mid-range device; optional 60 FPS.
- Keep gameplay memory budget and texture sizes per device profile; use ASTC where supported with fallback.
- Prefer baked lighting, occlusion/LOD, pooled transient objects and async scene loading.
- Avoid allocations in per-frame Update; profile CPU/GPU/GC on device, not Editor alone.
- No network requirement; no analytics SDK by default.

## Release gates
1. Unity compile clean.
2. EditMode + PlayMode tests pass.
3. All screens reachable and reversible.
4. Offline cold-launch and resume pass.
5. Device profiling and thermal soak pass.
6. Privacy, permissions, store listing and age-rating review complete.

No Unity Editor compilation, Android APK build, or physical-device performance test is represented as completed by this repository commit.
