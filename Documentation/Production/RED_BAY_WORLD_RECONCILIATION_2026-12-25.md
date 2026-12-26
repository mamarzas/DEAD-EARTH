# Red Bay Chapter 01 — World Reconciliation and Hero Environment Build

Date: 2026-12-25  
Repository: `mamarzas/DEAD-EARTH`  
Authoring project: [3D Jutsu — Red Bay Chapter 01](https://higgsfield.ai/3d-jutsu/94a3ee55-0eb8-4e21-bf5c-3daa83dce2c4)  
Committed authoring revision: **17**

## Executive result

Red Bay has been advanced from a spatially inconsistent world blockout to a coordinate-reconciled, expanded Blender/GLB authoring scene. The existing 1 km world footprint and story structure were retained. Mission progression, save IDs and mission IDs were not changed.

This is a substantial environment-authoring milestone, **not** a claim that the map is already a production-ready Unity Android level. Unity import, compilation, NavMesh baking, collider authoring, Android build and device profiling remain pending.

## 1. Coordinate contract and spatial reconciliation

The design map uses Unity coordinates with X east, Y elevation and Z north. The authoring scene uses Blender X east, Y north and Z up.

- Canonical scene conversion: `Blender (X,Y,Z) = Unity (X,Z,Y)`.
- The original 1024 m terrain mesh was centered around Blender northing 0; the design map's terrain extent is northing -60 m to +964 m.
- The entire pre-existing scene was translated +452 m along Blender Y to align the terrain footprint with the authoritative map extent.
- Individual story landmarks were then reconciled against the design layout. This was not treated as a single global translation because the old POI placements were internally inconsistent.
- Catalog glTF import has a separate handedness conversion: glTF positive Z north maps to Blender negative Y. Imported catalog roots were explicitly corrected into the scene's positive-north coordinate frame.

### Canonical landmark anchors

| Landmark | Canonical X | Canonical northing |
|---|---:|---:|
| South landing / spawn | 0.0 m | 0 m |
| Relay hut | 3.0 m | 73 m |
| Communications outpost | -10.0 m | 130 m |
| Eldraski holding annex | 8.0 m | 164 m |
| River cave / extraction | 0.0 m | 224 m |
| River crossing | 90.0 m | 455 m |
| Watchtower | 285.0 m | 670 m |
| Radar ridge | 365.0 m | 825 m |
| Fisherman's Cove | -350.0 m | 150 m |
| Salt wreck | -430.0 m | -15 m |

The terrain world bounds now read X [-512, 512] m and northing [-60, 964] m. Elevation bounds are approximately -2.97 m to 21.81 m.

## 2. Terrain, coast and biome

- Terrain resolution increased from 65 × 65 vertices to **257 × 257 vertices**, yielding **65,536 quads**.
- Added deterministic, low-amplitude multi-frequency relief while preserving the authored mission pads and route layout.
- Added a physically based terrain material with multi-scale noise and bump detail.
- Added a separate Caspian beach sand PBR material and a water PBR material.
- Added sculpted south and west intertidal profiles with irregular shoreline edges.
- Re-established the south and west Caspian water surfaces at the 1.75 m datum.
- Added a Hyrcanian understory and tree-density pass:
  - **1,055 tree instances** across Fagus orientalis, Carpinus betulus and Alnus subcordata families.
  - **380 fern instances**.
  - **181 shrub instances**.
  - **35 additional riverbank stones** in addition to the existing bespoke geology set.
- Added overcast Caspian sky authoring, three low-density atmospheric fog volumes, and five review cameras.

Vegetation is procedurally instanced from shared mesh datablocks. It is not photogrammetry or a scanned-asset replacement. Unity GPU instancing, LODGroups, occlusion and distance culling still require native implementation and profiling.

## 3. River and playable routes

- Added a terrain-conformed main river channel and a cave tributary.
- Added wet-silt bank ribbons and riverbank stone dressing.
- Added a bridge support system, guard posts and handrails at the River Crossing.
- Replaced the former placeholder route with the canonical mission-spine control points.
- Primary route: **15 authored waypoints**, measured 3D polyline length **302.84 m**.
- Added terrain-conformed trail meshes for:
  - Main story corridor.
  - Fisherman's Cove access.
  - West and east forest flanks.
  - North ridge route.

The main route length is measured along the authored polyline; it is not the endpoint-to-endpoint straight-line distance.

## 4. Mission contract preservation

The scene now contains explicit authoring markers sourced from `Assets/Resources/Landing.json`:

- **13/13 stable objective IDs** represented.
- **17/17 stable enemy patrol IDs** represented.
- **34 patrol endpoint markers** (A/B for each enemy entry).
- Player spawn marker at the canonical south landing.

The objective IDs are:
`shore.radio`, `shore.medkit`, `shore.cache`, `shore.reach_relay`, `forest.map`, `forest.patrol`, `forest.disruptor`, `forest.free_eldraski`, `forest.trace`, `escape.smoke`, `escape.cave`, `escape.scout`, `escape.extract`.

The enemy patrol IDs are:
`beach.a`, `beach.b`, `beach.c`, `beach.d`, `ridge.a`, `ridge.b`, `station.a`, `station.b`, `station.c`, `station.d`, `forest.a`, `forest.b`, `river.a`, `river.b`, `river.c`, `river.d`, `river.e`.

These are authoring markers and metadata. They do not replace the runtime mission system and do not alter `CampaignDirector`, `AdventureSaveSystem`, `GameFlowController`, stable save keys or mission progression.

## 5. Hero environment replacements

Ten former solid blockout meshes were retained hidden for recovery and replaced by additive hero geometry:

1. Communications outpost — segmented shell with real door/window apertures aligned to existing details.
2. Generator room — service shell, louver bank and exhaust hood.
3. Eldraski holding annex — segmented shell with observation-window openings.
4. Relay hut — weathered timber/metal hut, roof ribs, door and window.
5. Fisherman's house — weathered timber/stone shell and damaged gable roof.
6. Net drying shed — open timber frame and partial corrugated roof.
7. Salt wreck — broken open hull shell with two damage gaps and exposed ribs.
8. Helicopter crash — open cabin shell, cockpit fragments, rotor, skids and scattered debris.
9. Watchtower — exposed steel support frame and cross-bracing.
10. Radar ridge — control bunker shell with windows, vents and service platform.

Additional story-specific assets include a fishing skiff, net racks, crab traps, fish crates, a 6.2 m parabolic radar reflector, cave entrance arch, tunnel lining, reinforcement ribs, cable trays, practical luminaires, jammer equipment, Echo Trace console, smoke case, scout beacon and extraction flare stand.

## 6. Curated catalog assets

Two curated catalog assets were imported as environmental dressing:

- Mossy Boulder — placed at the river crossing east bank.
- Driftwood Snag — placed at Fisherman's Cove.

The catalog importer did not expose license metadata in the returned scene object. Their catalog terms must be confirmed before redistribution. The repository satellite panel GLB remains **not imported** into this authoring scene: the current 3D Jutsu import endpoint accepts curated catalog IDs, not arbitrary repository GLB bytes. The existing dimension-matched satellite panel remains explicitly labelled a procedural proxy, not the source binary.

## 7. Android handoff preparation

The scene contains:

- Three LOD2 tree proxy candidate meshes.
- GPU-instancing candidate metadata on tree instances.
- Thirteen collision/NavMesh handoff anchors.
- Main and secondary trail meshes tagged as NavMesh candidates.
- A ramp to connect the outpost approach to its raised foundation.

These are preparation metadata and authoring candidates, not Unity LODGroups, MeshColliders or a baked NavMesh. Native Unity authoring is still required.

## 8. Verified authoring-scene metrics

At Revision 17:

| Metric | Value |
|---|---:|
| Scene objects | 2,877 |
| Mesh objects | 2,741 |
| Terrain vertices | 66,049 |
| Terrain quads | 65,536 |
| Tree instances | 1,055 |
| Fern instances | 380 |
| Shrub instances | 181 |
| Objective markers | 13 |
| Enemy patrol IDs | 17 |
| Patrol endpoint markers | 34 |
| Collision/NavMesh handoff anchors | 13 |
| Collections | 23 |
| Cameras | 5 |
| Lights | 8 |
| Visible mesh objects missing materials | 0 |
| GLB export | 13,374,480 bytes |
| Editable Blender scene | 21,964,594 bytes |

The structural audit succeeded. Four review renders were generated at Revision 16 (overview, top-down, outpost hero and cave hero); Revision 17 subsequently added the crash debris/contact correction and updated collision handoff metadata. The 3D Jutsu interactive preview is the authoritative latest scene review.

## 9. Explicitly uncompleted Unity work

No Unity Editor bridge was available in this session. Therefore none of the following is claimed complete:

- Import of this GLB/Blend scene into Unity 6000.7.1f1.
- Replacement of the satellite panel proxy with the exact repository GLB.
- Unity material/texture/UV/tangent validation.
- Native LODGroup creation and Android GPU-instancing setup.
- Physics collider creation and NavMesh bake.
- Scene/prefab serialization and stable GUID/meta integration.
- Compile, EditMode, PlayMode, mission regression or save/load tests.
- Android build, thermal/memory/GPU profiling or physical-device testing.

The original destructive Red Bay builder was not executed. No mission/save IDs were modified. The hidden blockout source meshes remain in the authoring scene for rollback.

## 10. Next production gate

1. Open the latest 3D Jutsu scene and review the overview, top-down, outpost, cave, cove, wreck and ridge silhouettes.
2. Resolve the arbitrary-binary import path for the exact repository satellite panel GLB and replace the proxy.
3. Import into Unity 6000.7.1f1 through a non-destructive, versioned asset/scene pipeline.
4. Build native LODGroups, collision proxies and NavMesh, then run Chapter 01 mission/save regression.
5. Profile Android GPU, CPU, memory, draw calls, overdraw, streaming and thermal behaviour on target devices.

**Status:** substantial world reconciliation and hero-environment authoring completed in 3D Jutsu Revision 17; Unity runtime integration and AAA visual acceptance remain pending.
