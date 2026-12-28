# Ajax GLB Import and Runtime Integration

Date: 2026-12-28

## Canonical identity and locked appearance

The attached reference images are the approved visual identity for Ajax. Preserve face structure, haircut, beard, hand-drawn black heart tattoo beside the eye on its exact side, neck tattoo, both different forearm tattoos, body proportions, camouflage uniform, rolled sleeves, tactical plate carrier, magazines, pouches, belt, holster, gloves, knee pads, cargo trousers, boots, rear vest panel, rear pouches, straps and skull shoulder patch. No retouching, smoothing, mirrored asymmetry, forced symmetry, retopology, decimation, remeshing, LOD reduction or removal of any mesh/material/texture/mark is authorized.

## Source of truth

- Original reconstruction: ArtSource/Ajax/Models/AjaxReference.glb
- Rigged candidate: ArtSource/Ajax/Models/AjaxRigged.glb
- Exact Unity project source copies:
  - Assets/ArtSource/Characters/Ajax/AjaxReference.glb
  - Assets/ArtSource/Characters/Ajax/AjaxRigged.glb
- The source and rigged GLBs are distinct immutable candidates; the second has one 24-joint skin and one walk clip. Both have 291,194 triangles and identical vertex-accessor counts, so the rigging output did not report a reduced mesh.
- Their SHA-256 fingerprints and detailed glTF metadata live in ArtSource/Ajax/References/ReferenceManifest.json and ArtSource/Ajax/AjaxAssetIntakeValidation.json.

## Existing project integration contracts

- Unity version: 6000.7.1f1; URP 17.7.0; Android/offline.
- Packages/manifest.json already contains com.unity.cloud.gltfast: 6.21.0.
- The project asset lifecycle requires source files under Assets/ArtSource/Characters/<candidate>/; accepted native prefabs under Assets/Resources/Models/Imported/Characters/<Name>.prefab.
- FieldModels.Spawn already resolves Resources/Models/Imported/Characters/<modelName> before its legacy .bytes reader. Do not build a parallel custom skin/GLB runtime loader.
- The custom FieldModels .bytes decoder is deliberately narrow and does not process glTF skins, bind poses or JOINTS_0/WEIGHTS_0. Ajax must use glTFast's native Editor importer and the existing imported-character prefab path.
- FieldActor supports both a legacy Animation component and an Animator. ActorAnatomyRig resolves named human bone aliases for Generic rigs and uses Animator.GetBoneTransform for true Humanoid Avatars. FieldActor.ResolveWeaponMount prefers a named weapon mount, then a Humanoid right hand, then a named generic right-hand transform.

## Native importer route — no FBX conversion by default

The project already uses glTFast 6.21.0. Import the staged Assets/ArtSource/Characters/Ajax/AjaxRigged.glb through the package's default .glb ScriptedImporter. glTFast's importer creates native Unity scene/prefab content and can import glTF skin joints, up to four skin influences per vertex, PBR materials, textures and animation clips. It creates a SkinnedMeshRenderer for nodes with a skin and registers animation clips as imported sub-assets.

Do not convert to FBX unless an observed importer/Avatar issue makes conversion necessary. A conversion must preserve source geometry, skin bind poses, UVs, textures, material assignments, node hierarchy and animation curves and must be separately hashed/reviewed.

Important importer boundary: glTFast can add an Animator for Mecanim clips and import the clips, but its Editor importer does not automatically create a persistent AnimatorController; its upstream source has a TODO for controller sub-assets. The current DEAD-EARTH Editor candidate builder creates a controller from imported clip sub-assets. Its existing strict ModelImporter + Avatar.isHuman requirement is not sufficient for glTFast's ScriptedImporter path and must be adapted before this GLB is considered an importable character. A Generic Avatar is permitted by the runtime architecture if a valid Humanoid Avatar cannot be created: the project has Generic bone-name resolution through ActorAnatomyRig, and weapon mounting supports right-hand aliases. A Humanoid Avatar is preferred, not falsely assumed.

## Candidate build contract

After native import is visible to AssetDatabase:

1. Inspect the imported hierarchy and exact 24 joint names from the structural report. Compare its pelvis/spine/chest/neck/head, left/right arms/hands, legs/feet and root chain against ActorAnatomyRig aliases.
2. Build or validate an Avatar. Prefer a valid Humanoid Avatar only when Unity can map the full required human bone set. Otherwise create a valid Generic Avatar with AvatarBuilder.BuildGenericAvatar; do not label it Humanoid. Require at least 90% core anatomy mapping and explicit right-hand resolution.
3. Extract the imported walk clip and generate a static Idle pose clip so an uncommanded player actor does not walk in place. Do not rename a locomotion clip to Idle.
4. Create an AnimatorController with at least Idle and Walk states. Set Walk as a locomotion clip, not default idle. Do not add root motion unless validated against the existing FieldActor/ThirdPersonExplorer movement owner.
5. Create only:
   - Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab
   - Assets/Prefabs/Player/Candidates/AjaxRiggedCandidate.prefab
   - Assets/Animations/AjaxRigged.controller
   - a separately named Avatar asset if required by the imported Generic Avatar path.
6. Verify all SkinnedMeshRenderers have a mesh, bone array, rootBone, bind poses and non-zero skin weights; inspect material slots, embedded texture decoding, UVs, normals/tangents and bounds. Compare the candidate at front/back/profile against the approved images.
7. Validate weapon mount position and orientation against the actual right hand and weapon visual calibration. Verify shoulders, elbows, wrists/fingers, pelvis, knees and ankles, with pouch/strap/holster/knee-pad/boot intersections reviewed.
8. Keep the candidate separate. Do not alter Assets/Prefabs/Player/Ajax.prefab, active references, stable IDs, save data or web indexes.
9. Only after visual/rig/animation/runtime checks pass, discuss promotion. The current appearance lock does not authorize mobile reduction.

## Validation evidence and known warning

Both GLBs pass Khronos glTF Validator with 0 errors. The rigged GLB has one warning: NODE_SKINNED_MESH_NON_ROOT at node 24 — the skinned mesh is not the root node, so parent transforms do not affect that skinned mesh. The detailed validator output records the parent chain and transforms; determine whether the ancestors are identity transforms before import approval. Do not silence the warning without proving the transform chain is harmless or fixing it non-destructively.

## Current lifecycle status

- SOURCE_STAGED: references and both source GLBs are committed and SHA-256 verified in Git LFS; byte-identical GLB source copies are staged under Assets/ArtSource/Characters/Ajax/.
- UNITY_IMPORTED: not yet verified in the Unity Editor.
- MODEL_AUDITED: GLB container, geometry counts, skin/joints, animation list, materials/images and Khronos structural validation passed; visual identity, weights/deformations, UV quality and texture appearance still require review.
- PREFAB_VALIDATED, SCENE_PLACED, RUNTIME_CONNECTED, ANDROID_VERIFIED: not yet reached.
- The active Ajax prefab remains the rollback/live asset. No new generation was started because the selected Hunyuan multi-view quote was 27 credits and the workspace had 2 credits. The existing rigged candidate was used instead.

## Completion gates

No model is production-integrated until Unity imports it, the Avatar and controller are valid, the SkinnedMeshRenderer/skin deformations are verified, animation and weapon mount pass, the candidate runs through the existing FieldActor architecture, and Android profiling/visual review passes. A successful GitHub Action or glTF structural report does not replace Unity Editor/device QA.
