# Ajax Asset Intake and Structural Validation — 2026-12-28

**Status:** binary references and both historical GLB candidates were downloaded into the branch; structural checks passed.

## Model inventory
- Original source: 26,971,584 bytes; 291,194 triangles; 1 materials; 3 embedded images.
- Rigged candidate: 32,089,656 bytes; 291,194 triangles; 1 skins; 24 joints; 1 animations; 1 materials.

## Reference images
- front: Ajax_Reference_Front.jpg — 1153×1536, 187,556 bytes, SHA-256 66175431ba1b3b0b41d7643d328c308eaaab62bcb36508c67b6df23fa23641cd.
- back: Ajax_Reference_Back.jpg — 1152×1536, 181,674 bytes, SHA-256 23b5b79bbd1fbceb1b6bfc9442d29d407deed4885fb3317f7256012ee47b67f1.
- profile: Ajax_Reference_Profile.jpg — 1152×1536, 125,546 bytes, SHA-256 b9e903ae0f7a04d83dfafe2e37398d8715a69b24ad8ca9277c80536ccc2acb50.

## Validation boundary
Khronos glTF Validator reports are stored beside this report. Container, mesh, skin, animation and texture structure were checked automatically.
Visual tattoo/face/gear fidelity and actual skin deformation remain manual review gates. Unity import, Humanoid Avatar validation, PlayMode tests and Android build/performance were not executed by this workflow.
The current live Ajax prefab remains the rollback asset. No active prefab, model payload or runtime index was overwritten.
