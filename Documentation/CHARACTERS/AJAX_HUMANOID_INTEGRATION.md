# Ajax Humanoid Integration

Date: 2026-12-21

## Appearance and content locks

The new Ajax reference model is the approved source of truth. Preserve the face, hand-drawn black heart tattoo beside the eye, both forearm tattoos, neck tattoo, camouflage uniform, tactical vest, pouches, magazines, belt, holsters, gloves, knee pads, trousers, boots, rear vest panel, rear pouches, straps, and skull shoulder patch. Rigging and Unity integration are technical operations only. Do not retouch, redesign, replace, decimate, remesh, downsample, or remove any mesh, texture, material, tattoo, clothing, or equipment.

No mobile reduction is authorized. The full-detail rigged model must be used on Android too until a separate derivative is explicitly approved. The runtime loader falls back from an absent AjaxRiggedMobile asset to the full-detail AjaxRigged asset.

## Source model

- Tripo H3.1 generation job: 95371f91-1c40-4163-96c4-c6008ad8e949
- Original asset ID: 801c1ea9-6852-49a1-b035-dc107f5154f8
- Original GLB: https://media.makemancer.com/makemancer/assets/95371f91-1c40-4163-96c4-c6008ad8e949-0.glb
- Approximate source height: 1.71 m
- The original GLB remains the immutable source asset.

## Rigging job

- Rigging provider: Meshy via Higgsfield 3D Rigging
- Rigging job: 5c51edd7-76bb-4fd3-945a-c14aa9a82321
- Requested output: humanoid skeleton and walk clip (action 30)
- Requested character height: 1.71 m
- Preservation instruction: retain source geometry, materials, tattoos, clothing and equipment.
- The rigged output must be inspected before it is treated as an approved game asset.

## Runtime integration added

- FieldModels supports an additive native imported-character prefab lookup at Resources/Models/Imported/Characters/<modelName>.
- Existing .bytes models and all current weapon/world lookup paths remain intact.
- Mobile quality tier falls back to the full-detail rigged model if no separately approved mobile asset exists. This deliberately avoids automatic reduction.
- FieldActor supports either the existing legacy Animation component or a Humanoid Animator, and resolves weapon mounts from existing named mounts or the Humanoid right hand.
- Existing procedural ActorEmbodiment continues to bind against the selected skeleton root.

## Unity Editor import procedure

1. Import the rigged model through a Unity-supported Humanoid FBX path. If the rig service provides GLB only, convert that rigged asset to FBX without altering the mesh, materials, textures, or UVs, then import the FBX.
2. Select the imported model asset in the Project window.
3. Run DEAD-EARTH > Characters > Build Ajax Rigged Candidate From Selected Model.
4. The editor tool validates a valid Humanoid Avatar and one or more SkinnedMeshRenderers, then creates:
   - Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab
   - Assets/Prefabs/Player/Candidates/AjaxRiggedCandidate.prefab
   - Assets/Animations/AjaxRigged.controller when animation clips are present.
5. The candidate player prefab uses modelName = AjaxRigged; the active Assets/Prefabs/Player/Ajax.prefab is never changed.
6. Verify all appearance locks visually, test idle/walk/run/aim/fire/reload/jump/crouch/interaction, inspect weapon attachment and foot contact, then test Android performance without reducing the model.

## Current gates

- Rig-generation job `5c51edd7-76bb-4fd3-945a-c14aa9a82321` reached terminal `completed` status on 2026-12-24.
- Output GLB: `https://d8j0ntlcm91z4.cloudfront.net/user_3JtD94FKMKgTaCZUmE6EppR4DAv/hf_20261221_024901_5c51edd7-76bb-4fd3-945a-c14aa9a82321.glb`
- Requested output: humanoid rig plus walk clip (action 30), height 1.71 m.
- The output has not been downloaded and visually inspected in this environment. Unity import, Humanoid Avatar validation, PlayMode QA, Android build, and in-device performance validation remain unverified. Do not promote the candidate until those gates pass.

## Files and rollback policy

All changes in this branch are additive. No existing Ajax GLB, .bytes payload, mobile payload, prefab, campaign data, portrait, dossier art, or character identity data is deleted or overwritten. The current active Ajax prefab remains the rollback/live asset until the candidate passes visual and runtime validation.
