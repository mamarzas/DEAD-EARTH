# Implementation plan, dependencies and acceptance

## M1 — Project and source audit (P0)
- Confirm complete Unity project, Editor version, packages, scenes, prefabs and serialized references.
- Inventory existing movement, camera, mobile input, weapon, health, enemy AI, save and UI systems.
- Identify duplicate ownership, missing scripts and unsafe event lifecycles before changing runtime code.
Acceptance: source map and dependency audit reviewed; no destructive cleanup based on filenames alone.

## M2 — Combat-ready runtime contracts (P0)
- Single app-flow owner; deterministic scene transitions and timeScale recovery.
- Single input action source with isolated movement/look/aim/fire/reload/UI pointer ownership.
- Stable third-person camera with collision, aim mode and sensitivity.
- One damage pipeline; explicit health owner; validated weapon/ammo data and reload state.
- Save DTO versioning, atomic writes, backup recovery and stable checkpoint IDs.
Acceptance: compile clean; unit tests for save, damage bounds, ammo and mission idempotency.

## M3 — First playable mission (P0)
- Ajax movement and camera, one weapon, one enemy archetype, one coastal-to-forest route.
- Tutorial teaches movement and interaction before introducing aim/fire/reload and cover.
- One encounter with direct and flank/stealth options.
- One Echo Trace clue, one dialogue exchange, one meaningful survivor/squad choice.
Acceptance: complete offline loop to checkpoint; no softlock after pause, scene exit or reload.

## M4 — UX, story and polish (P1)
- Gameplay HUD, scanner, journal, dialogue, pause/settings and mission summary.
- Cinematic insertion/crash, radio direction, original character performances and environment kit.
- Persian RTL, English fallback, subtitles, reduced motion and left-handed controls.
Acceptance: all strings resolve; all critical audio cues have visual/subtitle equivalent; all cinematic transitions skippable on replay.

## M5 — Campaign expansion (P2)
- Expand chapters, squad behaviors, additional weapon classes, advanced enemies, boss encounters and branching endings only after slice validation.
Acceptance: each new system has a test plan, content budget and device performance evidence.

## M6 — Android release candidate (P0/P1)
- Build pipeline, device matrix, profiling, crash/thermal/memory checks and store readiness.
Acceptance: no blocker/high bugs; 30 FPS target sustained on agreed minimum device; save/load reliability and lifecycle verified.

## Suggested project structure
Assets/
  Art/{Characters,Environment,UI,Icons,VFX}
  Audio/{Music,SFX,Ambience,Voice}
  Cinematics/{Intro,ChapterTransitions}
  Data/{Chapters,Quests,Dialogues,Items,Weapons,Enemies,Localization}
  Prefabs/{App,UI,Player,NPC,Enemies,Weapons,Interactables}
  Scenes/{Boot,Menus,Chapters}
  Scripts/{AI,App,Camera,Combat,Input,Interaction,Inventory,Player,Progression,Save,Settings,Story,UI}
  Tests/{EditMode,PlayMode}
Documentation/
ProjectSettings/
Packages/

## Required tests
- Save: empty/corrupt/older-version payload, valid checkpoint, scene fallback.
- Combat: damage boundaries, fire-rate clamp, ammo/reload, death/recovery.
- AI: perception, alert/search/attack/return, line-of-sight and reset.
- Input: multi-touch ownership, cancel/focus loss, aim/fire overlap, left-handed layout.
- Mission: duplicate objective, checkpoint reload, evidence idempotency, choice persistence.
- Flow: duplicate bootstrap, pause/resume, scene transition, app background/foreground.
- Device: Android back behavior, safe areas/notches, 30-minute soak, thermal/frame-time/audio focus.

## Performance targets (provisional; validate on hardware)
- 30 FPS baseline on minimum agreed mid-range Android device; optional 60 FPS.
- Baked lighting, LOD/occlusion, bounded particles and pooled transient effects.
- Avoid allocations in per-frame Update and synchronous asset loads during combat.
- Profile CPU/GPU/GC on device, not Editor alone.

No Unity Editor compilation, Android APK build, or physical-device performance test is represented as completed by this documentation change.
