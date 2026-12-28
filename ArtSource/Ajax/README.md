# Ajax 3D Asset Intake

This directory contains immutable source photographs and model candidates for the canonical Ajax character.

## Source and model files
- References/: exact front, rear and side-profile photographs and their SHA-256 manifest.
- Models/AjaxReference.glb: original Tripo H3.1 multiview model; immutable source.
- Models/AjaxRigged.glb: existing rigged candidate with the recorded 24-joint skeleton and one walk clip.
- Unity source copies live under Assets/ArtSource/Characters/Ajax/. These are source-stage files only, not imported prefabs.

## Validation
Both GLBs pass Khronos glTF 2.0 validation with zero errors. The rigged GLB has one non-fatal warning about a skinned mesh beneath a non-root node; the report records the parent transform chain for review. The rigged candidate contains 155,476 vertex accessors, 291,194 triangles, one skin, 24 joints, one walk clip, one material and three embedded textures/images.

## Import and promotion
The Unity project already pins glTFast 6.21.0 and includes a native character-prefab resource lookup. Copying a GLB into Assets/ArtSource/Characters/Ajax/ stages it for the glTFast Editor ScriptedImporter when Unity next imports the project. It does not create a prefab in Resources automatically and does not prove a valid Avatar/controller.

The expected candidate prefab is Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab, with a separate player test prefab at Assets/Prefabs/Player/Candidates/AjaxRiggedCandidate.prefab. Keep Assets/Prefabs/Player/Ajax.prefab unchanged until GLB import, skeleton mapping, animation playback, weapon mount, visual identity and Android runtime gates pass. No mobile LOD or decimation is authorized by the current Ajax appearance lock.
