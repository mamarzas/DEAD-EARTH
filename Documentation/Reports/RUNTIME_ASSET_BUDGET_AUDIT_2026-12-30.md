# Runtime Asset Budget Audit — DEAD-EARTH

**Date:** 2026-12-30  
**Baseline:** canonical `main` immediately before this audit-pipeline PR: `d752adea9738b412d0f436b9d145680eaff1a459`  
**Target:** Unity 6000.7.1f1 / offline Android campaign  
**Mode:** read-only source audit. No binary model, image, Unity importer metadata or GUID is modified by the audit.

## Scope and reproducibility

This audit is a read-only parser/contract check for the project's custom GLB v2 `.bytes` model reader, full/Mobile character pairs, Unity texture metadata, the Red Bay modular-outpost source/layout contract, and imported weapon GLB resources.

The ten canonical character pairs are four pre-existing approved variants (Airman, Eldraski, Sentry and Warden) plus six generated Mobile variants (Blaze, Crow, Cypher, Marlowe, Medix and Shadow). The six Mobile assets are render tiers, not six additional base-character identities. The generator is `Tools/AssetOptimization/generate_mobile_lods.py`; regeneration is gated behind a manual workflow that refuses to commit on `main`.

## Recorded generation metrics

Across the six generated pairs:
- Vertices: 119,406 → 50,052 (58.08% reduction).
- Model payload bytes: 6,095,880 → 3,030,888 (50.28% reduction).
- Savings: 3,064,992 bytes.
- Preserved per family: 18 authored animation clips and 216 animation channels.

The Blender generator uses section-specific QEM reduction, boundary/UV/color/sharp-edge protection, bidirectional surface-distance sampling, per-corner color deviation checks and hierarchy/animation payload preservation. Per-family metrics and the historical generation manifest are under `Documentation/Reports/CharacterMobileLOD2026-12-28/`.

## Runtime and source boundaries

- `FieldModels.ResolveMobileVariant` selects a Mobile tier only for an explicit ten-family allowlist and only when its native prefab or `.bytes` payload exists; otherwise it retains the canonical base identity.
- Ajax remains on its separate identity-protected Low/Medium/full path. No replacement model, retopology or decimation is authorized by this audit.
- Texture calculations are conservative decoded RGBA8 estimates and read authored mip/max-size/sRGB metadata. They are not Android GPU memory measurements.
- The Red Bay layout has 67 placements across 17 FBX source families; each imported mesh filter participates in collider and NavMesh generation. Mesh merging/collider removal is not approved by a source-size heuristic.
- Ten weapon GLB resources use the glTFast Resources path. Missing `.meta` sidecars are reported as importer reproducibility gaps; GUIDs must be created by Unity, not invented by a script.
- A zero direct reference count is a search lead only; no texture is deleted by this tool.

## Explicit validation limits

The repository audit does **not** prove Unity Editor import/semantic compilation, material/rig fidelity, scene traversal, PlayMode, Android IL2CPP, ASTC/ETC runtime allocations, CPU/GPU timings, overdraw, thermal throttling or resident memory. Those require licensed Unity 6000.7.1f1 and representative Android hardware.

The production CI command writes a fresh machine-generated report to the ignored Unity `Library/DEAD-EARTH/Reports` directory and fails on a broken source contract. The report committed here is the documented scope/baseline, not a claim that the device gates have passed.


## Adaptive governor evidence freshness

The runtime governor now treats CPU and GPU timing as independent, bounded evidence streams. Each stream has a 2.50-second freshness window measured from the last newly received sample. Retained ring-buffer values remain useful for percentile diagnostics but cannot continue to trigger degradation or recovery after the timing provider stops delivering new frames. A monotonic clock rewind or invalid timestamp fails closed. Thermal-only evidence remains able to trigger the thermal response; recovery still requires fresh timing evidence and stable thermal state.

The runtime JSON report records per-source freshness, sample age and the configured freshness window. The policy is tested directly through the CI-linked production C# policy source and the Unity EditMode suite. These changes do not constitute a real Android device profile; actual CPU/GPU frame-time and thermal acceptance still requires named-device execution.


### Recovery after a timing-provider gap

The governor now resets each timing source's ring buffer independently when a new CPU/GPU sample arrives more than 2.50 seconds after the previous sample, or after a monotonic clock rewind. This is stricter than merely marking the last timestamp fresh: one new sample can no longer make an old 120-frame percentile window eligible again. The first decision after provider recovery therefore uses only the newly accumulated samples for that source. The policy is linked to the dependency-free CI harness and has EditMode/source-contract regression coverage.
