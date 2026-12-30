# DEAD-EARTH — Quarantine Docks Encounter Lab, Character Content and Mobile Audit

**Snapshot date:** 2026-12-30  
**Baseline:** canonical `main` at `80c4b0db8ba9a7e345a4ba24561c37d3b4123d8e` (PR #176 merge; 2026-12-30 01:52 UTC)  
**Scope:** P1 playable blockout conversion, P2 character integration reality, and static mobile-content measurement.  
**Status vocabulary:** Implemented in source / Requires Unity Editor execution / Device validation required / Blocked by source or licensing.

## Executive status

| Priority | Deliverable | Evidence-backed state | Remaining gate |
|---|---|---|---|
| P1 | Quarantine Docks encounter-ready conversion | Scenario, transactional 3-wave orchestration, alert director and separate-scene builder are merged to main | The generated `.unity` Encounter Lab and baked NavMesh are not present in the repository; run the builder in Unity 6000.7.1f1, commit verified outputs, then run EditMode/PlayMode and route QA |
| P2 | Increase genuinely integrated character model families | Correctly identified the main-branch baseline and attached the existing glTF/Humanoid acceptance pipeline to a measurable source gate; no new model is falsely counted | Actual source binary + license clearance + Unity import/Avatar/PlayMode + Android evidence are still required |
| Mobile | Content-budget audit foundation | Current-scene Editor audit reports meshes, triangles, renderer/material slots, LODs, real Android texture overrides and actor renderer counts; Python report evaluator calculates exact mip storage | Capture Android CPU/GPU frame time, memory, thermals and overdraw on named target devices |

This change deliberately does not claim that a scene was executed in Unity or that Android performance improved. The repository connector has no Unity Editor/device execution channel, and Unity's gated validation workflow requires configured license secrets and an explicit manual workflow dispatch.

## P1 — Blockout to Encounter Lab

The existing visual blockout remains unchanged at:

- `Assets/Scenes/Chapter02_QuarantineDocks_Blockout.unity`

The new generator creates a separate scene and NavMesh asset:

- `Assets/Scenes/Chapter02_QuarantineDocks_EncounterLab.unity`
- `Assets/Scenes/QuarantineDocks_EncounterLab_NavMesh.asset`

### Encounter conversion

1. Walk every imported static MeshFilter under the blockout root and author a MeshCollider only where no collider already exists.
2. Collect physics-collider NavMesh sources and bake a default humanoid agent with radius 0.35 m, height 1.87 m, climb capped at 0.30 m and slope capped at 45 degrees. The voxel resolution is 0.10 m; the tile edge is 128 voxels.
3. Validate that the bake contains actual triangles before saving it.
4. At runtime, activate the baked NavMesh and reject startup when it is invalid or has no polygons.
5. Sample the player spawn, patrol spawns and patrol posts; calculate complete paths through the relay, detainee and extraction route before spawning any encounter actors.
6. Reuse the production `FieldActor`, `EnemyCombatBrain`, `EnemySquadCoordinator`, `InteractionProbe`, `OrbitCamera`, and `MobileInputService` systems. The test loadout is runtime-only AR4/K9 configuration.
7. Run a small non-campaign objective sequence: disable the signal relay → release the detainee → eliminate the hostile squad → extract. Player death returns the actor to the insertion point.
8. Keep the Encounter Lab out of the campaign mission catalog and Build Settings. The visual-only blockout asset is not replaced.



**Generated-scene reality at this snapshot:** `Assets/Editor/QuarantineDocksEncounterLabBuilder.cs` and the complete scenario/runtime code are present, but `Assets/Scenes/Chapter02_QuarantineDocks_EncounterLab.unity` and `Assets/Scenes/QuarantineDocks_EncounterLab_NavMesh.asset` are absent from canonical `main`. Main push CI [#52658158364](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52658158364) is green for repository invariants, Roslyn and linked-source policy tests, but correctly reports `Unity tests ready: no` and `Android build ready: no`; the Unity/Android job is skipped because the licensed Editor/device gate is unavailable. The lab is therefore implemented in source, not yet delivered as an executable scene.

The detainee-release transition was hardened in PR #175: the objective phase commits only after the transactional reinforcement wave successfully spawns. A failed actor initialization rolls back the wave and leaves the detainee objective visible/retryable instead of silently bypassing the wave.

### Isolation / save safety

The player uses a private in-memory `AdventureSaveData` for the test loadout. Campaign survival, inventory, checkpoint and patrol-clear commits are disabled for lab actors. This is intentionally a test harness rather than a new story mission; the canonical 02-02 narrative remains unchanged.

### How to build and run

1. In Unity 6000.7.1f1, generate the existing visual scene using **DEAD-EARTH → Maps → Generate Chapter 02 - Quarantine Docks Blockout**.
2. Run **DEAD-EARTH → Maps → Generate Chapter 02 - Quarantine Docks Encounter Lab**.
3. Open `Chapter02_QuarantineDocks_EncounterLab.unity`, enter Play Mode and verify the four critical route segments, NavMeshAgent patrols, weapon hit registration, health/death/respawn, objective interactions and multi-touch.
4. Do not add this lab scene to Build Settings or the campaign scene catalog.

## P2 — Character model integration: exact baseline

A character profile, an enemy spawn, an archetype role, an imported source mesh, a prefab, and a device-approved runtime family are different production objects. Only a family at `runtime_approved` counts as integrated content.

### Main-branch reality at the audit baseline (rechecked after PR #176)

- The canonical main branch had **2 active enemy combat runtime families**: Sentry and Warden. The expanded base-character inventory contains 10 model families across player/NPC/enemy roles; this does not change the BLACKTIDE combat-family approval count.
- There are **50 enemy presences** across campaign layouts and 50 character/profile identities. Those are not 50 unique models.
- The expansion design catalogue contains **34 role/archetype definitions** (20 BLACKTIDE, 7 SURVIVORS, 7 INFECTED). Those are not a model count.
- The production manifest targets 20 BLACKTIDE combat model families; with two current families, the family target gap is 18.
- The first Scout candidate is not yet downloaded or imported, and its license state is `owner_confirmation_required`. It must not be used in a shipped build until that is cleared.

### Forensic review of quarantined source packages — run #4

The completed Asset Forensic Audit run [#52431329154](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52431329154) inspected the immutable `AssetStaging/SourceAssets` intake, not the Unity runtime:

- 29 original source packages totaling 1,642,106,429 bytes; all 29 SHA-256 checksums passed.
- 23 nested ZIP archives extracted within bounded rules; 382 extracted files inventoried; zero extraction/parse errors.
- 15 model records received static GLB/USDZ geometry/material/UV/skin inspection; the preview pass rendered 29/29 supported model entries with zero unsupported/render failures.
- Eight exact duplicate-hash groups were identified. These are primarily repeated material/channel maps; they are not automatically redundant assets and must not be deleted blindly.
- None of these results establishes license rights, attribution, Humanoid compatibility, material fidelity, Unity import, collision or runtime approval. The contact sheet is a geometry triage aid; several previews use Assimp fallback and do not constitute material/look-dev sign-off.

| Candidate | Static facts | Decision for character production |
|---|---|---|
| `combine_hazmat.glb` | 46,105 vertices; 64,961 triangles; 17 materials; 35 images; one skin with 117 joints; zero animation clips | Best rigged-source candidate in this intake for further review, but not a usable family yet. Verify creator/license/attribution, inspect skeleton naming and bind poses, retarget a complete locomotion/combat set, reduce materials/textures and build a tested Humanoid prefab before promotion |
| `soldier_character.glb` | 16,165 vertices; 22,793 triangles; 5 materials; nine images; no skin; zero animation clips | Static mesh only. Requires valid rigging/weights/Avatar and full animation pipeline; not a runtime character |
| `blacktail.zip` | 18,923 vertices; 24,503 triangles; one skin with 8 joints; zero animation clips | Eight-joint skeleton is not a production humanoid rig. Do not classify as a BLACKTIDE character without source-context and identity review |
| Clone / PMC / Overwatch-named packages | Mixed FBX/OBJ packages; some high polygon/material counts; preview/technical records only | Hold in quarantine. Verify exact rights and attribution first; recognizable third-party franchise/character content must not enter the commercial game without explicit compatible rights |

The intake README explicitly defines `AssetStaging/SourceAssets` as non-runtime source quarantine and requires provenance/license, DCC review, Unity import settings, stable .meta, prefab/runtime integration and target-device validation before promotion. The forensic tool does not verify copyright/license status. The 18 separately staged Poly Haven props are CC0-1.0, but their manifest still records `runtimeApprovedCount: 0`; they remain source/importer-prep content, not integrated scene props or character families.

**P2 decision:** No candidate from the forensic intake is admitted as a new BLACKTIDE runtime family in this update. Do not copy one into `Assets/` or assign it to an enemy profile merely because a GLB/FBX parses or a preview renders.


### Existing work that is not yet accepted as production content

| Work item | Current state | Why it does not yet increase the approved runtime count |
|---|---|---|
| Ajax GLB / animation integration PR #162 | Open, non-draft, **not mergeable**; 109 commits ahead and 151 behind current main | The candidate source audit reports 291,194 triangles and 155,476 vertices; it modifies shared FieldActor/ActorEmbodiment/WeaponController/runtime files. A selective rebase/replay is required; do not merge the stale branch wholesale. Its generated candidate still lacks Unity Avatar/PlayMode/Android proof |
| Character LOD PR #140 | Closed as superseded after PR #176 | All six Mobile payloads entered main through #167; the Blender generator, measured reports and current-runtime auditor were recovered in #176. Its history remains available; no outstanding unique payload needs a merge |
| Rocketbox/animation catalog PRs | Catalog/recipe work | Catalog entries and motion recipes do not supply a licensed, source-controlled, tested model family |
| Blacktide Scout candidate | Not imported | License confirmation, binary source, import, LOD and runtime gates are incomplete |

Six real Mobile LOD payloads (Blaze, Crow, Cypher, Marlowe, Medix and Shadow) were brought from the existing runtime-asset-quality PR #140 using their original Git blob/LFS pointer and .meta identities. Their measured source/target pair metadata reports 58.1% aggregate vertex reduction and 50.3% payload-byte reduction, with 18 clips / 216 animation channels preserved. These are six additional render tiers, not six new unique base families. FieldModels now selects them on mobile Performance or adaptive Mobile-tier requests for subsequent spawns; already spawned actors are not destructively hot-swapped. The connected Meshy and Creations3D accounts each reported zero available credits; no newly generated external model is claimed. Unity import, runtime playback and Android device certification remain outstanding.

**Current canonical asset audit (PR #176, main CI #52658158364):**
- 47 GLB-derived `.bytes` payloads; 10 full/Mobile character pairs; 51 image sources. The runtime budget audit passes structurally and flags the missing Ajax runtime source/prefab.
- Across the six generated pairs Blaze/Crow/Cypher/Marlowe/Medix/Shadow: 119,406 → 50,052 vertices (**58.08% reduction**); 6,095,880 → 3,030,888 bytes (**50.28% payload reduction**, 3,064,992 bytes saved). Historical generation metrics record 18 authored clips / 216 animation channels per family preserved.
- The all-pairs measurements are recorded in `Documentation/Reports/CharacterMobileLOD2026-12-28/`; family reductions range from 40.8% (Marlowe) to 65.7% (Warden). These are reduced render tiers and smaller source payloads, not additional base-character families.
- 51 image sources occupy 9.16 MiB on disk; the conservative uncompressed RGBA8 decoded estimate is **210.50 MiB** before compression/mips/runtime residency. This is not a GPU-memory measurement.
- 17 Red Bay modular FBX sources cover 67 placements; 17/17 lack committed Unity `.meta` sidecars. Ten imported weapon GLBs total about 38.1 MiB and 10/10 lack committed `.meta` sidecars. Unity must generate and validate importer metadata; do not invent GUIDs.
- Ajax remains the specific P2 blocker: the player prefab says `modelName: Ajax`, but neither `Assets/Resources/Models/Ajax.bytes` nor `Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab` exists on main. The active runtime therefore still falls back instead of loading the approved rigged candidate.

**Main CI #52658158364:** 321 repository Python tests + 24 tooling tests passed; the asset budget audit passed its source contracts; Roslyn parsed 192 C# files; linked-source encounter policy passed 333 assertions; mobile runtime budget policy passed 14 assertions. Unity and Android jobs were skipped, with `Unity tests ready: no` and `Android build ready: no`.



### Reproducible asset-pipeline recovery — PR #176

The stale PR #140 was closed as superseded, but its valuable source tools were recovered selectively and adapted to the current architecture:

- `Tools/AssetOptimization/generate_mobile_lods.py` is the pinned Blender QEM source generator for the six existing Mobile tiers. It protects UV/material seams, boundary/sharp edges, colour deviation and bidirectional surface error while retaining hierarchy/animation payloads.
- `scripts/audit_runtime_asset_budgets.py` validates the current ten-family Mobile allowlist, custom GLB payloads, source texture importer settings, Red Bay modular geometry/layout and weapon GLB importer state. It is now part of normal Unity CI repository-audit execution.
- `.github/workflows/mobile-character-lod-generation.yml` is manual-dispatch only, requires explicit confirmation, pins Blender 4.5.16 and refuses to commit on `main`. It can regenerate only the six named Mobile payloads and metrics on a reviewed feature branch; Ajax, source master files, weapons and quarantined original source archives are excluded.
- No LOD was regenerated during this integration. The committed binaries are the same already-present main-branch payloads; Unity-import metadata/PlayMode/device proof remains open.

### Recommended character-production sequence

1. Complete PR #162's source/Unity Humanoid import and verify skeleton, scale, materials, animation retargeting and protagonist runtime behavior.
2. Resolve the character budget mismatch between the art bible and the expansion production manifest before batch generation. Treat the tighter art-bible first-pass combat range (12–20k LOD0) as the current review target until device profiling justifies a different ceiling; do not silently assume that a 40k LOD0 manifest target is mobile-safe.
3. Integrate one new BLACKTIDE scout family end-to-end before expanding the batch: source/license hash → glTFast import → Humanoid Avatar → LODGroup → animation clips → production prefab → Chapter 01 PlayMode → Android device report.
4. Only then scale the same approved family recipe into additional modular role variants. Gear/material variants count as a new family only when the production manifest explicitly approves the distinct mesh/prefab and its runtime evidence.
5. Keep the current `EnemyCharacterProductionPipeline` acceptance states authoritative: `design_only → candidate_external_unreviewed → source_imported → prefab_built → technical_approved → runtime_approved`.

## Mobile — static measurements and engineering formulas

The Editor audit reports scene-authored complexity, effective Android texture dimensions, explicit Android format and mipmap policy. A runtime MobileRuntimeBudgetGovernor now samples CPU/GPU FrameTiming where supported and Android API 29+ thermal status, with bounded hysteresis and reversible quality overrides. PR #172 fixed a GPU-only telemetry false-negative: valid GPU timing can now drive pressure/recovery when CPU timing or thermal status is unavailable, and recovery requires every available timing source to satisfy the threshold. Unsupported platform data remains explicitly unavailable; no static estimate is treated as a measured device-performance pass.

### Frame-time budget

The reference target is 30 FPS:

`T_{frame}=1000/FPS=1000/30=33.333\ldots\,ms`

A real performance acceptance report must capture CPU and GPU frame time separately on a named device and build configuration. The target is not passed merely because CPU+GPU estimates sum to less than the budget; overlap, synchronization, thermal and presentation timing must be measured.

### Texture memory

The Python evaluator sums every mip level rather than applying a coarse 4/3 approximation:

- RGBA32 mip chain: `Σ(W_i × H_i × 4)` bytes, where each mip dimension is halved with a minimum of 1.
- ASTC block-compressed mip chain: `Σ(ceil(W_i/b_w) × ceil(H_i/b_h) × 16)` bytes for every mip. The 16-byte block payload and edge blocks are counted at each mip level.

Only an explicit Android TextureImporter override is attributed to an Android format. Automatic or non-overridden formats remain unknown; they are not silently reported as ASTC.

### Current-scene audit

Run **DEAD-EARTH → Production → Audit Current Scene - Mobile Content Budget** with the scene you intend to audit open. The Editor writes:

`Library/DEAD-EARTH/Reports/QuarantineDocksMobileAudit.json`

Then run:

`python scripts/audit_quarantine_docks_mobile.py`

The report includes mesh triangles, renderer counts, material slots, LOD groups, realtime light count, unique texture samples, explicit Android texture overrides, actor skinned-renderer/material-slot maxima and the 30 FPS frame budget. Missing device measurements remain marked `NOT_CAPTURED`.

### Device-validation gate

Before setting an optimized budget as passed, capture a Development IL2CPP build on at least the declared low-tier and target-tier Android devices:

- CPU main-thread and render-thread frame times (p50/p95/p99).
- GPU frame time (p50/p95/p99), overdraw and render-pass cost.
- Texture and graphics memory at scene steady-state and peak.
- Visible character count, skinned renderer/bone count, draw submissions and material switches.
- Thermal state and sustained FPS after a repeatable 10-minute encounter loop.
- Cold start, scene transition, first-use texture upload and memory after leaving/re-entering the lab.

Record device model, SoC/GPU, OS, screen resolution, API, graphics backend, Unity build hash, quality level, resolution scale and test duration with each report. Compare identical route, camera, enemy count and input sequence; otherwise the comparison is not controlled.

## Tool and dependency selection

| Tool / project | Decision | Technical reason |
|---|---|---|
| Built-in `UnityEngine.AI.NavMeshBuilder` | Use now | Already used by DEAD-EARTH and can author a baked NavMesh without introducing a runtime package dependency |
| AI Navigation package | Defer | It adds NavMeshSurface/Link/Obstacle high-level components, but the Encounter Lab only needs a static bake and runtime NavMeshData activation |
| glTFast | Keep | Already installed and is the project's glTF import path |
| meshoptimizer / gltfpack | Candidate offline optimization tool | Can optimize vertex cache/fetch, quantize geometry, merge meshes, simplify/resample animation and reduce glTF size; run only on source copies and validate the resulting extensions in the exact glTFast + meshopt decoder versions |
| ProBuilder | Optional authoring tool, not a runtime dependency | Useful for future authored modular collision/greybox meshes, but not required to turn this existing blockout into a tested encounter |
| New paid 3D generation | Blocked by zero credits | No paid generation submitted and no external model is falsely marked integrated |

No package manifest or lockfile change is made by this work.

## Character representation clarification — 2026-12-30

The six Blaze/Crow/Cypher/Marlowe/Medix/Shadow Mobile payloads are **rigid hierarchy transform-animated render tiers**, not six skinned Humanoid models. `FieldModels.Read(byte[])` creates per-node MeshFilter/MeshRenderer geometry from POSITION and COLOR_0 and drives each node through legacy Animation transform curves. The current reader does not consume skin weights, joint indices, bind poses or a SkinnedMeshRenderer.

They are useful lower-cost silhouettes and retain exact node/animation parity, but they do not prove anatomically correct skeletal deformation. Their 58.1% aggregate vertex reduction and 50.3% payload reduction are geometric/size metrics only. A future native skinned model must independently pass valid Unity Humanoid Avatar, four-influence skin weights, bind-pose validation, weapon socket, animation controller state coverage, LOD and real device profiling. This distinction is enforced by `audit_character_runtime_admission.py` so static Mobile-tier admission cannot be misreported as new skinned character integration.
