# Ajax 3D Asset Intake

This directory contains immutable source photographs and model candidates for the canonical Ajax character.

## Files
- References/: original front, rear and side-profile source photos plus their SHA-256 manifest.
- Models/AjaxReference.glb: original Tripo H3.1 high-detail source model, immutable.
- Models/AjaxRigged.glb: existing rigged candidate with the recorded walk animation, separate from the source.

## Binary storage
The repository tracks GLB binaries with Git LFS (.gitattributes). Do not check LFS pointer text files into a second archive or overwrite one candidate with another. The asset-ingestion GitHub Action downloads the approved public asset URLs, validates each GLB with the Khronos glTF Validator, records structural statistics and SHA-256 checksums, then pushes the binary contents to LFS.

## Promotion rule
These are source and candidate assets only. They are not yet the active player asset. Keep Assets/Prefabs/Player/Ajax.prefab unchanged until a Unity Humanoid Avatar has been verified, the mesh/skin/animation has been visually inspected, weapon mounts and runtime animation paths pass, and Android profiling supports the decision. No mobile LOD or decimation is authorized by the current Ajax appearance lock.
