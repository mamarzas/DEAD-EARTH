# Abandoned Office — Map / Environment Candidate Intake

**Project:** DEAD-EARTH  
**Intended role:** abandoned indoor office / exploration and encounter-space candidate  
**Selection status:** SOURCE RECEIVED AND AUDITED — HOLD FOR LEVEL DESIGN  
**Production status:** STRUCTURALLY AUDITED; OPTIMIZED HANDOFF GENERATED; NOT IMPORTED INTO UNITY  
**Canonical Unity project:** repository root  
**Unity:** 6000.7.1f1 · URP 17.7.0 · Android

## Provenance

- **Title:** Office is old abandoned FREE
- **Creator:** dasy444
- **Source:** https://sketchfab.com/3d-models/office-is-old-abandoned-free-3977a108b2304b85a698f3dda1777015
- **Embedded license:** CC-BY-4.0
- **Attribution:** “Office is old abandoned FREE” by dasy444 — licensed under CC BY 4.0.
- **Original filename:** office_is_old_abandoned_free.glb
- **Source SHA-256:** `7cebb17eef8764a7473f7888173cf43fa3438160e5a67e7c6751bd0bfaa23faf`
- **Optimized handoff filename:** office_is_old_abandoned_optimized.glb
- **Optimized SHA-256:** `53b887428552e49132f63b7e4fe8a22e6e207dc976d481b57d800981d71a69c1`

## Source inspection

| Metric | Observed |
|---|---:|
| GLB | glTF 2.0 binary |
| Original file size | 42,396,824 bytes (40.43 MiB) |
| Scene nodes | 100 |
| Meshes / geometry | 47 |
| Materials | 18 |
| Embedded images | 23 |
| Triangles | 59,782 |
| Source bounds | 7.235 × 3.627 × 8.522 source units |

Bounds minimum: `[-4.1053, -0.0974, -4.2253]`  
Bounds maximum: `[3.1298, 3.5295, 4.2963]`

These source-space bounds are not proof of metre calibration. Ground contact, pivot, forward axis and real-world scale still require review.

## Optimization

The non-destructive optimized derivative is 11,395,376 bytes (10.87 MiB), a 73.12% reduction.

- Opaque RGB base-color images only were recompressed as JPEG quality 92.
- Two 4096² base-color images were reduced to 2048².
- Alpha-bearing textures and all non-color data maps were preserved.
- Geometry, triangle count, materials, node transforms, accessors, UV data and bounds remained unchanged in the structural comparison.
- Both original and optimized GLBs loaded as 47-geometry Trimesh scenes with 59,782 triangles and identical bounds.

This does not certify visual equivalence or Unity import. The source binary and optimized binary are not committed by this documentation-only change; the optimized Office file is supplied separately in the handoff bundle. It is small enough for GitHub's browser upload limit if manually added after verifying the hash and attribution.

## Intended DEAD-EARTH use

Potential role: compact abandoned interior for close-range exploration, environmental storytelling, stealth or short combat encounters. This is a candidate asset, not an authored level. Do not infer a specific chapter, mission, encounter or canonical location from the model name.

## Required production gates

1. Confirm CC BY attribution is retained in the project asset manifest.
2. Run Khronos glTF Validator and record the exact output.
3. Import with the pinned glTFast package in Unity 6000.7.1f1.
4. Review visual materials under project URP lighting; inspect roughness/normal response and texture compression.
5. Calibrate scale, pivot, axes, ground plane and bounds.
6. Inspect renderer count, shared materials, batching, static flags and occlusion.
7. Create gameplay collision separately from render meshes; review doorway, stair, furniture and cover clearance.
8. Author LODs only where camera distance and profiling justify them.
9. Test navigation, combat sightlines, traversal, occlusion and Android memory/frame time.
10. Install into a scene only after level-design approval and before/after scene diff review.

**Current decision:** retain as an audited indoor environment candidate. No prefab, collider, NavMesh, scene instance, objective, save identifier or gameplay integration is claimed.
