# DEAD-EARTH — Vertical Slice Execution & Quality Plan

This is a dependency-ordered production plan. A design document or mockup is not a playable feature.

## 0. Repository and Unity project integrity (P0)
- Reconfirm whether the full Unity project is present: Assets, Packages/manifest.json, ProjectSettings/ProjectVersion.txt, scenes, prefabs, .meta files, test assemblies and build workflow.
- Pin Unity Editor and package versions; validate .gitignore and LFS policy.
- Audit existing combat scripts and every serialized reference before activation, replacement or removal.
- Keep feature branches and reviewable PRs; do not claim compilation, tests or Android build without logs.

## 1. Runtime contracts (P0)
- App flow: one persistent owner; guard duplicate scene loads; recover load failure; restore timeScale on every exit.
- Input: one action source; distinct pointer ownership for movement, camera look, aim, fire and UI; release on cancel/focus loss/disable. Scanner/dialogue/pause capture input without world leakage.
- Camera: stable third-person follow, collision handling, sensitivity and shoulder/aim mode; avoid camera clipping and motion sickness.
- Combat: one damage pipeline, explicit health ownership, validated weapon/ammo data, deterministic reload state, fire-rate limits, hit feedback and configurable aim assist.
- AI: explicit patrol/alert/search/attack/return states; readable perception and attack telegraphs; bounded search; no unfair spawn or unavoidable damage.
- Save: versioned DTO, validated IDs, temp write + flush + atomic replace; retain last known-good backup.
- Mission progression: idempotent objectives/checkpoints and stable IDs; no duplicate rewards after reload.

## 2. Chapter 01 greybox (P0)
- One compact coastal-to-forest route, three landmarks, one optional cache, one checkpoint and one clear extraction/exit.
- Cinematic helicopter insertion / crash is skippable on replay and gives control back predictably.
- Teach movement/camera/interaction before first encounter; introduce aim/fire/reload/cover with safe enemy count and visible cover.
- One patrol encounter supports direct combat and a viable flank / stealth route; stealth failure transitions into playable combat, not a hard fail.
- Echo Trace reveals one radio contradiction and a tactical clue; cancel/retry/replay without duplicate rewards.
- One untimed survivor or squad trust choice changes a later line or support state.
- Finish with a short forest escape and reliable checkpoint.

## 3. Combat UI and mobile UX (P0)
Screens/states: main menu, chapter card, gameplay HUD, aim mode, reload feedback, interaction prompt, Echo Trace scanner, dialogue choice, journal/evidence, pause/settings, checkpoint / mission summary.
- HUD: health, ammo/magazine, weapon state, objective, interaction, pause; optional threat indicator only when diegetic and readable.
- Controls: left movement zone; right look zone; configurable aim/fire/reload/interact; no overlapping hitboxes; left-handed preset.
- Touch targets >=48dp where feasible; safe areas/notches; sensitivity; scalable text; subtitle backgrounds; reduced camera shake and motion.
- Persian shaping/RTL with punctuation, mixed Latin, numbers and long dialogue must be tested; right alignment alone is not RTL.

## 4. Art, animation and sound (P1)
Greybox before detailed art. Hero: idle, walk, jog, sprint, stop, turn, aim, fire, reload, hit reaction, crouch/cover if supported, interact and recovery. Environment: wet shore, wreckage, forest path, cover props, radio / Echo Trace evidence, low-cost fog/rain. Audio communicates weapon state, incoming threat, radio anomalies and objectives; critical cues have subtitle / visual equivalents.
Track asset source, license, format, texture size, LOD and collision. Generated media is concept until inspected, optimized and approved.

## 5. Test and performance gates (P0/P1)
EditMode: save migration, weapon/ammo validation, damage boundaries, mission idempotency, evidence insertion, localization key validation.
PlayMode: boot/menu/new game/continue/pause/background/resume/force-close; input pointer ownership; aim/fire/reload; damage/death/checkpoint; AI perception and state transitions; Echo Trace cancel/retry; branch completion.
Android: install/launch, safe area, left/right-handed touch, 30-minute soak, thermal/frame-time/memory/audio focus.
30 FPS sustained is a target until measured. Every run records device, OS, Unity version, build hash, graphics preset, ambient temperature and duration.

## Dependency gates
Complete Unity project → core input/camera/combat contracts → one enemy/one weapon greybox → Chapter 01 loop → Echo Trace + journal → trust choice → art/audio → localization/accessibility → automated tests → Android build and device QA.
