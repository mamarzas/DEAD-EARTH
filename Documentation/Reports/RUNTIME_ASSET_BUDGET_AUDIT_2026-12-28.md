# Runtime Asset Budget Audit — DEAD-EARTH

**Date:** 2026-12-28  
**Target:** Unity 6000.7.1f1 / offline Android campaign  
**Branch:** `perf/runtime-asset-quality-2026-12-28`  
**Latest static validation:** [GitHub Actions run 52281587898](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52281587898)  
**Status:** Source implementation and repository-side asset contracts verified; Unity Editor and Android device validation remain pending.

## Executive decisions

This pass prioritizes model-tier optimization that materially lowers runtime vertex work while preserving authored character identity, rig topology, animation contracts and vertex-colour boundaries.

1. Keep the four pre-existing approved Mobile variants and six newly generated quality-gated derivatives. They establish consistent full/Mobile coverage for all ten audited character families.
2. Generate six missing Mobile derivatives with pinned Blender 4.5.16 LTS COLLAPSE QEM, per-section reduction ratios, seam/sharp-edge constraints, and bidirectional surface-error plus per-corner color-error gates.
3. Preserve the custom FieldModels GLB v2 contract, original full-detail models, all node transforms/hierarchy, all 18 authored clips, all 216 animation channels and the exact animation sampler float values/interpolation modes.
4. Keep UI/campaign art mipmap-free and the five tileable surface maps mipmapped. No image pixels, platform texture overrides or color-space semantics are changed.
5. Retain the modular outpost's existing shared-material GPU instancing and approach-window activation. Do not merge meshes/remove colliders while their physics and NavMesh responsibilities remain unverified in Unity.
6. Keep Ajax locked. The approved rigged protagonist resource is absent at its canonical runtime path; no replacement, synthetic model or unauthorized decimation is introduced.

## 1. Canonical character model payloads

The updated audit inspected **47** `Assets/Resources/Models/*.bytes` payloads: the original 41 plus six newly generated Mobile tiers. The combined source payload is **16.58 MiB**. The project still uses its custom `FieldModels` GLB v2 reader.

### Four pre-existing approved full-detail / Mobile pairs

| Character | Full vertices | Mobile vertices | Vertex reduction | Full payload | Mobile payload | File-size reduction |
|---|---:|---:|---:|---:|---:|---:|
| Airman | 22,362 | 8,220 | 63.2% | 1,124,700 B | 502,104 B | 55.4% |
| Eldraski | 15,042 | 6,372 | 57.6% | 801,368 B | 419,700 B | 47.6% |
| Sentry | 20,844 | 7,200 | 65.5% | 1,057,740 B | 457,232 B | 56.8% |
| Warden | 21,204 | 7,272 | 65.7% | 1,073,596 B | 460,400 B | 57.1% |

Across these original four pairs, the average retained vertex ratio is **36.99%**. The four approved pairs retain the same child-node names, parent/child topology, mesh-section count, animation clip names, per-clip target/channel structure, key counts and LINEAR interpolation. The only node-name difference is the deliberate top-level alias `<Character>Mobile`.

### Six newly generated Mobile derivatives

| Character | Full vertices | Mobile vertices | Vertex reduction | Full payload | Mobile payload | File-size reduction |
|---|---:|---:|---:|---:|---:|---:|
| Blaze | 22,578 | 7,974 | 64.7% | 1,134,240 B | 489,260 B | 56.9% |
| Crow | 15,180 | 6,900 | 54.5% | 807,432 B | 441,080 B | 45.4% |
| Cypher | 21,774 | 7,728 | 64.5% | 1,098,724 B | 478,432 B | 56.5% |
| Marlowe | 14,544 | 8,616 | 40.8% | 779,488 B | 516,608 B | 33.7% |
| Medix | 21,714 | 10,512 | 51.6% | 1,096,048 B | 600,948 B | 45.2% |
| Shadow | 23,616 | 8,322 | 64.8% | 1,179,948 B | 504,560 B | 57.2% |

Across the six generated families, **119,406 → 50,052 vertices** (58.08% fewer) and **6,095,880 → 3,030,888 bytes** (50.28% less model payload). This saves **3,064,992 bytes** across these six lower-tier variants. Each generated variant retains its original 11 or 12 mesh sections and all **18 clips / 216 animation channels**. Marlowe's more conservative reduction is intentional; the pipeline raises its per-section face target until the same quality gates pass rather than forcing a uniform global ratio.

### Generation method and acceptance gates

The reproducible generator is `Tools/AssetOptimization/generate_mobile_lods.py`, run by the pinned Blender 4.5.16 LTS workflow. It processes each rigid mesh section separately, welds only exactly coincident source positions, preserves corner-domain `COLOR_0` and `TEXCOORD_0`, and protects detected UV/color seams, mesh boundaries and sharp edges during QEM collapse. It reconstructs the original GLB v2 payload layout as the custom runtime reader expects: unindexed triangle lists with FLOAT VEC3 positions and colors, with the original mesh-node structure and runtime attributes intact.

Reduction is accepted only when the bidirectionally sampled surface deviation is at most 0.75% of character height at p95 and 1.75% at the maximum sample, and per-node RGB interpolation error remains within the worst measured limit from the four existing approved Mobile pairs. UV drift is measured and recorded; the current `FieldModels` runtime does not consume `TEXCOORD_0`, so it is not used as a false runtime quality gate. The source node hierarchy, transforms, mesh links, animation targets, all 18 clip names, 216 channels, interpolation modes and animation sampler float values are preserved. Only the expected root alias changes to `<Character>Mobile`.

The six original and Mobile payloads were imported into Blender and reviewed in matched front and three-quarter views; a matched frame from the authored `Run` animation track was also rendered for comparison. No missing section, part loss or obvious silhouette/identity discontinuity was visible in those source-level reviews. Each generated `.bytes` has a deterministic, unique Unity `TextScriptImporter` `.meta` sidecar. Per-character geometry metrics and the aggregate manifest are stored in `Documentation/Reports/CharacterMobileLOD2026-12-28/`.

The generation workflow [52281189543](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52281189543) completed successfully: Blender 4.5.16 generated all six payloads, **10/10 Python asset-contract tests passed**, and the read-only inventory reported **47 parseable GLB v2 model payloads / 10 Mobile pairs / 51 image sources**. This verifies the generator and repository-side binary contracts; it does not replace Unity Editor import, PlayMode, Android GPU/frame-time profiling or device visual certification.

### Runtime correction retained

`Assets/Scripts/World/FieldModels.cs` resolves an absent optional `Mobile`, `Low` or `Medium` payload to its canonical base `.bytes` model rather than silently drawing the generic capsule/cube stand-in. Exact imported/native prefabs and exact payloads still take precedence. The six newly generated Mobile payloads now resolve exactly, while optional Low and Medium names continue to use full-detail fallback where no explicit payload exists.

## 2. Red Bay modular objects

The canonical `OutpostLayout.json` contains **67 placements** of **17 unique FBX models**, with **30** repeated `SM_Floor_4m` pieces. The 17 FBX sources total **3.26 MiB**.

The current `LandingIsland` runtime:
- assigns shared materials with GPU instancing enabled;
- adds a MeshCollider to every imported mesh filter;
- feeds non-floor architectural meshes into the NavMesh source list (stairs are walkable; most other parts are obstacles), while floor tiles remain collider-only;
- disables the full outpost outside its Z=72–204 m approach window.

This is already a useful rendering/activation bound. A generic mesh merge or collider removal would alter the authored physics/NavMesh contract, so neither was attempted.

**Importer reproducibility issue:** all 17 FBX files currently lack committed `.fbx.meta` sidecars. Unity can generate those on import, but until the generated metadata is reviewed and committed, importer settings and GUID identity are not reproducible across clean workspaces. Do not invent GUIDs or guess compression/readability flags. Import in the canonical Unity Editor, inspect each model's scale/normals/materials/collider and commit the actual generated sidecars.

## 3. Imported weapon objects

The Resources weapon folder contains **four** native GLB sources totalling **335.7 KiB**. The project declares glTFast **6.21.0**, and `FieldModels` resolves them through `Resources.Load<GameObject>("Models/Imported/Weapons/" + name)`.

All four source GLBs lack committed `.meta` sidecars. The static audit records this as an importer reproducibility issue; it does not rewrite the binary payload or synthesize GUIDs. After Unity import, verify scale, handedness, material/shader variants, weapon grip/muzzle transforms, and any WeaponDefinition binding before release.

## 4. Texture and image inventory

The audit inspected **51** canonical PNG/JPEG sources under `Assets/Resources/Art` and `Assets/Resources/Textures`:

- Source payload: **9.16 MiB**.
- 2D campaign, portrait and environment art: **46** sources, with mipmaps disabled.
- Tileable surface maps: **5** sources, with mipmaps enabled.
- Conservative fully-resident decoded RGBA8 estimate: **210.50 MiB**, including the tile-map mip chains.

The 210.50 MiB figure is a conservative decoded allocation estimate, **not measured Android GPU memory**. Actual allocation depends on Unity's Android platform format overrides, block-compressed format, mip residency, texture streaming and driver behavior. No ASTC/ETC override was forced without a Unity build and visual A/B test.

The direct literal-resource scan finds one reference to `Weave` (the `FieldModels` surface detail texture) and no direct text references to `Grit`, `Trail`, `Fibre` or `Roughness`. A zero direct-reference count is not proof of an orphan: references may be dynamic or serialized, so **none of these files are deleted**.

No campaign artwork, portrait, tile texture, normal, mask, roughness map, or colour-space setting is altered.

## 5. Ajax protagonist blocker

The canonical Resources paths do not contain `Assets/Resources/Models/Ajax.bytes` or the documented `AjaxRigged.prefab`. The active `Assets/Prefabs/Player/Ajax.prefab` requests `modelName: Ajax`; the project documentation explicitly prohibits mobile reduction without a separately approved derivative.

This is a release-critical content gap, not an optimization target. Recover/import the already approved rigged source through the documented Humanoid pipeline, then validate the exact reference-specific appearance, rig, animations, weapon mount and platform performance. This pass does not generate or substitute an Ajax model.

## 6. Files changed on this branch

- `Assets/Scripts/World/FieldModels.cs` — safe quality-tier-to-full-detail resolution for absent optional derivatives; cached suffix list.
- `Assets/Tests/EditMode/RuntimeReliabilityRegressionTests.cs` — Unity EditMode regression cases for the six generated Mobile variants, the four approved Mobile variants and optional Low/Medium fallback.
- `scripts/audit_runtime_asset_budgets.py` — read-only GLB, character, texture, outpost FBX, weapon GLB and reference audit.
- `scripts/tests/test_runtime_asset_budgets.py` — ten source-contract tests, including the generated Mobile budget/animation contracts.
- `Tools/AssetOptimization/generate_mobile_lods.py` — reproducible Blender 4.5.16 LTS QEM generator with geometric and color error gates.
- `.github/workflows/mobile-character-lod-generation.yml` — pinned Blender generation, static contract test, and LFS-backed asset commit workflow.
- `.github/workflows/runtime-asset-budget-audit.yml` — independent static workflow that avoids unrelated LFS objects while materializing only the six new Mobile objects, then runs Python 3.12 and the repository Roslyn syntax gate.
- `Documentation/Reports/CharacterMobileLOD2026-12-28/` — per-character metrics, aggregate manifest and generation report.
- This report.

## 7. Validation evidence and limits

Latest source-audit commit validated: `42e0d1530e31089a626e1af0a3feebabe38027c5`.

- **10/10** Python asset-contract tests passed.
- Read-only source audit passed for **47** GLB-derived model payloads, **10** full/Mobile pairs, **51** image sources, **17** outpost FBX sources / **67** placements and **four** imported weapon GLBs.
- Roslyn parsed **172 C# files** successfully.
- The LFS-scoped source audit completed successfully, including retrieval and GLB-header validation of only the six newly generated Mobile model objects: [run 52281587898](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52281587898).
- The generation pipeline and asset commit completed successfully: [run 52281189543](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52281189543).

Not run: Unity Editor import/semantic compilation; the new EditMode regression tests; PlayMode/scene traversal; Android APK/IL2CPP build; or GPU/CPU/RAM capture on a physical Android device. The current general Unity CI checkout is blocked before its tests by unrelated pre-existing Git LFS objects returning HTTP 404 ([run 52281587766](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52281587766)). The isolated source workflow therefore does not imply the complete Unity project passed Unity Editor or device gates.

## 8. Next engineering gates

1. Import all 17 Red Bay FBX and four weapon GLB sources in Unity 6000.7.1f1; inspect and commit generated importer metadata and stable GUIDs.
2. Run the new EditMode regression tests and the existing Red Bay structural/scene audit.
3. Profile Chapter 01 at Performance/Balanced/Quality on the minimum supported Android device: GPU frame time, CPU main/render thread, texture memory/format, resident memory, draw calls, overdraw and shader variants.
4. Run Unity Editor import and semantic compilation for all six generated Mobile assets, then execute the new EditMode cases and validate actual Unity runtime animation/deformation behaviour.
5. Import the approved Ajax rigged source and verify the identity/appearance lock before changing any protagonist graphics tier.

**Release statement:** This branch has six committed Mobile derivatives, matched-view Blender review, a successful 10/10 static asset-contract audit and a 172-file Roslyn syntax pass. It is not yet Unity-verified, device-verified or production-ready.
