# Chapter 01 Tactical Slice — Integration Readiness

**Integration branch:** `integrate/chapter01-tactical-slice-2026-12`  
**Base:** `main` at `9b0037d11b2beb161d8dfb7fb1d299297e678657`  
**Unity target:** `6000.7.1f1`  
**Date:** 2026-12-20  
**Status:** integrated candidate for review; not merged to `main`; Unity compilation and Android player validation remain gated.

This change set combines the menu/armory, campaign weapon progression, BLACKTIDE tactical AI, Chapter 01 Red Bay outpost, and CC0 weapon/environment import work into one coherent branch. Overlapping runtime files were merged deliberately rather than copying one feature branch over another.

## Eight workstreams

| # | Workstream | Integrated in this branch | Validation boundary |
|---|---|---|---|
| 1 | Command menu / armory | Tactical home screen, command navigation, scrollable weapon cards, locked/equipped states, current loadout and next reward. | PlayMode menu smoke test added; not executed in Unity yet. |
| 2 | Mission-based weapon progression | K9 sidearm is the initial issue; AR-4 is awarded for completing 01-01. Save schema 3 preserves legacy rifles, and numeric mission ordering prevents 01-10 sorting before 01-02. Weapon model name/pose/scale/muzzle calibration fields are wired into the player actor. | EditMode migration/progression/order tests added; not executed in Unity yet. |
| 3 | Tactical enemy AI | BLACKTIDE profiles, campaign scaling, group callouts, sound investigation, suspicion/search states, squad coordination, tactical movement and hit zones are wired into Chapter 01. Ten per-enemy profiles are present. | AI utility/profile/hit-zone EditMode tests added; runtime behaviour needs Unity playtest. |
| 4 | Weapon and environment model pipeline | Eight CC0 weapon GLBs are staged behind glTFast; 15 additional CC0 GLB environment assets are catalogued outside Resources; 17 modular Red Bay FBX pieces and import settings are included. | Weapon GLBs remain intentionally unassigned until grip, shoulder-camera pose, orientation, muzzle and scale are calibrated. |
| 5 | Chapter 01 map quality | A 67-placement communications outpost is loaded from data, with renderer materials, collision meshes and NavMesh sources. Imported legacy props inside its footprint are excluded. | PlayMode checks assert placement/mesh/collider counts; requires real import and NavMesh bake validation. |
| 6 | Animation / combat reactions | Enemy hit location drives differentiated hit-reaction duration; tactical cover/peek/stalk movement feeds animation selection. Existing footstep, jump, landing and weapon feedback remain in the canonical runtime. | Animation clip names, transitions and weapon sockets still require visual QA in the Unity Editor. |
| 7 | Android performance | Outpost renderers/colliders are enabled only in the approach window; Performance quality streams a 5-sector radius instead of 7. Other presets retain the wider radius. Imported weapons can be calibrated per definition instead of one global muzzle offset. | No device profiling has been run; this is a targeted reduction, not a measured FPS claim. |
| 8 | Tests / build gate | EditMode contracts cover save migration, mission order, progression, AI profiles and hit zones. PlayMode coverage includes command-menu navigation, outpost loading, movement, combat and mission flow. | The current CI workflow skips Unity EditMode/PlayMode and Android build when required project-generated files and Unity license are unavailable. A green repository-audit job is not a Unity build. |

## Important integration decisions

### Weapon assets are staged, not falsely marked as finished
The weapon GLBs are not assigned to AR-4 or K9 by guesswork. The runtime now honours `WeaponDefinition.VisualModelName`, local position/euler/scale and muzzle-forward offset when populated. Until each imported weapon has been checked against the third-person shoulder camera, hand mount and muzzle origin, the current authored weapon visuals remain the active defaults. This prevents a visually impressive but unusable weapon from entering the player loadout.

### Enemy roster and BLACKTIDE art direction
The AI work gives the existing ten Chapter 01 enemy placements individual profiles and distinct behaviours. It does **not** create 20 production-ready character meshes. The separate enemy-asset research file recommends keeping BLACKTIDE as a coherent tactical-human family and reserving the free 16-character CC0 zombie pack for a separate infected faction. A shared Humanoid/Mecanim skeleton, animation adapter, prefab contracts, LODs and Android profiling are still required before a 20-model roster can be called complete.

### Chapter 02 content is not a playable chapter
The CC0 kit includes a Chapter 02 Quarantine Docks blockout authoring tool and source assets. Chapter 02 gameplay, campaign mission wiring and a final navigable map are not part of this integration.

## Third-party content / licensing

- Red Bay modular environment FBX files include the project's ModKit CC0 license copy at `Documentation/ThirdPartyLicenses/ModKit-CC0-1.0.txt`.
- The shooter-library GLB collection retains its CC0 1.0 provenance in `Assets/GameArt/CC0ShooterLibrary/README.md`.
- glTFast is declared as `com.unity.cloud.gltfast` version `6.21.0`. Its upstream documentation identifies Unity 6000.0+ as supported. This meets the project's pinned Unity 6000.7.1f1 major line, but the actual package import still needs an Editor run.

## Required local / CI validation before merge

1. Open the canonical repository root in Unity `6000.7.1f1`, allow the Package Manager to resolve the manifest and generate `Packages/packages-lock.json`, then confirm all FBX/GLB importers complete without errors.
2. Save the generated project settings file and confirm the Android Build Support modules (SDK/NDK/OpenJDK) match the pinned Editor.
3. Run all EditMode and PlayMode test assemblies. In particular, verify the armory menu button labels, first-mission unlock, old-save migration, 67-piece outpost integrity, NavMesh connectivity, and AI sound/cover transitions.
4. Build an Android development player; install it on at least one lower-tier Android device and one mid-tier device.
5. Profile CPU/GPU frame time, managed allocations, memory, draw calls, overdraw, texture residency, shader variants and thermal throttling. Check both Performance and Quality presets.
6. Visually calibrate each weapon model (grip, shoulder framing, recoil pivot, muzzle and tracer origin) before adding its `WeaponDefinition` to the unlock catalog.
7. Perform a full 15–20 minute Chapter 01 playthrough; verify objective order, all three missions, save/reload, death/checkpoint, audio/subtitles, enemy progression and ending flow.

## Current hard blockers

- `Packages/packages-lock.json` is absent from the source snapshot and needs Unity Package Manager resolution.
- Unity-generated `ProjectSettings/ProjectSettings.asset` is absent from the source snapshot.
- The GitHub workflow has no usable Unity license configured for this run; Unity tests and Android build are therefore skipped.
- There is no verified APK/AAB or on-device performance report for this branch.

Do not remove these gates or describe the project as Android-ready until those validations actually pass.
