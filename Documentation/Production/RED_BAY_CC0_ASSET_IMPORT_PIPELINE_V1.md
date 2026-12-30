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

## Operational hardening — 2026-12-30

The Editor importer and repository validator now enforce a stricter, fail-closed boundary:

- The source catalog contains **11 records**, but only **nine downloaded GLB model families** are eligible for the current model pipeline. The two PBR texture candidates (polyhaven-low-tide-rocks and ambientcg-gravel027) remain DISCOVERED_NOT_DOWNLOADED; they have no LOD payloads and are not imported, prefab-built or placed by this pipeline.
- The menu command DEAD-EARTH > Production > Preflight CC0 Asset Sources validates catalog structure and re-hashes all 27 GLB files without importing assets, writing prefabs or modifying the open scene.
- The build path verifies every model payload's exact byte length and SHA-256 before importing any model or rewriting any generated prefab. It then imports the nine model families, checks renderer/material presence, collider absence, finite bounds and measured triangle budgets, and only then rebuilds the native LOD prefabs.
- The prefab wrapper preserves existing prefab asset paths/GUIDs by overwriting the existing path in place instead of deleting it first. Three source LODs are followed by an explicit empty-renderer cull tail.
- World installation now builds a complete, collider-free staging root before replacing the current 35-instance root. The current root must pass structural checks; unexpected stale staging/rollback roots cause a hard stop. The former root remains disabled-but-present until the replacement passes the final structural check, and exceptions during staging restore the previous root.
- Repository CI runs scripts/validate_redbay_cc0_placements.py after LFS hydration. It checks all 11 catalog records, nine GLB families, two undownloaded texture records, 27 file size/hash declarations, canonical source paths, 1,024 m world extents, six authored route corridors, POI buffers, the active-channel envelope, 4 m peer spacing, 35 deterministic placements, and the three explicit review-only dispositions. In CI command mode it also hashes the actual hydrated GLB files; an LFS pointer, missing file, symlink, size mismatch or digest mismatch fails the job.
- Adversarial Python tests cover malformed provenance, non-CC0 state, unsafe paths, LOD/hash mismatch, unauthorized lifecycle transitions, incomplete map dispositions, non-finite/out-of-bounds placements, degenerate routes, clearance/spacing violations and unhydrated LFS pointers.

### Evidence boundary

The repository-side contract and source-payload checks are automated. They do **not** make Unity-generated metadata or native prefabs appear on disk by themselves. A licensed Unity 6000.7.1f1 Editor run is still required to exercise glTFast import, Unity .meta/GUID generation, prefab creation, Terrain grounding, the full Red Bay structural audit, and scene serialization. EditMode/PlayMode, NavMesh connectivity, Android IL2CPP, and physical-device profiling remain separate gates. The two PBR texture candidates and the distinct 29-package quarantined intake are still blocked from import/promotion.

This hardening therefore advances the tool's verified repository-side automation and rollback behavior; it does not claim that the Unity Editor or device acceptance gates have passed.

### Unity Editor acceptance suite added

`Assets/Tests/EditMode/RedBayCc0AssetPipelineTests.cs` now adds real Editor tests for the pinned importer path. The suite builds all nine verified model-family prefabs, checks three ordered source LODs plus an empty-renderer cull tail and collider-free prefab content, verifies that source preflight does not mutate the active scene or generated prefab inventory, exercises two consecutive 35-instance scene installs, verifies fail-closed handling of an orphaned staging root, and deliberately injects an unexpected collider into a generated prefab to confirm the previous canonical scene root survives a failed staging pass. The fault-injection test restores the prefab from the immutable, checksum-verified GLB sources in its `finally` block. Test worlds use isolated additive scenes and are closed without saving campaign scenes.

These are executable Unity EditMode tests, not yet executed evidence. The pull-request CI path currently runs the repository/Python validators and Roslyn syntax parsing; the gated Unity Editor/Android job is skipped for pull-request events. Until the manual licensed Unity path is run, the Editor tests, importer output, prefab GUIDs, scene serialization and Android/device evidence remain unverified.

### Final Red Bay audit and generated-output retention

`RedBayOpenWorldAudit` now evaluates the CC0 root before writing its summary, so the PASS/WARN/FAIL totals include the actual CC0 checks. It verifies all 35 direct instances and LODGroups, strictly descending finite transition thresholds, three populated source LODs, an empty cull tail with cross-fade enabled, live renderer/material/shader bindings, finite non-zero renderer bounds, `OccludeeStatic` flags, and zero colliders. The licensed Unity workflow now retains `Assets/Generated/RedBayCC0` alongside other approved generated outputs and collects Editor-generated `.meta` files after the audit; it still excludes the quarantined source archives.

### Additional deterministic-import safeguards

The Unity import boundary now rejects symlink/junction-backed source payload paths as well as missing, resized or SHA-mismatched GLBs. Candidate LOD metadata must be strictly monotonic in both triangle count and source bytes from LOD0 through LOD2; this is checked in both the C# Editor importer and the CI validator, with adversarial tests for upward budget drift. The Editor acceptance suite also rebuilds all nine prefabs and verifies their original Unity asset GUIDs remain stable. Its rollback fault-injection fixture unpacks the already-accepted scene snapshot before mutating a generated source prefab, ensuring the injected collider affects only the staged replacement and genuinely exercises restoration of the previous accepted root.

### Physical-footprint collision preflight

Peer spacing is no longer treated as a sufficient proxy for object separation. The nine downloaded GLB candidates carry pinned physical `dimensionsMeters` metadata. Both the CI validator and Unity placement search now use a yaw-aware 2D oriented-bounding-box (OBB) separating-axis test in the XZ plane, scaled by each instance's authored scale, requiring at least 0.25 m footprint clearance in addition to the 4 m center-to-center minimum. This prevents a long object or broad tree canopy from passing solely because its origin is distant enough. The current 35 placements pass the pairwise OBB contract across all 595 possible instance pairs.

`ValidateCatalog` now runs the same static authored-placement gate inside Unity before source import: every one of the 35 authored placements must pass all route polylines, POI buffers, the active-channel envelope, 4 m peer spacing and the yaw-aware 0.25 m OBB clearance. Only slope sampling and canonical Terrain-tree clearance are deferred to the actual Terrain-backed install phase. The no-scene-mutation preflight and prefab builder therefore reject invalid authored map geometry before they touch imported assets.
