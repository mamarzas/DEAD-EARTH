# Abandoned map asset optimization — 2026-12-25

**Project:** DEAD-EARTH  
**Unity target:** 6000.7.1f1 · URP 17.7.0 · Android  
**Scope:** non-destructive source audit and texture-only GLB optimization  
**Unity integration status:** NOT IMPORTED; NO PREFABS OR SCENES MODIFIED

## Results

| Asset | Original | Optimized | Reduction | Public redistribution |
|---|---:|---:|---:|---|
| Office is old abandoned FREE | 42,396,824 B (40.43 MiB) | 11,395,376 B (10.87 MiB) | 73.12% | CC BY 4.0 with attribution |
| Abandoned City Street | 37,951,716 B (36.19 MiB) | 31,262,648 B (29.81 MiB) | 17.63% | Private handoff only; do not publish the binary |

The office optimization is below GitHub's 25 MiB browser-upload threshold. Both original files are below the 100 MB Git object limit, so Git LFS is not technically required for these two files. The optimized office GLB is also below the browser threshold. The optimized city file remains private because its embedded provenance identifies Sketchfab Standard licensing.

## Exact operation

- Original GLBs were kept immutable.
- Only opaque RGB images referenced exclusively as glTF `baseColorTexture` were recompressed to JPEG quality 92.
- Eligible base-color textures larger than 2048 px on the longest edge were downsampled to a maximum 2048 px.
- Alpha-bearing images and Normal, Metallic/Roughness, Occlusion and Emissive maps were preserved.
- GLB bufferViews were repacked with 4-byte alignment; bufferView offsets/lengths, embedded image MIME types and buffer length were updated.
- Meshes, primitives, accessors, node transforms, UV data, materials and source-space bounds were not intentionally changed.

## Validation actually run

The original and optimized files were loaded with Trimesh. For each pair, geometry count, total triangle count and world bounds matched:

| Asset | Geometry | Triangles | Bounds size (X × Y × Z) |
|---|---:|---:|---:|
| Office | 47 | 59,782 | 7.235 × 3.627 × 8.522 |
| City | 92 | 15,767 | 22.757 × 5.514 × 28.000 |

This verifies structural loading and geometry/bounds invariance in Trimesh only. Khronos glTF Validator, Unity/glTFast import, visual texture review, LOD, collider, NavMesh, occlusion, Android memory and frame-time tests have NOT been run. No production-ready or playable-map claim is made.

## Provenance and license

### Office
- Title: Office is old abandoned FREE
- Creator: dasy444
- Source: https://sketchfab.com/3d-models/office-is-old-abandoned-free-3977a108b2304b85a698f3dda1777015
- Embedded license: CC-BY-4.0
- Required credit: “Office is old abandoned FREE” by dasy444 — licensed under CC BY 4.0.
- Source SHA-256: `7cebb17eef8764a7473f7888173cf43fa3438160e5a67e7c6751bd0bfaa23faf`
- Optimized SHA-256: `53b887428552e49132f63b7e4fe8a22e6e207dc976d481b57d800981d71a69c1`

### City
- Title: abandoned city street for games
- Creator: dasy444
- Source: https://sketchfab.com/3d-models/abandoned-city-street-for-games-0232bce6a27d477c947b6ef4e985fff2
- Embedded license: Sketchfab Standard
- Source SHA-256: `a609fd1335561a5a497c90df52d0d702bbd2f91feaa8be93c11320ecebb967f2`
- Optimized SHA-256: `e8bd2abe91a04f28f0cb4e3dc61565b897cbde7220ab0fbfb3a08b92bf9d1238`
- The optimized derivative is for private handoff only. Do not commit or distribute either binary publicly without an explicit redistribution grant.

## Project boundary

The existing `Documentation/Production/ABANDONED_CITY_STREET_MAP_INTAKE.md` remains authoritative for the city candidate's selection and HOLD FOR LEVEL DESIGN status. This work does not assign a chapter or mission, replace Chapter 02's blockout, or touch Chapter 01 / Red Bay. No objective, patrol, save ID, build setting, gameplay data or scene was changed.

Recommended future source paths after license review:

```text
Assets/ArtSource/Maps/AbandonedOffice/office_is_old_abandoned_free.optimized.glb
Assets/ArtSource/Maps/AbandonedCityStreet/  # private/licensed source only
```

Use the committed `Tools/AssetPipeline/optimize_glb_basecolor.py` for repeatable texture-only optimization. Unity import should remain a separate explicit gate: calibrate scale/pivot/axes, inspect materials and texture compression, then author colliders, LODs, occlusion and navigation only after level-design approval.
