# Red Bay Chapter 01 — Story Landmark Map Integration

**Date:** 2026-12-27  
**Branch:** `feat/red-bay-chapter01-map-integration-20261227`  
**Scope:** editor-time integration into the canonical 1,024 × 1,024 m Red Bay open-world map.

## Implemented in source

The canonical open-world build now invokes `RedBayChapter01MapIntegration.BuildAndInstall` before the full-world NavMesh bake. The integration uses the project's authored Chapter 01 hero-asset builder and places these assets on the terrain sampler used by the world itself:

| Landmark | Local world coordinate | Integration |
|---|---:|---|
| Holding Annex | (8, 164) | Existing authored architectural mesh prefab, LODs and detailed colliders |
| River Cave Mouth | (0, 224) | Existing curved limestone arch prefab; mesh-backed collision leaves the opening uncapped |
| Echo Trace Recorder | (2, 176) | Existing detailed recorder prefab on a newly authored field workbench |

The recorder definition is generated at editor time with stable evidence ID `echo.redbay.signal-anomaly`. Its interaction persists the trace and attempts to complete the existing `forest.trace` objective through `CampaignDirector`; the CampaignDirector remains the only owner of campaign progression. Legacy Echo Trace components with an empty optional `objectiveId` retain their previous behavior.

The field workbench uses the existing shared Red Bay `WeatheredTimber` and `OxideSteel` URP PBR materials. Its colliders are included as non-walkable NavMesh build sources. The recorder's collider now covers its authored 235 mm total height, including the antenna.

## Navigation and traversal decisions

- Deterministic, smoothly blended TerrainPads level the Holding Annex/cage footprint and the cave threshold before the terrain is generated; this limits floating/embedded hero geometry while retaining natural transitions around each pad.
- The Holding Annex terrain footprint is excluded from the terrain NavMesh to prevent duplicate surfaces; its authored concrete foundation/cage pads are supplied as walkable mesh sources.
- Annex walls and attached cage geometry are supplied as non-walkable mesh sources.
- The cave does **not** remove its terrain floor from the NavMesh. Its arch is supplied as a non-walkable mesh source, leaving the tunnel floor available for traversal.
- LOD1 renderers are excluded from NavMesh geometry collection.
- All three story landmarks are parented beneath `RED BAY | Chapter 01 Hero Assets`; the generated group is replaced on rebuild to prevent duplicate instances.
- No mission IDs, patrol IDs, save schema, Ajax assets or chapter boundaries are changed.

## Asset-source boundary

The separate staging repository currently exposes Git LFS pointer text for its binary GLB/ZIP files through the available GitHub connection, not the underlying binary payloads. Those files cannot be imported or validated as 3D assets in this change. The abandoned city street candidate also belongs to the future urban-map intake, not the southern Caspian Red Bay geography, so it is intentionally not forced into Chapter 01. The new implementation uses already-committed, project-authored Chapter 01 meshes and existing Red Bay PBR/prop systems instead.

## Verification status

**Implemented in repository source:** map-builder hook, prefab installation, PBR workbench, evidence/objective binding, pre-bake NavMesh sources, audit checks and source-level regression tests.

**Not verified in this environment:** Unity compilation, prefab generation, saved Scene output, visual inspection, opening-clearance walk test, NavMesh path traversal, Play Mode interaction, Android GPU/memory/frame-time profiling. No connected Unity Editor or Unity runner is available in this session. Run:

1. `DEAD-EARTH/World/Build + Install Red Bay into Chapter 01`
2. `DEAD-EARTH/World/Run Red Bay Production Audit`
3. Walk the cave from both directions; verify the Annex openings and cage gate; interact with the recorder while mission `01-02` is active.
4. Profile the scene on representative Android hardware before release acceptance.

The source-level tests do not substitute for those Unity/device gates.
