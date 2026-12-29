# Red Bay supplemental CC0 asset ingest and integration

## Scope

The v1 source payload set contains 9 Tevy GLB candidates, each with a pinned LOD0/LOD1/LOD2 URL, byte length and SHA-256 in the candidate registry. The exact payload total is 19,582,972 bytes across 27 GLB files. The ingest workflow validates every source file before it is committed into Git LFS under its declared `integrationTarget`.

## Runtime promotion policy

The Unity Editor pipeline is deliberately separated from download:
1. Download into `Assets/ArtSource/RedBay/CC0`, never `Assets/Resources`.
2. Verify exact byte length and SHA-256 against the publisher manifest.
3. Import through the project's pinned `com.unity.cloud.gltfast` package and its meshopt decompressor.
4. Generate a nested-prefab LODGroup with three source LODs, bounds/material checks and a fourth cull level.
5. Install only six curated families as static visual dressing. All additions remain collider-free and do not alter objective, save, interaction or NavMesh state.
6. Keep the European Beech, Radio Mast Camp and Forest Track Barrier as generated review-only prefabs; they are not added to the map until species, duplication and checkpoint collision reviews pass.

## Placement inventory

The placement specification defines 35 deterministic instances:
- 8 Grey Alder supplemental canopy trees in broadleaf forest pockets, outside mission routes and landmark exclusion radii.
- 8 Hart's-Tongue Fern understory clumps in damp forest/valley pockets.
- 6 Granite River Boulders and 10 Veined Greywacke River Stones on the outer river-bank margins.
- 1 Flat-Bottomed Boat and 2 Fishing Landing Nets at Fisherman's Cove.

All placements sample the generated TerrainData for ground contact. Rocks/fern are surface-normal aligned with bounded slope rejection; tall trees remain world-upright. Every placement is rechecked against route segments, POI buffers, the active-channel envelope and existing Terrain tree instances. Additions are visual-only: no new colliders or NavMesh obstacles are generated.

## LOD and Android budget

The source model LOD counts are pinned in the registry. The Editor wrapper applies family-specific screen-relative LOD thresholds and a small cull tail. Meshopt decompression is enabled by the existing package lock manifest. The source GLB is never copied into Resources. Visual residency, overdraw and actual GPU timings remain subject to device profiling; no performance result is inferred from source triangle counts alone.

## Verification boundary

The GitHub ingest workflow verifies source sizes/SHA-256 and stores payloads via Git LFS. Python tests verify deterministic placement coordinates against the same route and POI exclusion model. Unity Editor import, prefab creation, TerrainData grounding, LOD transitions, Game-view visual review, PlayMode and Android IL2CPP/device profiling must still be run on a licensed Unity 6000.7.1f1 runner before runtime promotion is considered complete.

## Rights

All nine model records are marked CC0-1.0 by their publisher candidate records. Each source URL and LOD hash remains recorded alongside the model. The two PBR texture candidates in the broader discovery list remain separate from this GLB ingest and are not represented as downloaded or integrated by this report.
