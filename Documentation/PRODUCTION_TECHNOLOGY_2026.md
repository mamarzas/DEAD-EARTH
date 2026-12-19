# DEAD-EARTH — Production Technology & Delivery Plan (2026)

## Decision summary
DEAD-EARTH is an offline, single-player, third-person Android action game. The right production strategy is a stable Unity LTS baseline, a small modular C# runtime, a tightly scoped vertical slice, and automated validation from the first real Unity project commit. Do not adopt a fashionable framework merely because it is new.

### Locked baseline
- **Editor:** Unity 6.7.1f1 LTS (6000.7.1f1) pinned in ProjectSettings/ProjectVersion.txt.
- **Rendering:** Universal Render Pipeline (URP), with a mobile-first quality profile. Add the exact URP package version through this pinned Editor's Package Manager and commit the generated manifest/lock file; do not hand-type a guessed package version.
- **Input:** Unity Input System. In Unity 6.7 it is part of the Editor's core package set; author action maps for Gameplay, UI, Vehicle (future), and Debug. Keep touch and keyboard/gamepad bindings on the same actions.
- **Gameplay architecture:** plain C# services and focused MonoBehaviours; ScriptableObjects for authored definitions; stable string IDs for save-facing narrative content. Keep the existing runtime modules until a measured issue justifies replacing them.
- **Runtime UI:** use uGUI for the first gameplay HUD and touch controls to minimize integration risk with the existing scene-oriented gameplay code. Evaluate UI Toolkit for menus/journal only after the vertical slice is playable.
- **Content delivery:** local scenes and serialized assets for the offline MVP. Consider Addressables only when memory/build-size profiling shows a real need for streamed or remotely updated content.
- **Automation:** GitHub Actions for license-free repository checks on every PR, then GameCI EditMode/PlayMode tests and Android development builds when Unity license secrets and actual scenes are present.
- **Performance:** profile on the minimum supported Android device. Treat 30 FPS as the baseline target, not a proven result; use device tiers and adaptive quality only after profiling.

## Why this is the modern fit
Unity's official release guidance recommends LTS for productions that need a stable release line. Unity 6.7 LTS is the current LTS release as of December 2026; 6.7.1f1 is the latest patch available on December 19, 2026 and adds Project Auditor capabilities that help identify migration risks ahead of the Unity 7 CoreCLR transition. This makes 6.7 LTS a better production lock than chasing an Update release or prematurely migrating to Unity 7.

GameCI documents the established GitHub Actions path for Unity: run EditMode/PlayMode tests and produce platform builds, with a Unity license supplied through repository secrets. The repository workflow now prepares those gates without pretending a build can pass before scenes, tests, and credentials exist. Unity's own Unity Editor base image and Unity CLI are a newer headless-container option for teams with Build Server licensing; for this repository, GameCI remains the simpler first adoption path.

## Architecture guardrails
1. Keep one owner for app state, scene transitions, pause, and time scale. Avoid duplicate persistent singleton objects.
2. Keep gameplay input device-agnostic: touch, keyboard, and gamepad feed the same Input Actions.
3. Keep campaign state authoritative in the save/runtime layer. UI listens to events and never mutates story state directly.
4. Keep authored content separate from mechanics. Use stable IDs and validate catalog counts/uniqueness in CI.
5. Use additive scene loading only when a real loading/streaming requirement appears. The first slice should favor a deterministic single-scene flow.
6. Do not introduce ECS/DOTS, multiplayer networking, cloud services, remote config, or a plugin-heavy framework for a one-player island slice with a small enemy count.
7. Do not add Cinemachine, Addressables, or third-party dependency versions until a concrete scene/content requirement justifies them and the package compatibility is verified in the pinned Editor.
8. Treat save migration, Android pause/resume, low-memory behavior, and scene reload as first-class test cases.

## Project bootstrap status
This branch adds the pinned Editor version and a valid Package Manager manifest shell. The manifest intentionally has no manually guessed package versions. Open the project with Unity 6.7.1f1, install the Android Build Support module, add URP and any needed packages through Package Manager, then commit the generated Packages/manifest.json and Packages/packages-lock.json.

The repository still needs Unity-generated ProjectSettings, actual scenes, prefabs, input-action assets, serialized content, and automated test assemblies. A package manifest alone does not make the game playable.

## Delivery sequence
### Gate 0 — reproducible project
- Open with Unity 6.7.1f1 and allow project settings/package resolution to complete.
- Add URP using Package Manager; configure a mobile renderer and quality tiers.
- Commit generated package lock and editor settings.
- Install Android Build Support (SDK/NDK/OpenJDK via Unity Hub).
- Run Project Auditor and resolve high-risk findings.

### Gate 1 — playable 15–20 minute vertical slice
- One coastal-to-forest route, one player, no more than two enemy archetypes.
- Touch movement/look/interact, weapon basics, health, checkpoint, pause/resume.
- One Echo Trace, one consequential choice, one radio/dialogue presentation path.
- Save/load and app background/foreground recovery.

### Gate 2 — quality and content pipeline
- EditMode tests for campaign catalog, save migration, objective idempotence, choice resolution, and ending rules.
- PlayMode tests for scene boot, player interaction, checkpoint reload, and campaign progression.
- Android CI development build and artifact upload.
- Device profiling: CPU/GPU frame time, memory, thermal throttling, loading, battery, and touch latency.

### Gate 3 — campaign production
- Expand chapter scenes only after Gate 1 is stable.
- Add authored encounters, animation, cinematics, audio, subtitles, accessibility, and localization.
- Introduce Addressables only if profiling or content operations require them.

## CI and release truth
The workflow .github/workflows/unity-ci.yml always runs the repository invariant audit. Unity tests require UNITY_LICENSE (and the account credentials required by the selected license flow). Android build is additionally gated on the first chapter scene existing. A skipped job is not a passed Unity test or Android build.

Never claim compilation, PlayMode success, a signed release, a stable frame rate, or a bug-free game without the corresponding run logs and device evidence.
