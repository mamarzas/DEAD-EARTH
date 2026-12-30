# DEAD-EARTH — Mobile Character LOD Generation

Generator: Blender 4.5.16 LTS COLLAPSE QEM with source-seam delimiters and measured geometric/color error gates.

| Character | Vertices (full → Mobile) | Vertex reduction | Bytes (full → Mobile) | Payload reduction | Sections | Clips / channels |
|---|---:|---:|---:|---:|---:|---:|
| Blaze | 22,578 → 7,974 | 64.7% | 1,134,240 → 489,260 | 56.9% | 12 | 18 / 216 |
| Crow | 15,180 → 6,900 | 54.5% | 807,432 → 441,080 | 45.4% | 11 | 18 / 216 |
| Cypher | 21,774 → 7,728 | 64.5% | 1,098,724 → 478,432 | 56.5% | 12 | 18 / 216 |
| Marlowe | 14,544 → 8,616 | 40.8% | 779,488 → 516,608 | 33.7% | 11 | 18 / 216 |
| Medix | 21,714 → 10,512 | 51.6% | 1,096,048 → 600,948 | 45.2% | 12 | 18 / 216 |
| Shadow | 23,616 → 8,322 | 64.8% | 1,179,948 → 504,560 | 57.2% | 12 | 18 / 216 |

Total: 119,406 → 50,052 vertices (58.1% reduction); 6,095,880 → 3,030,888 bytes (50.3% reduction).

Quality gates are calibrated against the four existing project-approved Mobile pairs: bidirectional sampled surface p95 ≤ 0.75% of character height; maximum sampled deviation ≤ 1.75%; per-node RGB interpolation ceilings are bounded by measured approved-pair error. The source rig node topology, 18 named clips, 216 animation channels, interpolation modes and animation sampler float values are preserved.

This is Blender geometry/format validation, not Unity Editor, PlayMode, Android GPU, thermal or frame-time certification. See the accompanying runtime asset audit and validation status.


## Canonical repository integration — 2026-12-30

The six Mobile payloads described by this report are now present in canonical `main` and are selected by `FieldModels.ResolveMobileVariant` on the supported low-quality mobile tier. They remain six render tiers across existing character families, not six new enemy identity/model families. The ten-pair full/Mobile inventory is now also checked by the repository's read-only runtime asset audit. The original generation measurements remain historical source-generation evidence; they do not prove Unity import, PlayMode animation, Android texture compression, GPU frame time or device memory.

The reproducible Blender generator is retained under `Tools/AssetOptimization/generate_mobile_lods.py`. Regeneration is a manual, non-main-branch workflow only; it requires reviewed source LFS payloads and must not run directly against `main`.
