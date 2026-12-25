# DEAD-EARTH Asset and Data Integration — Design Spec

**Date:** 2026-12-25  
**Target:** Unity 6000.7.1f1 / URP 17.7.0 / Android / offline single-player  
**Canonical project:** repository root only

## Goal

Create a traceable, non-destructive pipeline that takes every incoming model, texture, audio package and archive through explicit provenance, technical, Unity-import, prefab, scene, runtime and Android acceptance gates, while auditing existing campaign, model, audio and Unity metadata dependencies.

## Product constraints

- Preserve the approved Ajax protagonist and all existing stable gameplay/save identifiers.
- Keep the root Unity project as the only active game project. Nested project snapshots and FieldPlayer are reference material, not merge targets.
- Chapter 01 is the first release-quality vertical slice; only missions 01-01 through 01-03 are currently connected to playable campaign flow.
- Use the existing glTFast 6.21.0 import path and existing FieldModels resource loader. Do not introduce a second runtime model-loading system.
- Keep source files under domain-specific `Assets/ArtSource/`; runtime-loadable prefabs/payloads belong under their documented `Assets/Resources/` paths.
- Do not create Unity `.meta` GUIDs, package locks or generated ProjectSettings files by hand.
- Never promote an asset solely because its filename looks useful. Rights, scale, orientation, geometry, UVs, material channels, rig, animation, collision, LOD and Android budget must be reviewed.
- Never replace existing models or delete a duplicate-looking payload without a verified content/hash and dependency review.

## Asset lifecycle

Each asset has one explicit state:

1. `QUARANTINED` — source/rights or archive safety not established.
2. `SOURCE_STAGED` — immutable original in a domain-specific source folder with attribution recorded.
3. `UNITY_IMPORTED` — imported by Unity 6000.7.1f1; Unity-generated metadata committed.
4. `MODEL_AUDITED` — scale, axis, pivot, bounds, topology, UVs, materials, textures and animation reviewed.
5. `PREFAB_VALIDATED` — native prefab, rig/collider/LOD/material and structural checks pass.
6. `SCENE_PLACED` — placement reviewed against authored level design and traversal.
7. `RUNTIME_CONNECTED` — stable runtime IDs, loader mapping and gameplay behavior connected.
8. `ANDROID_VERIFIED` — representative device profiling, visual review and interaction QA pass.

States cannot be skipped. Source staging is not runtime integration.

## Domain destinations

- Character sources: `Assets/ArtSource/Characters/<candidate>/`; approved native character prefabs: `Assets/Resources/Models/Imported/Characters/<Name>.prefab`.
- Weapon sources: `Assets/ArtSource/Weapons/<candidate>/`; approved native weapon prefabs: `Assets/Resources/Models/Imported/Weapons/`.
- Red Bay environment/prop sources: `Assets/ArtSource/RedBay/Props/<candidate>/`; generated prefabs under `Assets/Generated/RedBay...`; scene placement only through an approved builder or authored scene change.
- Existing custom world models remain in `Assets/Resources/Models/*.bytes` unless an explicit migration is reviewed.
- Audio runtime assets belong under `Assets/Resources/Audio/DEAD-EARTH_AUDIO/` and must resolve through `audio_manifest.json`.

## Acceptance requirements

### Character models
Require a real skeleton and skin weights, humanoid mapping, scale and forward-axis validation, bind-pose and deformation checks, required animation clips, weapon mount/grip compatibility, face/gear identity review, UV/PBR validation, mobile texture budget and LODs. Human skin work must preserve pores, natural redness, minor blemishes, scars and roughness; no beauty smoothing or retouching.

### Props and weapons
Require measured real-world dimensions, pivot, orientation, material-channel mapping, collider behavior, triangle/vertex budgets, actual geometry LODs, animation timing and gameplay attachment points where relevant. A prop with no gameplay contract remains visual-only.

### Audio
Require source rights, 48 kHz source verification, clipping/peak and loudness checks, audible attack and release, click-free endings, loop seam checks, correct bus/spatial metadata, and human listening. Missing manifest paths must not be hidden by silent or arbitrary placeholders.

### Archives
Inspect before extraction. Reject path traversal, symlinks/special files, encrypted entries, duplicate/case-colliding normalized paths, oversized entries, excessive compression ratios and unsafe nested archives. Extract only to isolated temporary storage; preserve original archives and SHA-256 provenance. Never wholesale-merge a project snapshot over the canonical root.

### Repository data and references
Validate JSON syntax, stable mission/objective/evidence IDs, mission-to-scene mappings, model references in Landing data, audio-manifest resource resolution, unique Unity GUIDs, core `.meta` presence, build-scene GUID references, prefab/scene script references and project reproducibility. Repairs must preserve IDs and existing save compatibility.

## Current phase decision

Three incoming GLBs with embedded Sketchfab CC-BY 4.0 attribution metadata are source-staged in domain-specific `Assets/ArtSource/` locations. They remain `SOURCE_STAGED`; none has been imported, prefab-baked, placed or connected to runtime. The purpose-built BLACKTIDE Scout model is ready in the connected Creations3D workspace, but its binary is not staged in the repository. All other unlicensed or role-unclear uploads remain quarantined or blocked. The repository audit records current unresolved dependencies and the Unity Editor work still required.

## Definition of done

An asset is production-integrated only after its lifecycle reaches `ANDROID_VERIFIED`. The repository audit is complete only when all static validators pass, missing core metadata and unresolved dependencies are repaired without fabricating Unity data, and the pinned Unity Editor completes import/compile, EditMode/PlayMode and Android build checks. Device/visual/audio QA remains a separate human acceptance gate.
