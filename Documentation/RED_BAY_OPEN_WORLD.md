# Red Bay Open World

## What this build creates

The **Assemble Red Bay Open World (1 km)** editor command creates an authored Unity environment under `Assets/Resources/World/RedBay`.

- 1,024 m x 1,024 m Unity Terrain with a 1,025 x 1,025 heightmap and a real TerrainCollider.
- Five generated TerrainLayers: Caspian pebble, wet sand, forest soil, Hyrcanian grass and exposed limestone.
- 1,450 deterministically placed broadleaf tree instances using a reusable tree prefab and Unity Terrain tree rendering.
- A western Caspian water shelf and a packed-earth trail network.
- Five named points of interest: Fisherman's Cove, Black Pine Radar Station, Flooded River Crossing, Ridge Watchtower and The Salt Wreck.
- A coarse terrain mesh used to bake a static NavMesh asset in the Editor. A small runtime bootstrap activates the baked asset; no runtime NavMesh bake is performed.
- A reusable `RedBay_OpenWorld.prefab` containing terrain, landmarks, trails and NavMesh bootstrap.

## Build

1. Open the Unity 6000.7.1f1 project and open the intended Chapter 01 scene.
2. Run **DEAD-EARTH > World > Assemble Red Bay Open World (1 km)**.
3. Save the scene. The builder also writes the reusable world prefab and source assets.
4. Inspect the map in Scene view and Play Mode, especially the coast-to-forest transitions, the river crossing and the radar ridge.
5. Check the Unity Console for NavMesh bake warnings and missing packages.

The terrain origin is (-512, -0.3, -60). The original Chapter 01 corridor remains near x=0 and z=0..288 so the current mission route is not deliberately displaced. The new terrain is authored as a large environment foundation; do not remove the old LandingIsland floor or runtime navigation until the existing mission, enemy spawns, save checkpoints and collision have been checked against the new terrain.

## Gameplay and performance gates

- The baked NavMesh is a coarse terrain navigation surface. It does not yet include obstacle carving for every prop, custom off-mesh links, or a full mission route graph.
- Existing runtime LandingIsland navigation and sector streaming remain in place. The expanded environment prefab is a separate scene-level world layer; merge its navigation and sector ownership only after PlayMode verification.
- Tree count is fixed at 1,450 as an initial mobile-friendly density target, not a measured frame-time guarantee. Profile on low- and mid-range Android devices.
- Terrain texture compression, tree LOD/billboard quality, occlusion, shadow distance, memory use, and 30 FPS stability must be verified on device.
- The procedural landmarks are original blockout geometry with colliders, not final bespoke art. Replace them progressively with authored modular GLB assets when credits and import pipeline are available.
- The Creations3D radar outpost GLB previously generated for this project is not automatically imported by this builder; its export/import remains a separate asset-pipeline task.

## Acceptance checklist

- [ ] Unity imports scripts and generated assets without compile errors.
- [ ] TerrainCollider matches TerrainData.
- [ ] Player spawn and the Chapter 01 objective remain reachable.
- [ ] NavMesh is visible and connected across the intended trails.
- [ ] Enemy agents can traverse the coast, crossing and ridge routes.
- [ ] No major overlap between the generated world and existing LandingIsland floor/outpost.
- [ ] Android profiling confirms acceptable CPU, GPU and memory use.
