# BLACKTIDE character model asset status

**Status date:** 2026-12-31  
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
| Rig / skin weights | **Absent**: 0 skins, 0 joints, no JOINTS_n / WEIGHTS_n attributes |
| UV / PBR / texture channels | 1 UV0 set, no UV issues, 1 material; Base Color + ORM + NormalGL, all 1024² WebP; normals and tangents present |
| Animation / deformation | **Absent**: 0 animation clips, 0 morph targets; deformation review not applicable until rigging |
| LOD / collision / prefab | Not created or verified |
| Repository binary | Not committed; exact source bytes retained in Creative Claw storage and downloaded to a verified CI artifact |
| Prompt / requested texture | A-pose; actual 3×1024² WebP maps and one ORM/normal/base-color material verified from source bytes |
| Prompt identity fit | Gear/role fit Scout; Tarin-specific facial traits are not encoded in the generated prompt and the face may be obscured by helmet/visor |
| Workspace copy | Original bytes fetched through CI preflight artifact and SHA-256 rechecked locally; no binary committed to Git |
| Creative Claw asset ID | 2a634b80-cd88-4469-badd-ea77af3581bb |
| Creative Claw permanent URL | https://cdn.creativeclaw.co/u/8beccc2a/3d-models/3c6c5ba7-adb7-43aa-af05-4e66f2bb1c07.glb |
| State | NEEDS WORK |

The source bytes were fetched from the Creative Claw permanent URL by GitHub Actions External Character Source Preflight run `52906385515` (run 2), then downloaded and SHA-256 verified locally. Exact SHA-256: `3e18ee2482b2e1839680043610e51ae2005acc2714f7f78355b97396c30ee5fc`. The forensic run reports 2/2 checksum matches, zero parse errors and zero duplicate hashes. The GLB contains 11,088 vertices, 17,914 triangles, one mesh, one primitive and one material; one valid TEXCOORD_0 set; three 1024×1024 WebP images; normals and tangents; no skin, no joints, no animation and no morph targets. The model is structurally parsed, but it is still not imported into Unity and no prefab/runtime promotion has occurred.

**Axis/bounds warning:** the actual normalized-int16 POSITION bounds combined with the full node transform chain yield approximately X=0.4536 m, Y=1.8200 m and Z=1.5377 m; the node chain contributes a net 0.91 scale and +0.91m Y translation. The long Z extent is consistent with a horizontal span, but the forward axis remains unverified. Confirm the scene orientation, pelvis/root, facing direction and A-pose in a DCC viewer before changing rotation or scale. Do not apply a guessed 90-degree rotation.

**Identity warning:** the generated prompt describes a low-profile helmet and dark visor but does not encode Tarin Vale's canonical face (narrow cheekbones, hooked nose, healed brow cut, close stubble and chipped incisor). Until the imported geometry is reviewed, do not claim this is a faithful Tarin model; it may be better classified as a generic BLACKTIDE Scout candidate.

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

A second Meshy task, `36d80fde-cb8e-4ac4-8faf-9e041046e25e`, was also found with the same model name/prompt and nearly identical dimensions. Do not count it as a second character family; select one revision only after a source binary becomes downloadable.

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


## Actual GLB byte audit — 2026-12-31 (supersedes earlier pending-audit statements)

### Source-preflight evidence

- GitHub Actions External Character Source Preflight run: `52906385515`, exact branch head `15e5ca873ba8fa0797aba5ea349881fae803361b`, conclusion `success`.
- Two original GLB files downloaded to an ephemeral runner, parsed by the repository's forensic auditor and independently checked against SHA-256; `checksumPass=2`, `checksumFail=0`, `checksumMissing=0`, `errors=0`.
- Artifact ID `18304873613`, retention through 2027-01-07. The same source bytes have also been downloaded into the current engineering workspace. Neither source binary was committed to Git.

### Importer compatibility

The Tarin file requires `EXT_meshopt_compression`, `EXT_texture_webp` and `KHR_mesh_quantization`. The project manifest already lists `com.unity.meshopt.decompress 0.3.0-exp.1`; glTFast 6.21.0 supports the meshopt and quantization paths, but its stock feature table does not list WebP import support. A WebP-to-PNG/JPEG compatibility derivative would need its own version and SHA-256 while the original remains byte-identical. Do not patch the original source in place.

### Promotion decision

Tarin is currently a **static visual candidate only**, not a humanoid candidate: no skeleton, no skin weights and no clips. The 17,914-triangle source count fits the combat LOD0 envelope (40,000 maximum), but there are no authored LOD1/2/3 derivatives. Keep its production state at `candidate_external_unreviewed` until texture compatibility, DCC visual review, new rig/weights, required BLACKTIDE animation coverage, LODs, sockets and Unity/Android validation all pass.
