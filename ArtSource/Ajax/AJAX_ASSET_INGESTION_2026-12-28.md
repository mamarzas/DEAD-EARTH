# Ajax Asset Intake — Validation Summary (2026-12-28)

The GitHub Actions intake workflow 52285911732 completed successfully. It downloaded the three exact source views plus both historical GLBs, passed Khronos GLB validation, passed the custom structural audit, confirmed source SHA-256 values and committed the binaries/source copies through Git LFS.

## Verified counts

- Original GLB: 26,971,584 bytes; 155,476 POSITION accessors; 291,194 triangles; 1 material; 3 4K textures.
- Rigged GLB: 32,089,656 bytes; the same 155,476 POSITION accessors and 291,194 triangles; 1 skin; 24 joints; 1 walk clip (66 channels); 1 material; 3 embedded 4096×4096 maps.
- Khronos: original 0 errors/0 warnings; rigged 0 errors/1 warning (NODE_SKINNED_MESH_NON_ROOT).
- POSITION bounds: X 0.392 m, Y 1.710 m, Z 0.768 m, before evaluation of the skinned hierarchy.
- No named finger joints and no morph targets.

The rigged mesh node char1 is parented under Armature with local scale 0.01. The Khronos warning says parent transforms will not affect a non-root skinned mesh. Unity import must verify SkinnedMeshRenderer world-space bounds; do not blindly change scale/bind poses.

## Current stage

Three reference images and both GLBs are stored in Git LFS. Byte-identical model source copies are staged under Assets/ArtSource/Characters/Ajax/. The Editor candidate builder is committed. It checks Generic/Humanoid Avatar validity, semantic anatomy coverage, bones/bindposes/weights/materials, 1.35–2.15 m world bounds, a Walk clip, an Idle rest-pose clip and a right-hand WeaponMount. The live Ajax prefab is read-only.

**Not yet validated:** Unity Editor import, prefab creation, Avatar, controller execution, visual likeness of tattoos/gear, skin deformation, weapon grip, PlayMode and Android performance.
