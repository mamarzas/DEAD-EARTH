# Red Bay R63 — Lossless Geometry Compression and Spatial Instancing

**Status:** optimized GLB export generated and structurally verified outside the Unity Editor. Unity import, Android build, visual comparison and device profiling remain acceptance gates.

## Result

| Metric | R62 baseline export | R63 optimized export |
|---|---:|---:|
| GLB bytes | 104,827,208 | 29,002,144 |
| Size reduction | — | 72.33% |
| Export worker time | — | 8.64 s |
| Mesh compression | none in saved baseline | EXT_meshopt_compression |
| Spatial GPU-instancing batches | not encoded | 211 |
| Repeated instances in batches | not encoded | 1,888 |

The optimized GLB SHA-256 is:

\`3677500ab54859dea67ad9e88a4996f7504acc94cc732aaa6e1b32ae2593dbf3\`

The export contains 1,888 repeated instances across spatially partitioned 128 m cells. It retains all source mesh geometry, UVs, normals, object transforms and material-slot signatures. No polygon decimation, atlas downscaling or atlas pixel edits were applied.

The exported tree and fern mesh families each retain four material primitives. Three tree families contribute 1,025 batched instances; the Hyrcanian fern mesh contributes 449. Remaining batches cover river stones, stepping stones and repeated small props.

## Why spatial cells

The \`EXT_mesh_gpu_instancing\` extension carries per-instance translation, rotation and scale for many copies of one mesh. A single world-sized instance batch can reduce node count but make frustum culling too coarse. This export groups by mesh, material-slot signature and 128 m X/Y cell so the runtime can cull batches spatially. It does not claim that 211 batches equal a measured 211 draw calls; final draw-call behavior depends on glTFast's Unity import path, material variants, SRP batching and platform GPU.

## Required Unity packages

- Unity Editor: the repository's existing Unity 6000.7.1f1.
- URP: 17.7.0 (already pinned).
- glTFast: 6.21.0 (already pinned).
- meshoptimizer decompressor: \`com.unity.meshopt.decompress\` 0.3.0-exp.1 (added in this branch).

The optimized GLB declares \`EXT_meshopt_compression\` as required, so the meshopt decoder must resolve before import/build. glTFast documents support for both \`EXT_meshopt_compression\` and \`EXT_mesh_gpu_instancing\`; the optional decompressor package supplies the decoder for the first extension.

## Delivery and import

The exact GLB bytes are transported inside an RGBA8 PNG named \`RedBay_R63_Optimized_GLTF_Payload.png\`. That PNG is a binary transport container, not an image texture or a visual map export.

Two import paths are supplied:

1. Python, no third-party packages:
   \`python Tools/RedBay_R63_Extract_Optimized_GLB.py RedBay_R63_Optimized_GLTF_Payload.png --output RedBay_OpenWorld_Optimized_R63.glb\`
2. Unity Editor menu:
   \`DEAD-EARTH → Production → Import Optimized Red Bay R63 GLB Payload\`

The Unity menu writes the imported GLB only under \`Assets/ArtSource/RedBay/Generated\`, validates the payload header/hash/extensions and invokes the existing glTFast ScriptedImporter. It does not place the model in a gameplay scene, edit Chapter01, touch objectives, triggers, save state, terrain or NavMesh.

## Preserved world contracts

- The 1024 m × 1024 m terrain retains 1025 × 1025 vertices at 1 m spacing.
- Terrain geometry, routes, POIs, collision proxies and narrative set dressing are not decimated.
- Existing Base Color, Normal and ORM surface atlases retain their original 768 × 768 dimensions and pixels.
- No changes were made to mission identifiers, scene references, NavMesh data or gameplay logic.

## Acceptance gates still required

1. Resolve UPM packages in the actual Unity 6000.7.1f1 project and verify there are no compilation or importer errors.
2. Inspect the imported hierarchy and confirm 211 instancing extension nodes and 1,888 source instances are represented without loss of their material slots or transforms.
3. Compare overview, forest, river, coast and hero-POI views against R62. Check normals, UVs, vertex colors, transparency, clearcoat/specular and material response.
4. Verify culling boundaries at 128 m cell edges. No visible gaps, popping or incorrect bounds may be accepted.
5. Audit TerrainCollider, the current 2 m navigation sampling source and the 30° NavMesh slope contract. Do not rebuild or replace navigation data as part of this import.
6. Profile Unity Profiler and Frame Debugger in editor, then make Android Development Builds on the actual target device. Capture CPU main/render thread, GPU frame time, draw calls, batches, SetPass calls, upload time, memory and thermal behavior.
7. Only after these gates pass should the optimized source replace the previous world export in a gameplay integration scene.

## Honest scope

The R63 optimized GLB is a separate, validated export. The 3D Jutsu scene's automatic checkpoint exporter does not preserve the custom Meshopt/GPU-instancing options and enforces a 100 MiB GLB limit. For that reason the hosted scene remains at R62; this branch delivers a side-by-side optimized source import workflow. The Unity importer and Android runtime have not yet been executed in this session, so no frame-rate or device-performance improvement is claimed as measured.
