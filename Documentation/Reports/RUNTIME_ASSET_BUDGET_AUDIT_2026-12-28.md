# Runtime Asset Budget Audit — DEAD-EARTH

**Date:** 2026-12-28  
**Target:** Unity 6000.7.1f1 / offline Android campaign  
**Branch:** `perf/runtime-asset-quality-2026-12-28`  
**Latest static validation:** [GitHub Actions run 52273684659](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52273684659)  
**Status:** Source implementation and repository-side asset contracts verified; Unity Editor and Android device validation remain pending.

## Executive decisions

This pass deliberately prioritizes optimizations that do not alter authored character identity, object silhouettes, mission geometry, color-space semantics, or gameplay collision:

1. Preserve the four existing character Mobile derivatives. They provide a measured 47.6–57.1% reduction in source payload size and 57.6–65.7% fewer uploaded vertices while retaining the same rig hierarchy and 18-clip animation library.
2. Resolve a missing optional Mobile/Low/Medium character payload to that character's canonical full-detail `.bytes` source rather than silently drawing the generic capsule/cube stand-in. This protects appearance; it does not pretend that the missing lower-geometry variant has been optimized.
3. Keep the UI/campaign art mipmap-free and the five tileable surface maps mipmapped. No image pixels, model payloads, UVs, colors, or approved Mobile meshes are rewritten.
4. Retain the modular outpost's existing shared-material GPU instancing and approach-window activation. Do not merge meshes or remove colliders: the imported mesh filters currently own both physics and navigation responsibilities.
5. Keep Ajax locked. The approved rigged protagonist resource is not present at the canonical runtime path; no replacement, synthetic model, or unauthorized decimation is introduced.

## 1. Canonical character model payloads

The read-only parser inspected **41** `Assets/Resources/Models/*.bytes` files. They are GLB v2 payloads consumed by the project's custom `FieldModels` reader. The measured total is **13.69 MiB**.

### Existing full-detail / Mobile pairs

| Character | Full vertices | Mobile vertices | Vertex reduction | Full payload | Mobile payload | File-size reduction |
|---|---:|---:|---:|---:|---:|---:|
| Airman | 22,362 | 8,220 | 63.2% | 1,124,700 B | 502,104 B | 55.4% |
| Eldraski | 15,042 | 6,372 | 57.6% | 801,368 B | 419,700 B | 47.6% |
| Sentry | 20,844 | 7,200 | 65.5% | 1,057,740 B | 457,232 B | 56.8% |
| Warden | 21,204 | 7,272 | 65.7% | 1,073,596 B | 460,400 B | 57.1% |

Across these four pairs, the average retained vertex ratio is **36.99%**. The audited pairs retain the same child bone names, parent/child topology, mesh-section count, animation clip names, per-clip target/channel structure, key counts and LINEAR interpolation. The only node-name difference is the deliberate top-level alias `<Character>Mobile`.

The parser checks the GLB header/chunk bounds, buffer views, the reader's FLOAT VEC3 position/colour accessors, triangle-list layout, node links and animation references. This is a source contract audit, not a Unity deformation/visual sign-off.

### Six families with no Mobile derivative

These characters currently have full-detail geometry only. Their runtime request now safely resolves to the corresponding full-detail model when an optional lower tier is absent.

| Character | Current vertices | Current payload | Proposed vertex budget at 36.99% retention |
|---|---:|---:|---:|
| Blaze | 22,578 | 1,134,240 B | ~8,351 |
| Crow | 15,180 | 807,432 B | ~5,615 |
| Cypher | 21,774 | 1,098,724 B | ~8,054 |
| Marlowe | 14,544 | 779,488 B | ~5,380 |
| Medix | 21,714 | 1,096,048 B | ~8,032 |
| Shadow | 23,616 | 1,179,948 B | ~8,735 |

The proposed budgets are engineering targets extrapolated from the average of the four existing approved derivatives; they are **not generated assets or measured quality-preserving results**. A future Mobile pass must decimate each existing mesh section independently, preserve the bone attachment and vertex-colour boundaries, maintain the 18-clip/216-channel animation contract, and pass matched-camera silhouette/deformation review before it is accepted. No mesh simplifier/quadric-decimation dependency is currently declared in the repository, so this pass does not fabricate the six variants.

### Runtime correction implemented

`Assets/Scripts/World/FieldModels.cs` now caches the optional quality suffix table and resolves a missing `Mobile`, `Low` or `Medium` payload to its canonical base `.bytes` model. A once-per-name diagnostic records that full detail was used. Exact imported/native prefabs and exact payloads still take precedence. If neither the requested asset nor a canonical base exists, the existing explicit fallback warning remains.

The effect is intentional: a full-detail character is drawn rather than silently losing its authored silhouette. For the six families above, the Performance preset may therefore carry more vertex work until approved derivatives are produced.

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
- `Assets/Tests/EditMode/RuntimeReliabilityRegressionTests.cs` — Unity EditMode regression cases for missing Mobile/Low/Medium tiers and preservation of the existing Mobile variants.
- `scripts/audit_runtime_asset_budgets.py` — read-only GLB, character, texture, outpost FBX, weapon GLB and reference audit.
- `scripts/tests/test_runtime_asset_budgets.py` — nine source-contract tests.
- `.github/workflows/runtime-asset-budget-audit.yml` — independent static workflow using `lfs: false`, Python 3.12 and the repository Roslyn syntax gate.
- This report.

## 7. Validation evidence and limits

Latest commit validated: `f33b670d45012f68eca3d7dfa31a1c3cb9e02daf`.

- **9/9** Python asset-contract tests passed.
- Read-only source audit passed for 41 model payloads, four Mobile pairs, 51 image sources, 17 outpost FBX sources/67 placements and four imported weapon GLBs.
- Roslyn parsed **172 C# files** successfully.
- The LFS-independent workflow completed successfully: [run 52273684659](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52273684659).

Not run: Unity Editor import/semantic compilation; the newly added EditMode tests; generated FBX/GLB importer metadata; scene/Play Mode traversal; visual comparison; Android APK/IL2CPP build; GPU/CPU/RAM capture on a physical Android device. The Roslyn gate proves syntax only. The existing all-project Unity CI still has a separate Git LFS checkout blocker, so this isolated workflow is not evidence that the whole project passed all existing CI gates.

## 8. Next engineering gates

1. Import all 17 Red Bay FBX and four weapon GLB sources in Unity 6000.7.1f1; inspect and commit generated importer metadata and stable GUIDs.
2. Run the new EditMode regression tests and the existing Red Bay structural/scene audit.
3. Profile Chapter 01 at Performance/Balanced/Quality on the minimum supported Android device: GPU frame time, CPU main/render thread, texture memory/format, resident memory, draw calls, overdraw and shader variants.
4. Produce the six missing Mobile derivatives with bone/section/colour preservation and a controlled decimation target near the measured 36.99% mean retention. Compare silhouettes and animated deformations at matched camera distances before accepting them.
5. Import the approved Ajax rigged source and verify the identity/appearance lock before changing any protagonist graphics tier.

**Release statement:** This branch has a successful static/source audit and a safe runtime fallback correction. It is not yet Unity-verified, device-verified or production-ready.
