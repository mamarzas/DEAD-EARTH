# Red Bay playable terrain foundation

This branch adds an editor-time terrain authoring pipeline on top of the Red Bay vista in PR #57.

## Generate the terrain asset

1. Open the root Unity project in Unity 6000.7.1f1.
2. Open the intended Chapter 01 scene (or a dedicated Red Bay test scene).
3. Run **DEAD-EARTH > World > Build Red Bay Terrain**.
4. Save the scene after reviewing the created terrain instance.
5. Inspect the terrain from the beach, central route, forest edge and outpost viewpoints.

The builder creates:
- a 360 m x 420 m Unity Terrain with a 513 x 513 heightmap;
- a real TerrainCollider using the same TerrainData;
- four generated terrain layers (pebble/sand, packed soil, Hyrcanian grass, exposed rock);
- a flat central starter corridor aligned approximately with the existing Chapter 01 route;
- a river valley and rising forested eastern slopes;
- a reusable Terrain prefab and TerrainData asset under `Assets/Resources/World/RedBay`.

The generator is deterministic and editor-only. It does not create terrain at mobile runtime and does not silently alter the existing mission data.

## Integration gates before playable expansion

This is a terrain foundation, not a claim that the full 360 x 420 m region is already navigable. Before changing the mission footprint:
- reconcile the new Terrain instance with the existing LandingIsland floor so there is no z-fighting or duplicate ground;
- assign and verify the NavMeshSurface collection layer, agent type, bounds and bake result;
- add authored traversal routes, cover, POIs and mission markers;
- connect sector streaming and out-of-bounds rules to the new bounds;
- verify player spawn, enemies, objective targets, save/checkpoint restoration and pathfinding;
- test slopes and collision on device;
- profile terrain draw distance, texture memory, LOD and frame time on low/mid-range Android.

The current vista meshes remain scenic, non-colliding backdrops. The new TerrainCollider is the first actual terrain collision surface, but expanded traversal is not enabled by this PR alone.
