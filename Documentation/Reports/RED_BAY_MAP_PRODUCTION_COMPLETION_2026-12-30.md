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

The terrain morphology branch contributes a deterministic Python numerical reference and regression suite covering profile grade, route masks, landform relief, gully clearance, objective anchors and builder wiring. The floodplain branch contributes ecology regression cases and an Editor density-coverage gate. The PBR branch contributes deterministic periodic texture generation and source-level tests. The new CC0 source shortlist records eleven external asset candidates with license evidence and LOD/material metadata.

## Important state boundary

The new CC0 items are discovery records only; none of their binary payloads are present in this commit. No third-party model is claimed imported, no Unity-generated metadata is fabricated, and no new external file is added to runtime Resources. The original 29-package quarantined intake remains governed by its existing seven-gate promotion contract.

The repository currently has no verified licensed Unity 6000.7.1f1 Editor run available through this environment. Therefore the following remain unverified: actual TerrainData regeneration and serialization; Unity semantic compile and Editor import; the in-Editor structural audit; camera/frustum visual sign-off; terrain/mesh/collider continuity; NavMesh connected reachability and enemy traversal; PlayMode mission progression/save regression; Android IL2CPP; GPU/CPU frame time, texture residency and thermal behavior on real devices.

## Required acceptance sequence

1. Run the canonical menu command DEAD-EARTH → World → Build + Install Red Bay into Chapter 01 in Unity 6000.7.1f1 after loading the project and generating the Editor-owned package lock and ProjectSettings files.
2. Run DEAD-EARTH → World → Run Red Bay Production Audit and require zero failures. Inspect the terrain route grade, four detail prototypes, vegetation coverage and PBR import settings.
3. Review Game cameras at player eye height and all Android quality tiers. Inspect wet/dry sand, forest soil, limestone, salt deposits, wet culverts, vegetation transitions, silhouette readability and landmark lighting.
4. Traverse the five canonical route centerlines and objective spaces with player and enemies; record NavMesh paths, slope, capsule clearance, fall safety, occlusion and spawn access.
5. Run EditMode/PlayMode tests, Android IL2CPP build, then representative-device profiling and thermal soak. Record device/GPU/RAM/OS and frame-time/memory captures.
6. Only after source/license, DCC, Unity import/meta, optimization, runtime integration and device checks, promote any CC0 candidate into Assets/Resources or a runtime scene.

## Handoff snapshot — PR #168

- Canonical repository: `mamarzas/DEAD-EARTH`; target branch: `main`; working branch: `world/red-bay-production-completion-2026-12-30`.
- Source head at validation snapshot: `3cf0608fa2213a60a5e0fde5f143bb56cc263794`; PR: https://github.com/mamarzas/DEAD-EARTH/pull/168 (open, Draft, not merged).
- Unity CI source/static checks on that head: 13 causal-model tests, 259 repository Python tests (including the CC0 provenance validator and non-overlapping reed/sedge regression), 24 route/tools tests passed; the 29-package promotion/lore gates and repository readiness audit passed; Roslyn parsed 174 C# files.
- Red Bay Map Slice Validation on that head: 8 canonical map/route tests and 10 terrain morphology tests passed; Roslyn parsed 174 C# files.
- Readiness report still says `Unity tests ready: no` and `Android build ready: no`. The licensed Unity Editor / EditMode / PlayMode / Android build job was skipped, not passed.
- Next concrete gate: run the canonical Editor build and production audit under Unity 6000.7.1f1 with a licensed runner; then verify the five route traversals and collider/NavMesh continuity in Play Mode, inspect player-height Game cameras/material transitions, and run Android IL2CPP plus device profiling.
