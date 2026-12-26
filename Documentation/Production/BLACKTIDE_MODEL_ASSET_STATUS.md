# BLACKTIDE character model asset status

**Status date:** 2026-12-24  
**Scope:** source candidates for the 20 BLACKTIDE archetypes. This is an asset-intake record, not a production-ready claim.

## Current project state

- Runtime character model families still referenced by Chapter 01: Sentry and Warden.
- The 20 BLACKTIDE archetypes and 50 enemy profiles are integrated as design/runtime data.
- No new character mesh binary, rigged prefab, LOD package or animation set was added to the repository in this pass.
- BT-01 Scout has a candidate model reference; all other archetypes remain design-ready/source-model pending.
- Human character prompts now include a mandatory final Skin Enhancer microdetail pass. It must preserve pores, natural redness, small spots, scars, asymmetry and roughness; it must not smooth or beautify the face.

## Candidate A — BLACKTIDE Scout (Creations3D)

| Field | Value |
|---|---|
| Model ID | 3ceebz4plbPjduTH5IrB |
| Source format | GLB |
| File size | 364,588 bytes |
| Triangle count | 17,914 |
| Height | 1.82 m |
| Dimensions | 0.454 × 1.820 × 1.538 m |
| Intended use | BLACKTIDE Scout visual candidate |
| Rig / skin weights | Not verified |
| UV / PBR / texture channels | Not independently verified |
| Animation / deformation | Not verified |
| LOD / collision / prefab | Not created or verified |
| Repository binary | Not present |
| State | NEEDS WORK |

The model export endpoint returned a temporary signed GLB link, but this session could not transfer the binary into the repository. Do not treat the model as integrated or runtime-ready.

## Candidate B — Shared humanoid base candidate (Meshy)

| Field | Value |
|---|---|
| Model task ID | 01a29541-ce1a-76f8-90bd-0706b21cdcf8 |
| Name | dead_earth_soldier |
| License reported by Meshy | CC0 |
| Geometry resolution | 4K |
| Dimensions | 0.724 × 1.901 × 0.453 m |
| Topology | Triangle |
| Texture state | Textured |
| Rig-check task | 01a2a6bb-10b2-71e1-b344-12459da4b81a |
| Rig-check result | SUCCEEDED — riggable, animatable, biped |
| Rig actually generated | No |
| Unity Humanoid mapping | Not verified |
| Repository binary | Not present |
| State | NEEDS WORK |

The rig check confirms that Meshy's vision-based check considers this model suitable for a biped rig. It does not mean the model has been rigged, downloaded, retargeted, imported into Unity or accepted by FieldActor.

The Meshy download request was rejected by the connected Free account with “Please upgrade plan to download models”. The connected Meshy balance is now 0. No further generation, remesh or rigging task can be started in this pass. Do not attempt another paid generation.

## Production acceptance gates

A candidate becomes READY only after all of these are satisfied:

1. Source file is present in the repository or an approved asset store with recorded license/provenance.
2. Scale, forward axis, pivot, neutral pose and bounds are measured from the actual file.
3. Humanoid skeleton and bind poses map to the shared rig contract.
4. Skin weights and deformation are inspected at shoulders, elbows, wrists, hips, knees, ankles and neck.
5. UV0, tangents, normals and Base Color / Normal / Metallic / Roughness maps are present and verified.
6. Material count and texture memory fit the Android budget.
7. LOD0 / LOD1 / LOD2 are actual geometry derivatives, not just distance culling.
8. Weapon mount, hand grip, muzzle origin and animation event hooks match the existing actor contract.
9. Prefab integration is explicit and compatible with the custom model loader and FieldActor.
10. Unity Editor, Play Mode and Android/device QA pass in the final validation phase.

Until then the state is NEEDS WORK or BLOCKED. Do not change an archetype to READY based on a generation prompt, preview image, task status or rig-check alone.


## Creations3D metadata refresh — 2026-12-25

The connected Creations3D workspace confirms model 3ceebz4plbPjduTH5IrB is ready and exports as GLB: 364,588 bytes, 17,914 triangles, dimensions 0.4536 × 1.8200 × 1.5377 m. This is the purpose-built BLACKTIDE Scout candidate and is a stronger art-direction match than the generic Army Character 1 upload.

The export action returned a temporary signed download URL, but the current connector/runtime did not provide a materialized binary that could be committed. The model therefore remains external and is **not** counted as repository-imported. Rig/skin weights, Humanoid mapping, UV/PBR channels, deformation, animation clips, weapon sockets, LODs and Android performance still require inspection of the actual GLB in Unity/Blender. Preserve the existing Ajax identity and do not mark the candidate READY based on account status or metadata alone.
