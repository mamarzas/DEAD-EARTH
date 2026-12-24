# Red Bay map asset integration

## Communications outpost asset

Chapter 01 uses the modular abandoned communications outpost kit:

- Source project: [ModKit — Modular Building Kit & Prop Pack](https://github.com/JaronKBragg7337/asset-pack-ue-threejs-blender-unity)
- License: CC0 1.0. The original source license is preserved at [ThirdPartyLicenses/ModKit-CC0-1.0.txt](ThirdPartyLicenses/ModKit-CC0-1.0.txt).
- Imported library: 17 individual FBX meshes under `Assets/Resources/Environment/RedBay/Models/`.
- Layout: floor modules, damaged/reinforced wall segments, doorway, windows, arch, vent wall, partial roof, stairs, support columns, rubble, crates, barrels and pipes.
- Layout source: `Assets/Resources/Environment/RedBay/OutpostLayout.json`.
- World anchor: approximately X = -10 m, Z = 130 m; the Editor builder samples the continuous Terrain height and applies a small 2 cm seating offset.

The source pack contains 38 modular meshes (approximately 40,600 triangles across the complete kit). Its geometry uses bevels and weighted normals; the source README describes simple PBR placeholder materials. Red Bay uses a curated subset and assigns URP/Lit weathered-concrete, corroded-metal, timber and rubble materials.

## Additional story architecture and prop pack

The world builder also consumes the Red Bay production libraries:

- `RedBayRealismAssetBuilder` generates eight named story buildings, seven shared URP PBR surface families, eleven bounded VFX prefabs and a deterministic 500-point environmental detail pass.
- `RedBayPropPackBuilder` generates twelve reusable LOD0/LOD1 prop prefabs with root BoxColliders. The world layout places 28 instances around Fisherman's Cove, The Salt Wreck, the communications outpost, Flooded River Crossing, Ridge Watchtower and Black Pine Radar Station.
- Ten concept sheets are stored in `Assets/ArtSource/RedBay/ConceptSheets/` as visual references only.
- The 8.2 MB Caspian fishing-skiff GLB is staged under `Assets/ArtSource/RedBay/Generated/`. It is not placed in runtime because the source wrapper intentionally has no fabricated LODGroup or collision proxy.

## Editor-time world integration

The production builder reads `OutpostLayout.json`, instantiates the required FBX prefabs beneath `RED BAY | 1 km Open World`, assigns the environment materials, creates static MeshColliders and collects navigation sources.

- Floor modules and stairs are walkable NavMesh sources.
- Walls, roof modules and structural pieces are marked non-walkable.
- The coarse Terrain NavMesh omits the outpost floor footprint so the two surfaces do not overlap.
- The outpost is serialized into `RedBay_OpenWorld.prefab` and the installed Chapter 01 Scene.
- `LandingIsland` finds and reuses the authored outpost. It does not instantiate a duplicate or destroy the scene-owned outpost during runtime disposal.
- The runtime still streams mission props in 24 m sectors and retains the existing objective and enemy data.

Missing layout data, prefabs, mesh filters or renderers cause the Editor build to fail loudly rather than silently produce an incomplete outpost.

## Unity import notes

The source pack recommends metre-scale FBX import with unit conversion enabled, scale factor 1 and imported normals. The imported meshes are the source pack's Unity-compatible single-mesh FBX exports; the separately exported LOD chain is not yet wired into this runtime compound. A scoped Editor `AssetPostprocessor` configures metre-scale units, imported normals and import-time collision generation for this environment folder.

## Mobile-performance considerations

The outpost uses a curated subset of the kit. Exact instantiated triangle count, draw calls, overdraw, memory, physics cost and frame time have not been captured on a target Android device. Profile these before adding more high-resolution structures.

The source pack does not include photorealistic 2K/4K surface maps. Future material upgrades may use CC0 PBR textures from Poly Haven or ambientCG, preserving provenance and license records.

## Verification status

The structural audit checks that the generated outpost exists, has meshes and has matching MeshCollider coverage. Unity Editor import, Play Mode, Android IL2CPP build, physical-device performance, visual QA and NavMesh traversal still require a configured Unity Editor 6000.7.1f1 environment.
