# Red Bay map asset integration

## What was added

Chapter 01 now builds a modular abandoned communications outpost in the forest/station section.

- Source project: [ModKit — Modular Building Kit & Prop Pack](https://github.com/JaronKBragg7337/asset-pack-ue-threejs-blender-unity)
- License: CC0 1.0. The original source license is preserved at [ThirdPartyLicenses/ModKit-CC0-1.0.txt](ThirdPartyLicenses/ModKit-CC0-1.0.txt).
- Imported library: 17 individual FBX meshes under `Assets/Resources/Environment/RedBay/Models/`.
- Layout: 30 floor modules, damaged/reinforced wall segments, doorway, windows, arch, vent wall, partial roof, stairs, support columns, rubble, crates, barrels and pipes.
- The compound occupies approximately 24 m × 20 m and is positioned at world offset `(-10, 0.02, 130)`.

The source pack contains 38 modular meshes (approximately 40,600 triangles across the complete kit). Its geometry uses bevels and weighted normals; its README says the kit does not require texture maps and uses simple PBR placeholder materials. This change imports a curated subset and builds a custom layout for Red Bay rather than dropping in the source showcase scene unchanged. Runtime materials are replaced with URP/Lit weathered-concrete, corroded-metal, timber and rubble tints so the imported geometry does not depend on the source renderer's default shader.

## Runtime integration

`LandingIsland` reads `OutpostLayout.json` through Unity's `Resources` API and instantiates the FBX modules before creating the Chapter 01 NavMesh. A targeted Unity ModelImporter postprocessor adds MeshColliders when the FBX assets are imported, avoiding per-frame or per-sector collider generation. The runtime keeps a fallback collider path for missing import metadata. Structural meshes become non-walkable NavMesh sources, the floor panels reuse the existing walkable shore surface, and stairs are supplied as a walkable NavMesh source.

Existing prop placements whose centres fall inside the outpost clearance rectangle (`x=-16..12`, `z=124..148`) are skipped to prevent the original vegetation and camp props from intersecting the new structure. Mission targets and enemy patrol data are unchanged.

The surrounding world continues to use 24 m prop sectors. The outpost is a static landmark kept resident while Chapter 01 is active. Its 2 cm vertical offset avoids coplanar overlap between the imported floor tiles and the procedural terrain surface.

## Unity import notes

The source pack recommends metre-scale FBX import with unit conversion enabled, scale factor 1, and imported normals. Do not combine meshes until collider, occlusion and material behaviour have been profiled. The imported meshes are the source pack's Unity-compatible single-mesh FBX exports; the pack's separately exported LOD chain has not been wired into this runtime compound. A scoped Editor `AssetPostprocessor` sets metre-scale units, imports source normals, disables unused animation/camera/light data, and enables import-time collision generation only for this environment folder.

## Mobile-performance considerations

The outpost uses a small curated mesh subset, but the exact instantiated triangle count, draw calls, overdraw, memory, physics cost and frame time have not been captured on a target Android device. Profile these before expanding the environment with high-resolution photogrammetry or additional large structures.

The imported pack does not include photorealistic 2K/4K surface maps. Future material upgrades can use CC0 PBR textures from Poly Haven or ambientCG, but these have not been bundled into this change.

## Verification status

A PlayMode integration assertion checks that all layout placements load and each rendered mesh receives a collider. Unity Editor import, PlayMode execution, Android IL2CPP build, physical-device performance, visual QA and NavMesh traversal still require a configured Unity Editor 6000.7.1f1 environment and must not be treated as already passed.
