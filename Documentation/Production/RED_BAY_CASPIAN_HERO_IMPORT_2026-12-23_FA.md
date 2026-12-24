# DEAD-EARTH — Red Bay / Caspian Fishing Skiff Hero Asset

**Target:** Unity 6000.7.1f1, URP 17.7.0  
**Source model:** Makemancer Tripo H3.1  
**Source job:** `29a46d10-fd62-4e7d-9b8d-c7f1c5c3d101`  
**Status:** Tripo fallback GLB is vendored and SHA-256 verified; Blender 4.3.2 import inspection and Khronos glTF Validator completed with zero errors/warnings. Unity Editor import remains to be verified.

## Why this asset path exists

The previous procedural vessel is useful as a scene-scale reference and as a modular detailing study, but it does not meet the visual bar for a close-up hero vessel. It must not be used as the final hero model merely because it has a high object or triangle count.

A textured GLB was generated separately with Tripo H3.1 using the existing Red Bay vessel reference workflow. The generation job charged 60 credits on 2026-12-23. This is a generated source model, not an artist-approved production asset and not a claim of photogrammetry or AAA fidelity.

## Source delivery

The dedicated GitHub Actions workflow is:

`.github/workflows/vendor-redbay-hero-asset.yml`

It downloads the permanent GLB output, validates the binary GLB 2.0 header and JSON chunk, verifies a non-empty scene/node/mesh hierarchy, calculates structural counts, and records the SHA-256 checksum and provenance. The source is intended to land at:

`Assets/ArtSource/RedBay/Generated/DE_RB_CaspianFishingSkiff_Hero_Tripo.glb`

The binary is deliberately kept under `ArtSource`, not `Resources`. It is an immutable art source, not a runtime-loaded file. The vendored file is 8,201,092 bytes with SHA-256 `2a9afcd13879a2ef9df15e44a3256c2618d32b18d1b31352805471d49c686d6e`.


## Independent source inspection — 2026-12-24

The vendored Tripo fallback was downloaded into a CPU-only Blender 4.3.2 environment and imported successfully. Khronos `gltf-validator 2.0.0-dev.3.10` reported **0 errors, 0 warnings, 0 infos and 4 hints**. The four hints are `BUFFER_VIEW_TARGET_MISSING` on vertex/index buffer views; they do not invalidate the GLB.

| Metric | Observed |
|---|---:|
| Mesh objects | 1 |
| Vertices | 59,945 |
| Triangles | 89,546 |
| Materials | 1 |
| Embedded images | 3 × 2048 px |
| UV layers | 1 |
| Animations / skins / morph targets | 0 / 0 / 0 |
| Imported bounds | 1.0003 × 0.3199 × 0.6628 source units |

**Scale is still unverified.** The source is normalized near one unit in length; no scale correction was applied. Do not place it in the world or call it game-ready until its real-world length/beam/keel axis are measured in Unity against a reference. The higher-detail R06 candidate described in the separate quality-delivery document is still not present in the repository.

## Unity Editor import pipeline

The project already pins `com.unity.cloud.gltfast 6.21.0`. glTFast's Editor importer converts `.glb`/ `.gltf` source files placed under `Assets` into native Unity-imported objects and sub-assets. The Editor-only pipeline at `Assets/Editor/RedBayHeroAssetPipeline.cs` adds three explicit actions:

- **Validate Red Bay Tripo Hero GLB** — forces a synchronous source import and audits mesh count, triangles, renderer count, material/texture presence, UV0 and normals, and aggregate bounds.
- **Create Red Bay Hero Prefab Wrapper** — creates a non-destructive wrapper prefab while preserving the original imported hierarchy and source GLB.
- **Validate Red Bay Hero Prefab Wrapper** — checks the saved wrapper and reports the current LODGroup/collider counts.

Existing wrapper prefabs are preserved. The wrapper builder deliberately does **not** invent an LODGroup, create a crude hull collider, alter material assignments, rescale the model silently, or modify any mission scene.

## Hero asset acceptance gates

The imported GLB is only the first source-asset gate. Before it can be called game-ready:

1. **Visual QA:** inspect bow, stern, port/starboard, top and close-up views in Unity. Reject fused ropes, floating details, broken topology, texture seams, melted geometry, malformed windows, and inconsistent vessel anatomy.
2. **Scale/orientation:** verify the model's length, beam, keel baseline, forward axis and pivot against a measured reference. No blind auto-scaling.
3. **Surface QA:** verify base-color, normal and metallic/roughness channel interpretation in URP/Lit. Check UV coverage, normal direction, texel density, texture compression and material-slot count.
4. **Topology:** inspect normals, degenerate triangles, non-manifold areas, mesh separation and shading around hard-surface transitions.
5. **Optimization:** create artist-reviewed LOD0/LOD1/LOD2 derivatives for the intended camera distances. Do not duplicate the high-detail mesh and relabel it as LOD1.
6. **Collision:** author simple, named collision proxies separate from render meshes. Do not use a detailed render mesh as a dynamic convex collider.
7. **Runtime:** test import, prefab references, shadow casting, occlusion, material count, draw calls, GPU memory, texture memory and Android frame-time in the actual target scenes.

## Scope safety

This drop does not place the vessel into Chapter 01, change mission layout, objective/patrol/spawn identifiers, NavMesh, save state, progression, or weapon logic. Scene placement is a separate review after visual QA and target-device profiling.

## Honest delivery state

- Source model generation: completed by provider.
- GLB binary: downloaded, checksum-verified, imported in Blender and structurally validated; Unity Editor import remains pending.
- Unity Editor import: pending actual Unity Editor verification.
- Prefab wrapper: created only after running the supplied Editor menu.
- LODs, collision, gameplay hooks and Android performance: not delivered by this source-import increment.
- **AAA approval: not granted.** The model must pass the gates above before hero use.
