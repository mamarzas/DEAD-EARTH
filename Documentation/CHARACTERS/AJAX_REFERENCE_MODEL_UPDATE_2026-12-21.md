# Ajax — Reference Model Update (2026-12-21)

## Status

A new reference-derived GLB candidate was generated from the user's supplied Ajax views and saved in the connected Makemancer library.

- Character: Ajax
- Generation engine: Tripo H3.1
- Job ID: `95371f91-1c40-4163-96c4-c6008ad8e949`
- Asset ID: `801c1ea9-6852-49a1-b035-dc107f5154f8`
- Generated GLB: https://media.makemancer.com/makemancer/assets/95371f91-1c40-4163-96c4-c6008ad8e949-0.glb
- Generation cost: 80 credits
- Source views: user-provided front, side and rear reference photographs.

## Appearance lock

The supplied photographs are the visual source of truth. Do not redesign, stylize, simplify away, or substitute any of these details:

- Face shape, haircut, beard, skin appearance and body proportions.
- The small black heart beside the eye is a hand-drawn facial tattoo. It is not a UI mark, dirt, a mole, or an accidental artifact. Preserve its exact side, position, size and shape.
- Both forearm tattoos, including their different color patterns and placement.
- Camouflage uniform, rolled sleeves, tactical vest, chest pouches, magazines, belt, holsters, utility pouches, gloves, knee pads, trousers and boots.
- Rear vest panel, rear pouches, straps and belt arrangement.
- Neck tattoo and skull shoulder patch visible in the supplied side view.

The user explicitly requested no appearance changes. Any technical work must preserve the approved visual identity.

## Current generated asset limitations

The completed generation returned one GLB only. No FBX, rig, animation clips or separate texture attachments were returned. The GLB has not yet been imported into Unity or validated in the game.

This file is a new candidate asset record, not proof of in-game integration.

## Existing project integration constraints

The existing Unity project has an Ajax prefab at `Assets/Prefabs/Player/Ajax.prefab`. The FieldPlayer web build indexes `Models/Ajax.glb` and `Models/AjaxMobile.glb`.

The project's `Documentation/ANATOMY_AND_MOTION_SYSTEM.md` records an important importer boundary: the custom FieldModels loader does not implement full glTF skin joints, bind poses and JOINTS_0/WEIGHTS_0 skinning. A skinned humanoid must be imported through a supported FBX/glTF path with a compatible Humanoid Avatar, or through an explicitly supported loader upgrade. Do not claim that procedural bone rotation alone creates smooth skin deformation.

## Required next integration gates

1. Download and inspect the generated GLB from the asset URL above in Blender or an equivalent GLB inspector.
2. Validate silhouette and all reference-specific marks, especially the facial heart tattoo and both forearm tattoos.
3. Inspect mesh, materials, texture images, UVs, scale, transforms, normals and triangle count.
4. Create a rigged export compatible with the project's Unity Humanoid workflow. Do not silently change the visual mesh while rigging.
5. Produce a mobile LOD/optimized variant only after the hero model is visually approved.
6. Import the candidate under a new, non-destructive asset name first. Keep the existing Ajax GLBs and prefab intact as rollback assets.
7. Validate the new Avatar and animation retargeting in Unity before changing any live prefab references.
8. Only after visual and runtime QA passes should the new model be promoted to the active Ajax prefab and the web build's model index.

## Non-destructive change policy

No existing model, prefab, campaign data, index entry or character asset is deleted or overwritten by this update. The generated GLB remains an external Makemancer Library asset until it is downloaded, inspected and imported through the project asset pipeline.
