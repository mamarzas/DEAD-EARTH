# DEAD-EARTH Enemy Character Asset Review

## Decision summary

The visual target requested for DEAD-EARTH is semi-realistic or realistic, not low-poly or cartoon-like. The assets below are free to acquire through their publishers, but their licenses differ. **None of these binary assets has been imported into this repository yet.**

## Best visual candidates

### 1. FREE Zombie Male AAB — strongest male candidate

- Publisher: SP Studio New Punch
- Source: https://assetstore.unity.com/packages/3d/characters/humanoids/free-zombie-male-aab-336744
- Publisher describes it as a realistic character.
- 21,145 triangles, 13,000 vertices.
- Five PBR materials and 24 textures at 2048 px.
- Humanoid/Mecanim-ready.
- No animation clips included.
- Unity Asset Store Standard EULA; this is not CC0. Keep the asset's license and do not redistribute the original package as a standalone download.

### 2. Free Female Zombie — strongest female candidate

- Publisher: AisenCorporation
- Source: https://assetstore.unity.com/packages/3d/characters/creatures/free-female-zombie-286579
- 19,873 triangles, 10,331 vertices.
- 20 textures at 2048 px and five materials.
- Humanoid rig; no animations included.
- Publisher lists compatibility with Built-in, URP and HDRP.
- Unity Asset Store Standard EULA; this is not CC0. Keep the asset's license and do not redistribute the original package as a standalone download.

These two are the best initial candidates for a more realistic direction. They still require visual approval in Unity because store screenshots and technical specifications cannot prove that their materials match the project's actual lighting and render pipeline.

## Additional variety candidate (less realistic)

### 3. Polyy.AI — 3D Zombies Pack

- Source: https://polyyai.itch.io/3d-zombies-pack
- 16 distinct characters in GLB format with embedded PBR textures.
- 52-bone humanoid rig, Mixamo-style bone names.
- Approximately 7.3k–19.8k triangles per character.
- 1024 px texture maps.
- CC0 1.0, according to the publisher; commercial use and modification are permitted.
- The publisher tags the pack as low-poly. It is therefore useful as a possible variety/placeholder set, but it is **not the best match** for the requested realistic art direction.
- The publisher describes the pack as AI-assisted.

## Recommended project decision

1. Prioritize visual review of the male and female Unity Asset Store candidates.
2. Keep the 16-character CC0 pack optional; do not mix it into the main roster unless its style looks coherent beside the selected realistic models.
3. Preserve existing Sentry and Warden assets. New models must use separate folders and prefabs.
4. After the archive is obtained through the publisher's official download flow, import into a dedicated source folder and verify scale, materials, rig mapping and mobile performance in the project's actual Unity version.
5. Create project-owned prefabs only after those checks pass. Do not mark an asset as installed merely because it appears in this document.

## Repository import status

**Not imported.** This review adds research and licensing notes only. The source archives were not available to this session for binary download, and no FBX/GLB/texture files or Unity prefabs were added. Unity Editor import, material validation, rig validation, scene testing and device profiling remain outstanding.
