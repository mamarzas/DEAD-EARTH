# Ajax GLB Import and Runtime Integration

Date: 2026-12-28

## Canonical identity and locked appearance

The attached reference images are the approved visual identity for Ajax. Preserve face structure, haircut, beard, hand-drawn black heart tattoo beside the eye on its exact side, neck tattoo, both different forearm tattoos, body proportions, camouflage uniform, rolled sleeves, tactical plate carrier, magazines, pouches, belt, holster, gloves, knee pads, cargo trousers, boots, rear vest panel, rear pouches, straps and skull shoulder patch. No retouching, smoothing, mirrored asymmetry, forced symmetry, retopology, decimation, remeshing, LOD reduction or removal of any mesh/material/texture/mark is authorized.

## Committed source assets

- Original reconstruction: ArtSource/Ajax/Models/AjaxReference.glb
- Rigged candidate: ArtSource/Ajax/Models/AjaxRigged.glb
- Byte-identical Unity source copies:
  - Assets/ArtSource/Characters/Ajax/AjaxReference.glb
  - Assets/ArtSource/Characters/Ajax/AjaxRigged.glb
- Three original front/rear/profile JPEGs are committed under ArtSource/Ajax/References/.
- LFS binary commit, reference checksums, GLB checksums and Khronos reports were verified by successful GitHub Action run 52285911732.
- Model metrics, accessor bounds, joint hierarchy, image payloads and report details are in ArtSource/Ajax/AjaxAssetIntakeValidation.json and Documentation/CHARACTERS/AJAX_MODEL_STRUCTURAL_AUDIT_2026-12-28.md.

## Existing project integration contracts

- Unity version: 6000.7.1f1; URP 17.7.0; Android/offline.
- Packages/manifest.json already contains com.unity.cloud.gltfast: 6.21.0.
- The project asset lifecycle requires source files under Assets/ArtSource/Characters/<candidate>/; accepted native prefabs under Assets/Resources/Models/Imported/Characters/<Name>.prefab.
- FieldModels.Spawn resolves Resources/Models/Imported/Characters/<modelName> before its legacy .bytes reader. Do not build a parallel custom skin/GLB runtime parser.
- The custom FieldModels .bytes decoder is deliberately narrow and does not process glTF skins, bind poses or JOINTS_0/WEIGHTS_0. Ajax must use glTFast's native Editor importer and the existing imported-character prefab path.
- FieldActor supports both a legacy Animation component and an Animator. ActorAnatomyRig resolves named human bone aliases for Generic rigs and uses Animator.GetBoneTransform for true Humanoid Avatars. FieldActor resolves animation states by exact names including Idle and Walk, and weapon mounting supports right-hand aliases.
- The actual 24-joint candidate has no named finger bones. It can support right-hand weapon attachment at the hand transform, but it does not provide finger-level grip deformation.

## Native importer route — no FBX conversion by default

Import the staged Assets/ArtSource/Characters/Ajax/AjaxRigged.glb through glTFast 6.21.0's default GLB ScriptedImporter. glTFast imports GLB meshes, skin joints/weights, PBR materials, embedded textures and animation clips. It creates SkinnedMeshRenderer output and imported animation clip sub-assets.

Do not convert to FBX unless an observed importer/Avatar issue makes conversion necessary. A conversion must preserve source geometry, skin bind poses, UVs, textures, material assignments, node hierarchy and animation curves and must be separately hashed/reviewed.

Important importer boundary: glTFast can add an Animator for Mecanim clips and import the clips, but it does not automatically create the persistent AnimatorController used by the game. The Editor candidate builder creates a separate Controller and explicit rest-pose Idle clip.

## Candidate build contract

In Unity Editor:
1. Let AssetDatabase import Assets/ArtSource/Characters/Ajax/AjaxRigged.glb using glTFast.
2. Select that imported GLB asset.
3. Run **DEAD-EARTH → Characters → Build Ajax Rigged Candidate From Selected Model**.
4. The Editor tool requires a valid Animator. If the GLB importer did not provide a valid Avatar, it tries to build a Generic Avatar. It never labels Generic as Humanoid.
5. It validates the exact Ajax spine hierarchy from the committed GLB parent chains: Hips → Spine02 → Spine01 → Spine → neck. Humanoid mapping assigns Spine=Spine02, Chest=Spine01 and UpperChest=Spine. The Generic fallback applies the same Ajax-only semantic correction in ActorAnatomyRig; it does not change alias behavior for other actors. The builder requires at least 90% of the 17 core anatomy slots plus a resolvable right hand.
6. It verifies all SkinnedMeshRenderers have a mesh, bone array, bind poses, POSITION/NORMAL/UV0 attributes and material slots. It validates every vertex has at least one valid bone influence, each bone index is in range, and the sum of weights is within 0.03 of 1.
7. It measures the instantiated skinned bounds and refuses to save if world-space height is outside 1.35–2.15 m.
8. It extracts the imported Walk clip and creates a separate constant rest-pose Idle clip. It creates an AnimatorController with Idle default and Walk state. Root motion is disabled pending movement-owner QA.
9. It adds a WeaponMount child under the resolved right hand.
10. It creates only:
   - Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab
   - Assets/Prefabs/Player/Candidates/AjaxRiggedCandidate.prefab
   - Assets/Animations/AjaxRigged.controller
   - Assets/Animations/AjaxRigged_Idle.anim
   - Assets/Animations/AjaxRigged_GenericAvatar.asset only if a Generic Avatar had to be generated.
11. It creates the player candidate from the existing Ajax prefab and changes only the candidate's FieldActor.modelName to AjaxRigged.

The tool is committed but not yet run by an actual Unity Editor. The fact that the candidate builder exists does not mean Unity prefabs or the Animator Controller have been created.

## Structural validation and scale warning

Khronos validation:
- Original source GLB: 0 errors, 0 warnings.
- Rigged candidate: 0 errors, 1 warning.

Rigged candidate geometry is approximately 1.71 m tall in POSITION accessor space, with 291,194 triangles and 155,476 POSITION vertices. It has one skin, 24 joints, one walk clip (66 channels), one material and three 4096×4096 embedded maps (base colour, normal, ORM).

The rigged file declares no skin.skeleton root; the common ancestor of its 24 joints is Hips. The skinned mesh node char1 sits beneath Armature, whose local scale is [0.01, 0.01, 0.01]. Khronos warning NODE_SKINNED_MESH_NON_ROOT states parent transforms will not affect the skinned mesh. The 1.71 m POSITION bound and 0.01 Armature scale must therefore be reconciled in the actual Unity import. Do not blindly change scale/bind poses. The candidate builder's 1.35–2.15 m SkinnedMeshRenderer world-bounds gate is designed to stop on a bad scale rather than save a wrongly scaled prefab.

The exact 24-joint names and parent chains are stored in the structural JSON report. No finger joints or morph targets are present. The original source and rigged GLB have identical triangle and POSITION-accessor counts, so the rig generation did not reduce geometry.

## Current lifecycle status

- SOURCE_STAGED: complete. Three reference views and both GLBs are committed in Git LFS; the Unity-source GLB copies are byte-identical and SHA-256 verified.
- GLB_STRUCTURAL_AUDIT: complete. Both GLBs have zero Khronos errors. Rigged output has one documented non-root skinned-mesh warning.
- CANDIDATE_EDITOR_TOOL: committed; not yet executed in Unity Editor.
- UNITY_IMPORTED: not verified.
- AVATAR_AND_CONTROLLER_VALIDATED: not verified.
- VISUAL_IDENTITY_AND_DEFORMATION_QA: not verified.
- PREFAB_VALIDATED, SCENE_PLACED, RUNTIME_CONNECTED, PLAYMODE_TESTED, ANDROID_VERIFIED: not reached.

The active Assets/Prefabs/Player/Ajax.prefab remains unchanged and is the rollback/live asset. No new generation was started because the selected Hunyuan v3.1 multiview quote was 27 credits and the workspace had 2 credits. The existing rigged candidate was used.

## Completion gates

No model is production-integrated until Unity imports it, the Avatar and controller are valid, the SkinnedMeshRenderer world-space height is correct, the 0.01 parent transform warning has been resolved or proven harmless, the mesh deforms correctly, animation and weapon mount pass, the candidate runs through the existing FieldActor architecture, and Android profiling/visual review passes. A successful GitHub Action or glTF structural report does not replace Unity Editor/device QA.
