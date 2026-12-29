> **Superseding status update — 2026-12-28:** The former intake/download blocker is resolved. The original Tripo source GLB, existing rigged GLB and three original front/rear/profile JPEGs have all been downloaded by GitHub Actions, verified by SHA-256, and committed to Git LFS. The two GLBs are byte-identically staged under `Assets/ArtSource/Characters/Ajax/`. Khronos validation reports 0 errors for both files (the rigged GLB has one documented non-root skinned-mesh warning). Structural metrics and the transform-scale risk are in `AJAX_MODEL_STRUCTURAL_AUDIT_2026-12-28.md`. The current Editor candidate builder is committed but has not been run in Unity; no prefab/avatar/runtime/Android validation is claimed. See `AJAX_HUMANOID_INTEGRATION.md` for current state. Earlier statements in this research report saying the model binaries were not yet downloaded/committed refer to the pre-ingestion state and are superseded by this update.

---

# Ajax 3D Reconstruction Pipeline Research — 2026-12-28

## Decision

**Do not spend credits generating a second Ajax model yet.** The current repository already records a Tripo H3.1 multi-view source job and a completed Meshy/Higgsfield rigging job from the same reference set. The original and rigged GLBs are still external candidates: the repository explicitly says they have not been downloaded, imported or accepted by Unity. The current connected Makemancer workspace cannot resolve the recorded job, its Ajax asset search returns no result, and the connected Meshy / Makemancer / Creations3D generation balances are zero. No new paid generation was submitted.

For a new independent reconstruction experiment, the best GitHub-discovered match is **TRELLIS Studio 3.22 — High Detail · Pixal3D · Multi-view**, not the base Microsoft TRELLIS.2 single-image path. It accepts a front image plus one to three complementary side/back images and documents a high-detail 1024 reconstruction, a second detail pass and a two-million-triangle target. This is the closest documented fit to the three separate images supplied in this intake. The 12,000-triangle Game Asset profile is explicitly excluded for Ajax because the current Ajax appearance lock forbids reduction/remeshing/downsampling without separate approval.

TRELLIS Studio is an independent community application, not a Microsoft product. Its wrapper is MIT licensed, but model weights, image-editing weights, CUDA libraries, Blender components and animation sources retain their own licenses. In particular, its documentation identifies FLUX.2 Klein Base 9B weights with non-commercial terms for UltraTex. Do not enable a dependency or profile for DEAD-EARTH until its exact model terms are cleared for the project's intended commercial distribution.

## Intake images and view mapping

The supplied set is inventoried in `ArtSource/Ajax/References/ReferenceManifest.json`.

| View | Intended use | Use in 3D input |
|---|---|---|
| Front | Canonical face, chest, vest layout, hand positions and full-body silhouette | Input 1 — front |
| Rear | Rear plate carrier, rear pouches, straps, belt and trouser silhouette | Input 3 — back |
| Profile | Nose/beard silhouette, neck tattoo, side pouch and skull patch | Input 2 — side |
| Four-panel composite | Cross-check of front/rear/profile continuity and visual review | QA only; do not combine with its component photos as a fourth camera |

The three independent photographs are the correct initial multiview input. The composite currently repeats a profile rather than providing four confirmed orthogonal cardinal views; it must not be misrepresented as a true front/left/back/right capture. Do not use synthetic missing views to infer asymmetric tattoos, hidden pouches or gear placement without human approval.

**Important repository intake state:** the manifest contains exact source filenames, dimensions and SHA-256 fingerprints, but the four binary image files have not yet been committed to GitHub. Do not treat the manifest as proof that the photographs are present in the repository. Target paths are reserved under `ArtSource/Ajax/References/`; binary upload remains an open intake gate.

## GitHub tool comparison

### 1. TRELLIS Studio — best research candidate for a fresh multi-view master

Repository: https://github.com/yoslo59/TRELLIS-Studio

- The High Detail · Pixal3D · Multi-view profile accepts a front image plus one to three side or back images.
- The High Detail · Pixal3D · Four-view turnaround accepts four orthogonal inputs or one horizontal four-panel sheet. The current composite is not verified to satisfy that cardinal-view contract.
- The high-detail multiview recipe documents 1024 geometry, a second detail pass and a 2,000,000-triangle target; its four-view profile documents up to 1536 geometry and 4K materials.
- It provides topology/UV/normal/material/dimension/bone/clip diagnostics, and documents imports of self-contained GLB while retaining original bytes, embedded PBR materials, skins and clips.
- Unity export can produce animated FBX and material maps, but the resulting Avatar/rig still must be checked against the existing project's Humanoid importer. Studio's own diagnostics explicitly do not certify natural animation or production suitability.
- Hardware/software: native Windows desktop setup or a Linux source-preview path; generation is NVIDIA-GPU dependent. The current user-connected environment has no verified persistent GPU workstation, so this repository was researched but not installed or run.
- MIT applies to the Studio code only. Third-party weights, model terms and animation provenance must be reviewed individually. UltraTex uses FLUX.2 Klein Base 9B weights whose terms are non-commercial; avoid that component for a commercial DEAD-EARTH build unless a separate commercial license is secured.

**Profile recommendation:** test High Detail · Pixal3D · Multi-view with front + profile + rear. Do not run its 12k-triangle Game Asset variant; no Ajax LOD or reduced copy is authorized. Treat any two-million-triangle result as a high-detail source/master candidate, not an automatically accepted real-time runtime asset.

### 2. Microsoft TRELLIS.2 — high-fidelity geometry/material engine, not the direct multiview answer

Repository: https://github.com/microsoft/TRELLIS.2

- The official 4B model generates high-fidelity image-to-3D assets, supports complex topology and PBR channels (base color, roughness, metallic and opacity), and is MIT licensed.
- The official released inference path reads one image per generation. It is not a native four-view reconstruction pipeline.
- The official repo currently documents Linux-only testing and at least 24 GB NVIDIA GPU memory; published timing figures are on H100 hardware.
- Its geometry/appearance potential is high, but using it alone would discard the extra information in Ajax's separate profile/rear images. Use it as a comparison/mastering option, not as the first tool for this reference set.

### 3. UniRig / SkinTokens — rigging stage, not image-to-3D generation

Repositories:
- https://github.com/VAST-AI-Research/UniRig
- https://github.com/VAST-AI-Research/SkinTokens

SkinTokens is the newer successor to UniRig. It takes an existing 3D mesh and predicts a skeleton hierarchy plus dense skinning weights; the repository reports at least 14 GB NVIDIA VRAM for inference and an MIT code license. This is a credible open-source rigging experiment after geometry has been accepted. It does **not** by itself guarantee a Unity Humanoid Avatar, correct bone labels, weapon-hand mapping, a production bind pose, or usable walk/run clips. The project still needs Unity Avatar validation and animation QA. Prefer the already documented Meshy/Higgsfield rig candidate first if its actual GLB can be recovered and shown to preserve Ajax's approved mesh.

### 4. Meshy 7.5 — managed alternative if credits become available

The connected 3D tooling exposes a Meshy 7.5 path with multi-image input, PBR output, humanoid rigging and animation. In the Makemancer model schema, the documented baseline is 195 credits for a textured character, plus 32 for rigging and 20 for one animation (247 total for that combination). The current connected Meshy/Makemancer balances are zero and the Meshy 7.5 model is locked pending a first paid purchase; therefore this is a future provider option, not an executed job.

For this project, use the three separate views front → profile → back. Do not set a forced symmetry pass: the heart tattoo, forearm tattoos and equipment layout are deliberately asymmetric. Do not remesh or decimate Ajax unless the appearance lock is revised explicitly.

### 5. Hunyuan3D-2.1 — not suitable for this project in the current territory

Repository: https://github.com/Tencent-Hunyuan/Hunyuan3D-2.1

The released shape checkpoint uses one reference image per object; a batch of independent images is not multiview conditioning. More importantly, Tencent's Hunyuan3D-2.1 community license expressly excludes the EU, UK and South Korea. DEAD-EARTH's present working context is in Germany (EU), so this is not an acceptable default route without a separate written authorization/license.

### 6. TripoSR — permissive but single-image / no character rig

Repository: https://github.com/VAST-AI-Research/TripoSR

TripoSR is MIT-licensed and lightweight compared with the larger GPU models, but it is a single-image reconstruction system and does not provide the required humanoid rig/animation stage. It is not a better fit than the already documented Tripo H3.1 multiview Ajax candidate.

### 7. Poseforge / Character Factory — useful but not the production solution

- Poseforge (https://github.com/wolfgangjblack/poseforge) is a local-first orchestration UI; its own documented pipeline delegates multi-image mesh generation and auto-rigging to Meshy and requires the user's provider keys/credits. It is not a free alternative to Meshy.
- Character Factory (https://github.com/character-factory/character-factory) is a text-to-3D character builder, not a multi-view identity reconstruction workflow. Its own v0.1 limitations include no facial hair and only single-layer clothing, so it is incompatible with preserving Ajax's beard and detailed layered tactical equipment.

## DEAD-EARTH-specific generation brief

Treat every separate photograph as the **same canonical Ajax character**. Reconstruct the visible subject; do not redesign, stylize, idealize or substitute him. The approximate canonical height recorded in the existing project is 1.71 m. Preserve the face shape, short dark haircut, beard density and edge, body proportions, the small hand-drawn black heart tattoo beside the eye on its exact side, neck tattoo, different left/right forearm tattoo patterns, camouflage uniform, rolled sleeves, tactical plate carrier, magazines and chest pouches, belt, holster and utility pouches, fingerless gloves, knee pads, cargo trousers, boots, rear vest panel, rear pouches, straps and skull shoulder patch. Preserve all left/right asymmetry; never mirror a tattoo or pouch to manufacture symmetry.

Build physically plausible human anatomy and garment fit. Keep natural skin roughness, pores, subtle redness and minor imperfections; no beauty retouching, smoothing, waxy skin or synthetic plastic look. Use physically based materials and natural light response. Do not bake the white studio background into the model. Separate skin, cloth, rubber, painted metal, polymer, webbing and leather response by material; preserve the camouflage's small-scale mottling and seams instead of flattening them into one color.

Capture all visible surfaces with consistent scale/framing. The front photo is the primary view; use the profile and rear photos as geometry constraints. Keep the composite as a review reference only. Do not hallucinate unseen tattoo art or equipment. Where views do not prove a feature, retain the closest non-destructive interpretation and flag it for human review rather than inventing detail.

Requested deliverables for any later generation:
1. Immutable high-detail source GLB (glTF 2.0) with embedded textures and unchanged appearance.
2. A separately named rigged candidate GLB and/or Unity-compatible FBX; never overwrite the source GLB.
3. PBR texture maps and their resolutions recorded; preserve base color and all material channels.
4. Mesh diagnostics: vertex/triangle counts, mesh-part count, material slots, UV completeness/overlap, normals/tangents, bounds, scale, texture sizes, skeleton hierarchy, skin-weight distribution and animation clip list.
5. SHA-256 checksums for every returned asset.

Rigging-only instruction: add a clean biped skeleton and skin weights to the approved mesh, with a Unity Humanoid bone mapping and stable bind pose; preserve mesh positions, UVs, normals, materials, tattoos and gear. No appearance retopology, decimation, mesh reduction, material merge, texture rebake, forced symmetry or automatic mobile LOD. Produce at minimum a clean locomotion walk clip (the existing project record requests action 30); validate shoulders, elbows, wrists/fingers, pelvis, knees and ankles, and inspect vest straps, pouches, holster, gloves, knee pads and boots for intersections and deformation. Root-motion behavior must match the existing FieldActor runtime rather than being guessed by the generation tool.

## Existing Unity/GitHub integration path

The repository already has:
- `.github/workflows/vendor-ajax-models.yml`: a manual workflow that downloads an original GLB and a rigged GLB from public HTTPS URLs, validates GLB v2 magic/version/declared byte length, calculates SHA-256 checksums and commits the two files to the Ajax integration branch.
- `Assets/Editor/AjaxRiggedCandidateTools.cs`: a non-destructive Editor helper that expects an imported model with a valid Humanoid Avatar and one or more SkinnedMeshRenderers, then creates a separate Ajax candidate prefab/controller. It does not replace the live Ajax prefab.
- `Documentation/CHARACTERS/AJAX_HUMANOID_INTEGRATION.md`: the locked appearance requirements and candidate QA procedure.

The intended sequence is: recover and inspect the already generated Tripo source and rigged GLBs → vendor both through the existing workflow → convert the rigged result to FBX only if required by the import path and without altering appearance → run the Editor candidate builder → visually compare every locked feature → validate idle/walk/run/aim/fire/reload/jump/crouch/interaction and weapon attachment → profile Android using the full-detail asset. Do not promote the candidate or create a reduced mobile model before explicit approval.

## Current execution / validation status

- Repository and existing Ajax helper/workflow/docs were inspected.
- Four uploaded image files were inspected and SHA-256 inventoried.
- The multi-view and rigging tool landscape was researched.
- The existing Tripo and rigged URLs are recorded in the repository, but the current connected generation account cannot find the historical job. The execution container could not resolve the external model-host domains, so the GLBs could not be downloaded or inspected in this run.
- The four image binaries are **not yet committed**; their manifest is an intake record only.
- No new generation was started because available generation balances are zero.
- No Unity Editor/PlayMode/Android execution is available in the current connected toolset. Therefore no model, rig, avatar, animation, build or in-game integration is being declared complete.

## References

- TRELLIS Studio: https://github.com/yoslo59/TRELLIS-Studio
- TRELLIS Studio multi-view profiles: https://github.com/yoslo59/TRELLIS-Studio/blob/main/docs/NATIVE_PROFILES.md
- TRELLIS Studio API / multiview: https://github.com/yoslo59/TRELLIS-Studio/blob/main/docs/API.md
- Microsoft TRELLIS.2: https://github.com/microsoft/TRELLIS.2
- UniRig: https://github.com/VAST-AI-Research/UniRig
- SkinTokens: https://github.com/VAST-AI-Research/SkinTokens
- Hunyuan3D-2.1 README and license: https://github.com/Tencent-Hunyuan/Hunyuan3D-2.1
- TripoSR: https://github.com/VAST-AI-Research/TripoSR
- Poseforge: https://github.com/wolfgangjblack/poseforge
- Character Factory: https://github.com/character-factory/character-factory
