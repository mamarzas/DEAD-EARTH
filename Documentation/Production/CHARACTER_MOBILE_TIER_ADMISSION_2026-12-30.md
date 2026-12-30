# Character Mobile Tier Admission — 2026-12-30

## Admission result

Six LFS-backed mobile LOD payloads from the existing runtime-asset-quality work are being brought onto the Encounter/Mobile branch using their original Git blob and LFS pointer identities. Their source models are already in the project; these are optimized render tiers, not six new unique character families.

| Character | Vertices full → mobile | Vertex reduction | Payload full → mobile | Payload reduction | Sections | Animation |
|---|---:|---:|---:|---:|---:|---:|
| Blaze | 22,578 → 7,974 | 64.7% | 1,134,240 → 489,260 B | 56.9% | 12 | 18 clips / 216 channels |
| Crow | 15,180 → 6,900 | 54.5% | 807,432 → 441,080 B | 45.4% | 11 | 18 clips / 216 channels |
| Cypher | 21,774 → 7,728 | 64.5% | 1,098,724 → 478,432 B | 56.5% | 12 | 18 clips / 216 channels |
| Marlowe | 14,544 → 8,616 | 40.8% | 779,488 → 516,608 B | 33.7% | 11 | 18 clips / 216 channels |
| Medix | 21,714 → 10,512 | 51.6% | 1,096,048 → 600,948 B | 45.2% | 12 | 18 clips / 216 channels |
| Shadow | 23,616 → 8,322 | 64.8% | 1,179,948 → 504,560 B | 57.2% | 12 | 18 clips / 216 channels |

**Aggregate:** 119,406 → 50,052 vertices (58.1% lower); 6,095,880 → 3,030,888 bytes (50.3% lower).

The branch therefore adds six real mobile render-tier payloads. It does **not** add six unique base character identities. The ten base families enumerated in the admission manifest remain ten; the four existing project Mobile tiers plus these six yield ten mobile tiers, subject to payload audit and Unity runtime resolution.

## Runtime integration

The project’s existing FieldModels loader resolves the optional Mobile suffix using the custom GLB-derived .bytes format and falls back to the full-detail family when a tier is absent. This admission preserves the six original LFS pointer blobs and their original .meta GUIDs. No third-party model is introduced and no licence state is inferred from this optimization.

## Quality evidence

The upstream generator used Blender 4.5.16 LTS QEM collapse with source-seam delimiters. The reported geometric gates were bidirectional sampled surface p95 ≤ 0.75% of character height and maximum deviation ≤ 1.75%. Node hierarchy, 18 named clips, 216 animation channels, interpolation modes and animation sampler float values were preserved.

This branch adds an independent GLB pair audit that re-reads the hydrated binary payloads, checks chunk bounds, node/child topology, clip/channel signatures, measured vertex counts and file byte sizes. The upstream geometric surface-distance metric is retained as provenance; this new audit does not pretend to recompute it.

## Acceptance state

- Git pointer and .meta identity: source-controlled.
- LFS binary payload: must be hydrated by CI before the audit; an unresolved pointer is a hard failure.
- Hierarchy/animation parity and measured reductions: checked by the new Python audit.
- FieldModels Resource resolution: source contract checked.
- Unity import, scene playback, animation visual QA and target-device GPU/thermal certification: still require Unity Editor/Android execution.

## Runtime representation boundary

The six `Resources/Models/<Family>Mobile.bytes` tiers use the project's custom GLB v2 subset, not a standard skinned-humanoid pipeline. `FieldModels.Read(byte[])` creates a `MeshFilter` + `MeshRenderer` for each rendered node, consumes only `POSITION` and `COLOR_0), and binds legacy `Animation` curves to node `Transform.localPosition`, `localRotation` and `localScale`. The current reader does not import JOINTS_0/WEIGHTS_0, inverse bind matrices, bind poses or `SkinnedMeshRenderer`.

This is a valid, low-cost rigid-part transform-animated representation for the six existing Mobile render tiers. It must not be counted as a skinned human model, a Humanoid Avatar, or production-ready anatomical deformation. These tiers retain hierarchy/animation parity, but their vertex count and byte reduction are not proof of skeletal deformation quality.

A future skinned candidate must enter as a separate native Unity character prefab. Acceptance requires a valid Humanoid Avatar, SkinnedMeshRenderer, bind-pose and bone-array parity, normalized maximum-four skin influences, verified weapon socket, required runtime state clips, four LOD levels, skin/SSS visual review, PlayMode deformation tests and Android device profiling. No current `.bytes` Mobile payload is silently promoted through that path.
