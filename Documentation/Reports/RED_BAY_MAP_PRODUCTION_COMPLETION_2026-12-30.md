# Red Bay map completion pass — 30 December 2026

## Scope and canonical boundaries

This source pass consolidates three previously separate Red Bay production branches against the current map architecture: (1) periodic PBR material improvements, including Caspian salt efflorescence and river biofilm; (2) versioned terrain morphology with separate route-elevation profiles, Hyrcanian foothills, a curved Black Ridge and drainage gullies; and (3) a fourth floodplain ecology layer for low sedge. It preserves the 1,024 × 1,024 m world, authored objective coordinates, stable campaign IDs, existing story buildings and the continuous Terrain pipeline.

## Player-facing impact when built in Unity

- The main Chapter 01 spine now has an authored ascent to the outpost and a return descent to the cave/extraction rather than relying on one long, almost level terrain shelf.
- The west cove, western forest flank, eastern utility flank and north-ridge continuation receive distinct profile functions; all are bounded by the 12% analytical route-grade contract.
- Hyrcanian foothill masses, two curved drainage cuts and a curved Black Ridge add topographic structure without moving existing objective anchors.
- The later Flooded Valley gains low sedge on higher outer banks, with a non-overlapping outer-bank sedge band beginning beyond the near-channel reed belt; route, active-channel, steep-slope, bridge-crossing and pump-house masks remain clear.
- Existing coastal and river PBR materials gain pale salt deposition and darker moisture-biased biofilm response; the Salt Wreck hull/mast and river culvert are assigned the appropriate authored material families.

## Source validation available

The terrain morphology branch contributes a deterministic Python numerical reference and regression suite covering profile grade, route masks, landform relief, gully clearance, objective anchors and builder wiring. The floodplain branch contributes ecology regression cases and an Editor density-coverage gate. The PBR branch contributes deterministic periodic texture generation and source-level tests. The CC0 source shortlist records eleven external asset candidates with license evidence and LOD/material metadata. Nine Tevy model families have since been downloaded and committed as 27 GLB LOD payloads (19,582,972 bytes); CI independently verified each exact byte count and SHA-256. A Unity Editor importer now generates native three-LOD prefabs for all nine families and wires 35 source-model instances across six curated families into the world build; three other families remain review-only.

## Important state boundary

The nine Tevy GLB families are now present as SHA-256-verified source binaries in Git LFS under `Assets/ArtSource/RedBay/CC0`; they remain authoring inputs, not runtime-ready assets. The six map-placement families comprise 35 visual-only instance records. The Unity Editor integration is implemented in `Assets/Editor/RedBayCC0AssetPipeline.cs` and invoked by `RedBayOpenWorldBuilder`: it verifies source hashes, imports GLBs through the pinned glTFast package, generates native LOD prefabs, samples TerrainData and validates route/POI/channel/slope/tree clearances before installation. It is designed to add no colliders and no NavMesh obstacles. Three model families remain review-only; two separate PBR texture candidates remain undownloaded. The actual Unity Editor import/build has not yet been run, so no Unity-generated `.meta` files, generated prefabs or live scene instances are claimed. The original 29-package quarantined intake remains governed by its existing seven-gate promotion contract.

The repository still has no verified licensed Unity 6000.7.1f1 Editor run available through this environment. Source/static CI passes, including Roslyn syntax parsing, do not prove Unity semantic compilation. Therefore the following remain unverified: actual TerrainData regeneration and serialization; glTFast import of the 27 source files; native prefab/LOD generation; execution of the in-Editor structural audit; camera/frustum visual sign-off; ground contact and terrain/mesh/collider continuity; actual NavMesh connected reachability and enemy traversal; PlayMode mission progression/save regression; Android IL2CPP; GPU/CPU frame time, texture residency and thermal behavior on real devices.

## Required acceptance sequence

1. Run the canonical menu command DEAD-EARTH → World → Build + Install Red Bay into Chapter 01 in Unity 6000.7.1f1 after loading the project and generating the Editor-owned package lock and ProjectSettings files.
2. Run DEAD-EARTH → World → Run Red Bay Production Audit and require zero failures. Inspect the terrain route grade, four detail prototypes, vegetation coverage and PBR import settings.
3. Review Game cameras at player eye height and all Android quality tiers. Inspect wet/dry sand, forest soil, limestone, salt deposits, wet culverts, vegetation transitions, silhouette readability and landmark lighting.
4. Traverse the five canonical route centerlines and objective spaces with player and enemies; record NavMesh paths, slope, capsule clearance, fall safety, occlusion and spawn access.
5. Run EditMode/PlayMode tests, Android IL2CPP build, then representative-device profiling and thermal soak. Record device/GPU/RAM/OS and frame-time/memory captures.
6. Only after source/license, DCC, Unity import/meta, optimization, runtime integration and device checks, promote any CC0 candidate into Assets/Resources or a runtime scene.

## Handoff snapshot — PR #168

- Canonical repository: `mamarzas/DEAD-EARTH`; target branch: `main`; working branch: `world/red-bay-production-completion-2026-12-30`.
- Current source head at this report update: `e96ab4fe543e714d10a1402d83560e6d82e90fca`; PR: https://github.com/mamarzas/DEAD-EARTH/pull/168 (open, Draft, not merged).
- Unity CI source/static checks on this head: 13 causal-model tests, 265 repository Python tests (including five CC0 Editor-pipeline architecture contracts), 24 route/tools tests passed; the 29-package promotion/lore gates and repository readiness audit passed; Roslyn parsed 175 C# files.
- Red Bay Map Slice Validation on this head: 8 canonical map/route tests and 10 terrain morphology tests passed; Roslyn parsed 175 C# files. Latest runs: Unity CI `52632975192` and Map Slice Validation `52632975230`, both concluded `success` at source/static level.
- CC0 source-ingest workflow `52632063105`: **27/27 GLB LOD files verified** (19,582,972 bytes total) using exact publisher byte lengths and SHA-256, then uploaded to Git LFS. Six families have 35 planned visual-only placements. The deterministic placement contract passed map bounds, route corridors, POI, river-channel and four-metre peer-spacing checks.
- Readiness report still says `Unity tests ready: no` and `Android build ready: no`. The gated Unity tests/Android build job `162875884274` was skipped, not passed. Roslyn and Python source-contract success must not be interpreted as a Unity Editor compile or a playable map build.
- Next concrete gate: run the canonical Editor build and production audit under Unity 6000.7.1f1 with a licensed runner; then verify the 27 GLB imports, all generated LOD prefabs and the 35 scene placements; inspect player-height Game cameras, route and ground contact; validate NavMesh traversal in Play Mode; and run Android IL2CPP plus device profiling.
