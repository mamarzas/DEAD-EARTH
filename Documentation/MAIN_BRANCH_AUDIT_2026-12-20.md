# Main branch production audit — 2026-12-20

**Audit baseline:** `main` at `1db33e00ae75c8558ac621904ce466eb662fc7b1` (merge of PR #47)  
**Canonical project:** repository root (`Assets/`, `Packages/`, `ProjectSettings/`)  
**Unity pin:** `6000.7.1f1`  
**Scope:** current `main` source, project layout, CI, existing campaign and production documents. Nested project copies and `FieldPlayer/` were treated as references/separate applications, not as alternative Unity roots.

## Executive verdict

The canonical root project has been recovered and is materially more complete than the earlier repository state: it contains the Unity runtime, campaign data, two bootstrap scenes, character prefabs, test assemblies, model payloads, and a working static repository-validation job.

It is **not yet a verified playable or Android-ready release**. The highest-risk gap is the missing native Unity validation chain: the generated Package Manager lock and complete Editor settings are absent, and the latest GitHub Actions run skipped Unity tests and Android packaging because the runner has no Unity license. Chapters 02–05 also remain authored campaign data rather than playable Unity content.

This audit deliberately separates:
- **Implemented in source:** code, data, tests and build-preparation scripts visible in the repository.
- **Verified by static CI:** Python repository invariants and audit tests.
- **Not verified:** Unity import/compile, EditMode/PlayMode execution, Android build, on-device behavior, visuals, audio and performance.

## 1. Confirmed state of current main

| Area | Evidence on current main | Actual status |
|---|---|---|
| Unity project root | Root contains `Assets/`, `Packages/`, `ProjectSettings/` | Canonical root is established; do not merge nested projects wholesale. |
| Editor/package versions | `ProjectVersion.txt` pins Unity `6000.7.1f1`; manifest declares URP `17.7.0`, Test Framework `1.8.0`, UGUI `2.7.0`, glTFast `6.21.0` | Declared, but package resolution/import is not verified. |
| Scenes and prefabs | `MainMenu.unity`, `Chapter01.unity`; Ajax, Sentry and Warden prefabs | Two small bootstrap scenes and three character prefabs exist. Most Chapter 01 actors/world/UI are composed by runtime code. |
| Runtime | App flow, settings, touch input, player, camera, combat, AI, save, campaign, world streaming and UI code exist | Substantial source foundation; Unity runtime execution remains unverified. |
| Inventory | `InventoryService` is attached to the player; item counts are restored/captured through the save DTO; the medkit path consumes an item | A persisted service exists. A complete player-facing loot/inventory UX and full item-economy loop still need acceptance testing and content integration. |
| Campaign | 5 chapters / 15 missions, 6 choices and authored dialogue data exist | Chapter 01 missions 01-01 to 01-03 are the only currently wired gameplay missions. Chapters 02-05 have no playable Unity scenes/content. |
| Chapter 01 world | `Landing.json` describes 1,703 props, 13 objective targets, 10 enemy spawn entries and 15 sectors | Runtime data and streaming code exist; physical gameplay, navigation and visual behavior still need Unity testing. |
| Enemy art | README and enemy model audit identify only two runtime model families (Sentry and Warden) for the current ten spawn entries | Spawn count is not a distinct, production-ready enemy roster. |
| Tests | EditMode and PlayMode test assemblies are present | Test files existing in Git is not evidence that Unity executed them. |
| Android build tooling | `Assets/Editor/FieldBuild.cs` configures Android IL2CPP/ARM64 and generates URP quality assets | It is a preparation/build script, not a successful APK/AAB or device test. |

## 2. Hard blockers and concrete findings

### P0 — Native project reproducibility is incomplete

The root has `Packages/manifest.json`, but no `Packages/packages-lock.json`. `ProjectSettings/` currently contains `ProjectVersion.txt` and `EditorBuildSettings.asset`, but not the Unity-generated `ProjectSettings.asset`.

Do not invent either generated file by hand. Open the canonical root in the pinned Unity Editor, let Package Manager resolve the actual packages, inspect the generated settings, and commit the Editor-produced files.

**Acceptance:** a clean checkout opens in Unity `6000.7.1f1` without unresolved packages or missing project configuration; the generated lock/settings are committed and reviewed.

### P0 — Current green CI is static-only

The latest run for the main head is GitHub Actions run [50668644320](https://github.com/mamarzas/DEAD-EARTH/actions/runs/50668644320). The repository-invariant/readiness job passed, including whitespace checks, Python tests, enemy asset audit and `validate_repo.py`.

The Unity job also has a green job conclusion, but its actual EditMode/PlayMode test step and Android build step were **skipped**. The run logged the missing Unity license and missing generated project prerequisites. Therefore, this CI result is not a Unity compile, test pass, or Android build.

**Acceptance:** a licensed runner executes all EditMode/PlayMode tests and produces a successful Android development build; test/build artifacts and full logs are retained.

### P0 — Android orientation was configured incorrectly

Before this audit, `Assets/Editor/FieldBuild.cs` set portrait as the default orientation and disabled both landscape rotations. That conflicts with the intended landscape third-person mobile control layout and the open first-playable mobile-controls requirements.

This audit branch changes the build preparation to default to landscape-left, allow both landscape rotations, and disable portrait rotation. It also adds a static regression contract so the configuration cannot silently revert.

**Acceptance:** the preparation step is run in Unity, generated Player Settings are inspected, and the app stays landscape through install, relaunch, pause/resume and device rotation on physical Android devices.

### P1 — Documentation had become factually stale

The campaign integration document still described the repository as having no manifest, Editor version, scenes, prefabs or test assemblies. Those statements no longer match current `main`. This branch updates that boundary to describe the actual root project while preserving the explicit distinction between authored campaign data and playable missions.

Other older production documents should be reconciled as part of the next documentation pass; this audit is the current status source.

### P1 — Gameplay systems exist at different levels of integration

- `CampaignDirector` is the authoritative campaign progression owner and persists mission/objective/choice/evidence state. Do not introduce a second mission owner through `QuestJournal`.
- `QuestJournal` exists as a separate generic quest module but is not part of the current bootstrap path. Only wire it if a genuinely separate side-quest feature is approved.
- `InventoryService` and inventory save arrays exist, but item pickups, the full inventory presentation, consumable rules and the complete survival resource loop still need end-to-end testing and player-facing content.
- Weapon progression and the existing K9/AR-4 flow are represented in code/data; all model/animation/muzzle/audio calibration still needs Editor and device review.
- Chapter 01 uses ten enemy spawn entries but only two distinct runtime enemy model families. Additional models must be imported, licensed, rigged, animated and profiled before the roster is called complete.
- The active input/UI route uses legacy `UnityEngine.Input` and `StandaloneInputModule`; Unity Input System action maps are not currently wired. Keep the existing backend consistent or plan a deliberate migration with tests—do not mix both input paths casually.

### P1 — Repository hygiene and parallel branches need review

The root still contains large uploaded archive files and split ZIP parts, alongside the historical `DEAD-EARTH/` and `IMPORT_EXTRACTED/DEAD-EARTH/` trees. A root entry also appears as a literal directory name beginning `name: Extract ZIP into Repository ...`, with nested workflow-like content. These are repository hygiene issues, but archival material should not be deleted until its retention and recovery purpose is confirmed.

Two open PRs are not safe merge candidates as they stand:
- **PR #36** is reported by GitHub as not mergeable. Its own description identifies unrelated `FieldPlayer/` changes, and its diff includes older versions of core Unity files. Reconcile it against current `main` and split web-app work before considering any Unity-only changes.
- **PR #24** is a draft and reported not mergeable; it proposes a 748-file archive/layout import even though the canonical Unity root is already present on current `main`. Review it against this audit before any merge. Do not use it to overwrite the recovered root.

Continue all new implementation from current `main` only. Do not merge either PR wholesale.

## 3. Prioritized execution plan

### Gate A — Make the root project reproducible (P0)

1. Open the repository root—not either nested copy—in Unity `6000.7.1f1`.
2. Resolve packages with Package Manager and commit the generated `packages-lock.json`.
3. Generate and review `ProjectSettings/ProjectSettings.asset`; explicitly inspect active input handling, landscape orientation, Android identifiers, color space and quality/render-pipeline assignments.
4. Complete a clean import and capture the full Console/compiler log.
5. Repair missing scripts, broken GUID references, package import problems and shader/API errors without weakening regression assertions.

**Done when:** a clean checkout imports and compiles in the pinned Editor with no unexplained errors.

### Gate B — Prove the Chapter 01 vertical slice (P0)

1. Run every EditMode and PlayMode test assembly.
2. Test the complete 01-01 → 01-02 → 01-03 loop, not just individual systems.
3. Exercise movement, camera, aim/fire/reload, enemy detection/search/attack/death, interactions, Echo Trace, choices, mission debrief and checkpoint recovery.
4. Exercise fresh save, valid reload, corrupt primary/backup recovery, new campaign reset, process interruption and app background/foreground.
5. Verify the player can always recover from pause, death, scene transition and failed checkpoint loading.

**Done when:** all tests pass in Unity and a human can complete the Chapter 01 route repeatedly without softlocks or lost progress.

### Gate C — Close gameplay integration gaps (P1)

1. Complete the visible inventory/journal/pickup flow using the existing authoritative services.
2. Ensure every persisted item/weapon/choice/objective change is represented in the corresponding UI and survives reload.
3. Finalize player/enemy animation state coverage, weapon sockets, muzzle/tracer alignment, hit/death feedback, sound fallbacks and subtitle equivalents.
4. Expand enemy model families only after license, rig, animation, LOD, collider and Android-memory checks.
5. Exercise touch pointer ownership, simultaneous movement/look/aim/fire, cancellation, safe areas, left-handed layout and landscape relaunch/resume.

**Done when:** each user-facing system is reachable in the game and has a testable, saved outcome—not merely a code class.

### Gate D — Build and profile Android (P0 before release)

1. Install the matching Android Build Support modules for the pinned Editor.
2. Build an ARM64 IL2CPP development player.
3. Test on at least one lower-tier and one mid-tier physical device.
4. Measure CPU/GPU frame time, GC allocations, memory, draw calls, texture residency and thermal behavior.
5. Verify 30 FPS as a provisional target on the agreed minimum device; do not state a performance target as achieved until measured.

**Done when:** the development build installs, launches, survives lifecycle interruptions, saves reliably and meets the agreed device/performance budget.

### Gate E — Expand the remaining campaign (P2)

Implement Chapters 02-05 as real Unity content: scenes/world layouts, route navigation, enemy encounters, mission props, objectives, dialogue presentation, choices, checkpoints, mission debriefs and acceptance tests. Then run the full 15-mission campaign and verify the three ending conditions.

**Done when:** every authored mission can be started, completed, saved, resumed and meaningfully resolved in the actual game.

### Gate F — Release candidate (P2)

Complete localization/RTL review, accessibility review, visual/audio sign-off, store identity/assets, privacy/data-safety review, signed AAB pipeline, install/update/uninstall testing, crash/soak testing and final release regression.

**Done when:** the release candidate is supported by Unity logs, Android artifacts, physical-device reports and a completed release checklist.

## 4. Rules for future changes

1. Base every new feature branch on the latest `main` and review its diff against the current tree.
2. Treat the repository-root Unity project as the only canonical game runtime.
3. Keep `FieldPlayer/` separate; do not mix web application changes into Unity PRs.
4. Preserve Unity `.meta` GUIDs; never recreate or bulk-copy assets from nested archives without proving provenance and references.
5. Do not mark an authored mission, staged model, static test or skipped workflow as completed gameplay/validation.
6. Do not weaken tests to make CI green. Keep static CI, Unity Editor CI and physical-device QA as separate evidence gates.

## 5. Changes made in this audit branch

- Corrected `FieldBuild.Prepare` to configure landscape orientation and both landscape rotations.
- Added a repository-static regression check for the Android orientation contract.
- Updated the campaign integration document so its project-layout status matches current `main`.
- Linked this audit from the root README.

**Verification boundary:** this branch can run static repository validation in GitHub Actions. It cannot provide Unity Editor compilation, EditMode/PlayMode execution, Android IL2CPP packaging or physical-device evidence from this environment.
