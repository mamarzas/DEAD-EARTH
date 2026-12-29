> **Superseding status update — 2026-12-28:** The former intake/download blocker is resolved. The original Tripo source GLB, existing rigged GLB and three original front/rear/profile JPEGs have all been downloaded by GitHub Actions, verified by SHA-256, and committed to Git LFS. The two GLBs are byte-identically staged under `Assets/ArtSource/Characters/Ajax/`. Khronos validation reports 0 errors for both files (the rigged GLB has one documented non-root skinned-mesh warning). Structural metrics and the transform-scale risk are in `AJAX_MODEL_STRUCTURAL_AUDIT_2026-12-28.md`. The current Editor candidate builder is committed but has not been run in Unity; no prefab/avatar/runtime/Android validation is claimed. See `AJAX_HUMANOID_INTEGRATION.md` for current state. Earlier statements in this research report saying the model binaries were not yet downloaded/committed refer to the pre-ingestion state and are superseded by this update.

---

# Ajax 3D Pipeline — Hosted Model and Asset Recovery Update (2026-12-28)

## Multi-view provider research

Higgsfield's connected model catalog exposes Hunyuan 3D v3.1 Image to 3D, accepting 1–8 views with optional PBR and up to 1.5 million faces. A real preflight for 1,500,000 faces with PBR returned 27 credits; the selected workspace had 2 credits. No new generation was submitted. The existing Tripo source and rigged candidate were therefore recovered and used instead.

Uploaded Higgsfield source media:
- Front: 44cd9744-be77-4c0c-b5f3-6ae34f976931
- Rear: ff4617f8-ab32-4c03-81d4-e569c8f722b0
- Side profile: 4ce92ad6-b7de-4cf5-b602-50f875be0062

## Recovered model candidates

- Original Tripo H3.1 job: 95371f91-1c40-4163-96c4-c6008ad8e949
- Rigged Meshy/Higgsfield job: 5c51edd7-76bb-4fd3-945a-c14aa9a82321
- Rigged output: https://d8j0ntlcm91z4.cloudfront.net/user_3JtD94FKMKgTaCZUmE6EppR4DAv/hf_20261221_024901_5c51edd7-76bb-4fd3-945a-c14aa9a82321.glb

The previous concern that the GLBs could not be downloaded has been resolved through the repository's GitHub Actions runner. Both models and all three source images are now committed in Git LFS and hash-verified.

## Structural results

Original source:
- GLB 2.0, 26,971,584 bytes
- 155,476 vertex accessors; 291,194 triangles
- 1 mesh, 1 material, 3 textures and 3 embedded images
- no skin or animation (as expected for the original static source)

Rigged candidate:
- GLB 2.0, 32,089,656 bytes
- same 155,476 vertex-accessor count and 291,194 triangles
- 1 skin, 24 joints, 1 walk clip (Armature|Casual_Walk|baselayer, 66 channels)
- 1 material, 3 textures and 3 embedded images

Khronos glTF Validator reports zero errors for both models. It reports one non-fatal warning on the rigged model: NODE_SKINNED_MESH_NON_ROOT at node 24. The enhanced intake audit records the joint names, skin root, skinned mesh node and ancestor transforms so this warning can be evaluated before Unity import.

## Project integration decision

The canonical Unity project is Unity 6000.7.1f1 and already pins glTFast 6.21.0. Its existing FieldModels loader resolves native character prefabs from Resources/Models/Imported/Characters. The two GLBs are now also byte-identically staged under Assets/ArtSource/Characters/Ajax/ for native glTFast Editor import.

The current candidate builder was written around ModelImporter and a strict Humanoid Avatar check. glTFast is a ScriptedImporter, adds Animator/animation clip sub-assets but does not automatically produce a persistent AnimatorController; therefore the Editor candidate builder must support the glTFast path and Generic Avatar fallback using the project's ActorAnatomyRig semantic bone resolver. A true Humanoid Avatar remains preferred when Unity can map the full skeleton correctly.

No active Ajax prefab was replaced. Unity Editor import, Avatar verification, AnimatorController creation, visual inspection, deformation tests, PlayMode and Android performance are still unverified in this environment.
