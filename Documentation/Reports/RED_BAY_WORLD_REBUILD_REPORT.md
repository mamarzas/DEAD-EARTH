# Red Bay world rebuild — implementation report

**Branch:** `world/red-bay-open-world-rebuild`  
**Pull request:** #103 — Rebuild Red Bay as a continuous 1 km playable world  
**Target Editor:** Unity 6000.7.1f1 / URP 17.7  
**Implementation status:** source and Editor pipeline authored; Unity-generated runtime assets and in-Editor validation are still pending.

## What changed

### Legacy map retirement
- Removed the 36 × 288 m 01-01 floor generation path and its floor/perimeter collision geometry.
- Removed the low-poly `RedBayVista` runtime generator and marked its design document as retired.
- Removed the old Terrain hole/corridor exclusion. The 01-01 Terrain is now continuous.
- Kept `Landing.json` objective, patrol and prop coordinates in their existing mission coordinate space.
- Updated 01-01 world bounds to expose the full 1,024 × 1,024 m world without scaling the legacy objective coordinates.
- Kept `FloorScaled(level)` for the fourteen later scaled campaign missions.

### World and terrain authoring
- 1,024 × 1,024 m Terrain, 1,025 × 1,025 heightmap and 1,024 alphamap.
- Five biome TerrainLayers with diffuse, normal and linear mask maps, plus mipmap/compression import validation.
- Deterministic building and landmark terrain pads so authored structures sit on flattened ground.
- Three procedural broadleaf tree silhouettes built from tapered trunk/branch meshes and clustered canopy meshes; target 2,800 Terrain tree instances with a 300 full-geometry LOD cap and billboard fallback.
- Two mask-driven understory detail prototypes.
- The 500-point detail pass reads `Landing.json` and avoids authored objectives, prop footprints and patrol endpoints.
- Continuous coastal and river geography, routes, five named landmarks, storm weather and full-world baked navigation.

### Reused production asset libraries
- Eight named story-building prefabs with shared 1K URP PBR surface families and two-level LODGroups; enterable buildings include collision-backed steps and walkable NavMesh floor sources.
- A 500-placement environmental dressing pass combined into 24 m sector meshes; visual-only details do not add per-object colliders.
- Twelve LOD prop families with 28 authored placements across the cove, wreck, outpost, river crossing, ridge and radar station.
- The communications outpost receives a one-renderer box-silhouette LOD1 proxy; the Editor audit enforces a 3,000-triangle ceiling. The world audit expects 37 populated LODGroups (8 buildings + 28 props + 1 outpost).
- The modular communications outpost is authored into the world once; its floors/stairs and structural obstacles contribute to the baked NavMesh.
- Ten concept reference sheets and an 8.2 MB fishing-skiff GLB source are staged. Blender 4.3.2 imported it successfully (59,945 vertices, 89,546 triangles, one material and three 2K images); Khronos glTF Validator reported zero errors and zero warnings, with four non-fatal buffer-view hints. Its normalized scale is not verified, so the skiff remains a source asset rather than a runtime instance.

### Runtime and navigation
- `LandingIsland` reuses the scene-owned outpost and pre-baked full-world NavMesh for 01-01.
- Later scaled missions retain their own scaled floor and runtime navigation path.
- Terrain NavMesh triangles are excluded beneath authored building/outpost footprints; walkable floors/steps and non-walkable wall/roof/large-prop sources are added explicitly.
- Runtime sector streaming remains in place for mission props.

## Build in Unity

1. Open the repository-root project in Unity 6000.7.1f1.
2. Run **DEAD-EARTH → World → Build + Install Red Bay into Chapter 01**.
3. Wait for PBR material, architecture, prop, 500-point detail, Terrain, vegetation, outpost and NavMesh generation to finish.
4. Review `Documentation/Reports/RED_BAY_WORLD_AUDIT.md`.
5. Inspect the coast, buildings, outpost, forest, river crossing and ridge in Scene and Game views.
6. Run all Chapter 01 objectives and enemy patrols in Play Mode.
7. Profile Low/Medium/High quality on the minimum supported and a mid-tier Android device.

## Validation boundary

The repository CI validates source-level contracts, metadata/GUID integrity and Python regression tests. It does **not** execute the Unity Editor builder. No claim is made that the generated TerrainData, prefabs, NavMesh, serialized Chapter01 Scene, Play Mode traversal, lighting, GPU cost or Android performance have been visually or physically verified yet.

The first Unity Editor build is the required integration gate. Do not merge this as a release-ready AAA environment until the generated audit passes, the Scene has been visually reviewed and Android profiler captures are attached.
