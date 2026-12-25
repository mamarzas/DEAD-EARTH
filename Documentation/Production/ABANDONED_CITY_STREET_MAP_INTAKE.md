# Abandoned City Street — Map Candidate Intake

**Project:** DEAD-EARTH  
**Intended role:** Future playable urban map / environment source candidate  
**Selection status:** SELECTED BY PROJECT OWNER — HOLD FOR LEVEL DESIGN  
**Production status:** SOURCE REVIEWED; NOT IMPORTED INTO UNITY; NOT PLAYABLE  
**Canonical Unity project:** repository root (Assets/, Packages/, ProjectSettings/)  
**Unity:** 6000.7.1f1 · **URP:** 17.7.0 · **Primary target:** Android

## Source and provenance

- **Asset:** abandoned city street for games
- **Creator:** dasy444
- **Sketchfab model UID:** 0232bce6a27d477c947b6ef4e985fff2
- **Source page:** https://sketchfab.com/3d-models/abandoned-city-street-for-games-0232bce6a27d477c947b6ef4e985fff2
- **License shown on source page:** Free Standard; embedded GLB metadata identifies SKETCHFAB Standard.
- **License classification:** Sketchfab Standard License, not CC0 or CC BY. Preserve the original license and provenance record; do not relabel it as Creative Commons.
- **Creator credit:** dasy444 (retained for provenance).
- **Original uploaded filename:** abandoned_city_street_for_games.glb
- **Expected source location once the binary is committed:** Assets/ArtSource/Maps/AbandonedCityStreet/abandoned_city_street_for_games.glb
- **Binary repository status:** The 37,951,716-byte GLB was supplied in the review conversation and inspected locally, but the GitHub connector available in this session exposes text-file writes only. The binary itself is therefore not yet committed. Do not treat the expected path as an existing file.

## Source-file inspection (performed)

| Metric | Observed value |
|---|---:|
| GLB format | glTF 2.0 binary |
| File size | 37,951,716 bytes (about 36.2 MiB) |
| Scene nodes | 181 |
| Meshes | 92 |
| Mesh primitives | 92 |
| Triangles | 15,767 |
| Materials | 6 |
| Embedded images / textures | 8 |
| Texture dimensions | 6 × 2048², 2 × 1024² |
| Primitives with normals | 92 / 92 |
| Primitives with UV0 | 92 / 92 |
| Primitives with tangents | 78 / 92 |
| Source-space bounds | approximately 22.76 × 5.51 × 28.00 units |

**SHA-256:** a609fd1335561a5a497c90df52d0d702bbd2f91feaa8be93c11320ecebb967f2

The file header and glTF JSON chunk were parsed successfully, and the scene loaded as a 92-geometry Trimesh scene. These are source inspection results, not proof of a successful Unity/glTFast import. Source page statistics round the triangle count to 15.8k.

## DEAD-EARTH fit and intended direction

Treat this as a modular urban map source, not as a finished open-world level. Its current footprint is approximately 22.76 × 28 source units, so it is a compact street segment / encounter-space candidate rather than a complete city district. It can become a foundation for a larger authored urban route after scale, composition and boundary review.

Potential uses:
- abandoned urban traversal segment;
- short-range combat and cover encounter;
- environmental storytelling through damaged façades, street clutter and blocked routes;
- modular visual reference for expanding a larger city block.

Do not assign it to a specific chapter, mission, or canonical location yet. Chapter placement and narrative purpose remain a level-design decision. Do not replace the existing Chapter 02 — Quarantine Docks blockout or modify Chapter 01 / Red Bay.

## Technical risks and required work

1. **Texture memory:** six 2048² images and two 1024² images are embedded. A naive RGBA32 expansion is approximately 104 MiB before mipmaps; a full mip chain is approximately 138.7 MiB before platform compression. Inspect each image's semantic role and alpha before selecting ASTC/ETC2 formats and mip settings.
2. **Renderer cost:** 92 mesh primitives across 6 materials may produce many renderers/draw submissions. Inspect batching, shared materials, static batching and GPU instancing after import; do not assume 6 materials means 6 draw calls.
3. **Scale and axes:** source-space bounds are recorded, but real-world unit scale, pivot, forward axis and ground contact have not been calibrated.
4. **Geometry:** inspect normals, tangents, UV seams, thin surfaces, intersecting meshes, backface behavior and hidden/internal faces. Tangents are absent on 14 of 92 primitives and may need regeneration where normal maps require them.
5. **Collision and navigation:** no gameplay collision, NavMesh, cover-query data, occlusion setup or interaction metadata is established by the source GLB.
6. **LOD and visibility:** no authored LODGroup, impostor, occlusion or sector-streaming setup has been verified.
7. **Visual authenticity:** inspect material roughness/metallic response and texture repetition in the project's URP lighting. Add project-authored decals, grime, local damage and environmental storytelling only after the source has passed structural review.

## Import and acceptance boundary

Unity-dependent work is intentionally deferred until the project's planned Unity integration phase. For now:
- keep this entry as a selected source candidate;
- do not create a prefab or scene instance;
- do not modify mission coordinates, objectives, patrols, save IDs, Build Settings or Chapter 01;
- do not claim Unity import, Play Mode, NavMesh, Android or performance validation.

Before production acceptance:
- [ ] Commit the exact original GLB at the expected source path and verify its SHA-256.
- [ ] Verify the downloaded license terms and retain the source-page record.
- [ ] Run a Khronos glTF Validator pass and record its exact result.
- [ ] Import with the pinned glTFast version in Unity 6000.7.1f1.
- [ ] Calibrate scale, pivot, axes and ground plane.
- [ ] Audit material/texture settings, compression, mipmaps and shader variants.
- [ ] Create optimized colliders, LODs, occlusion/sector strategy and NavMesh only as required by the final level design.
- [ ] Test traversal, combat sightlines, cover, mission flow and Android memory/frame time on representative devices.

**Current decision:** keep this map in the future-use candidate set. It is not yet a production-ready or installed map.
