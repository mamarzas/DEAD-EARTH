# Red Bay Open World — Chapter 01 integration

> **Canonical map authority:** see [RED_BAY_CHAPTER01_MASTER_MAP_V2.md](RED_BAY_CHAPTER01_MASTER_MAP_V2.md) and [RED_BAY_CHAPTER01_MAP_LAYOUT_V2.json](Production/RED_BAY_CHAPTER01_MAP_LAYOUT_V2.json). The active Terrain is 1,024 × 1,024 m; the 1,600 m figure is future master-island expansion only. The corrected player entry is the southern beach, not the western coast.

**Project target:** Unity 6000.7.1f1, URP 17.7, offline Android survival game.  
**Status:** open-world generation and migration code authored on `world/red-bay-open-world-rebuild`. Generated TerrainData, textures, prefabs, NavMesh and Scene serialization still require the Unity Editor build command. No Play Mode, visual or Android performance pass is claimed yet.

## World identity

Red Bay is the southern coastal sector of the quarantined island, using the southern Caspian and Hyrcanian environment as ecological and architectural references. It is not a literal recreation of mainland Mazandaran.

Chapter 01 retains its three authored missions:

1. **01-01 — Shore Landing:** exposed coast, wreckage, equipment recovery and first human patrol.
2. **01-02 — Fog Forest:** wet broadleaf forest, gullies, service tracks, communications outpost and evidence discovery.
3. **01-03 — Forest Escape:** river valley, damaged crossing, cave/service passage and extraction bank.

The master terrain is now the actual ground surface for 01-01. The former 36 × 288 m floor is retired rather than hidden beneath the expanded map.

## Editor build output

The Chapter 01 builder creates:

- Continuous 1,024 × 1,024 m Unity Terrain, 1,025 × 1,025 heightmap and 1,024 alphamap.
- Five biome TerrainLayers: Caspian pebble, wet sand, forest soil, Hyrcanian grass and exposed limestone.
- 512 px diffuse, normal and linear mask maps per TerrainLayer, imported with mipmaps and compression.
- Three mesh-built Hyrcanian broadleaf tree silhouettes (ironwood, hornbeam and alder) with tapered trunk/branch structures, clustered low-poly canopies and a deterministic target of 2,800 terrain tree instances (300 full-geometry LOD slots; the remainder use Terrain billboards).
- Four instanced, ecology-driven Terrain Detail layers on a 512 × 512 density grid (2 m per cell): broad forest-floor grass, moisture-biased Hyrcanian ferns, near-channel Caspian reeds and low outer-bank floodplain sedge. All share route and slope exclusions; reed and sedge bands do not overlap or populate the active channel.
- A deterministic 500-placement environmental detail pass, combined into 24 m sector meshes and kept visual-only (no extra colliders). Placement reads `Landing.json` and clears mission targets, existing prop footprints and patrol endpoints before sampling.
- Eight story architecture prefabs (fisher house, net shed, checkpoint office, relay hut, clinic, ranger shelter, warehouse and pump house), grounded against flattened Terrain pads. Each has a detailed LOD0 and a lightweight LOD1 silhouette proxy; enterable buildings have collision-backed entry steps and walkable floor/step NavMesh sources.
- Twenty-eight placed instances from the 12-family LOD prop pack; each placed prefab carries LOD0/LOD1, an LODGroup and a reviewed BoxCollider. The structural audit expects 37 LODGroups across eight buildings, 28 props and the communications outpost.
- Caspian water shelf, curved river, packed-earth routes, five named landmarks and local storm weather.
- The modular communications outpost authored into the world prefab, grounded against the Terrain height and included in the full-world NavMesh bake.
- A full-world baked NavMesh asset and runtime bootstrap; Android startup does not bake the 1 km terrain.

## Retiring the legacy 01-01 map

The following legacy geometry has been removed from the 01-01 runtime path:

- The 36 × 288 m procedural floor mesh.
- The matching floor BoxCollider and the old interior cover box.
- The four perimeter wall colliders.
- The low-poly `RedBayVista` backdrop that duplicated the new terrain geography.
- The Terrain hole and NavMesh triangle exclusion previously reserved for the legacy corridor.

`Landing.json` remains authoritative for mission objective IDs, enemy patrols and prop placements. Sector streaming remains in `LandingIsland`; it now adds mission content to the authored Terrain rather than creating a second ground plane. Later scaled missions retain their own mission-specific floor generation.

The communications outpost is generated as part of the Editor-authored world, not instantiated a second time at runtime. `LandingIsland` locates and reuses that scene-owned outpost and does not destroy it when mission runtime state is disposed.

The 01-01 runtime exposes the full 1 km world bounds to traversal and camera systems while retaining existing objective and prop coordinates in their original coastal-route coordinate space.

The Terrain NavMesh excludes only the modular outpost's floor footprint. The outpost's floor and stair meshes are walkable sources; its wall/roof modules are non-walkable sources. This avoids overlapping Terrain and outpost navigation surfaces.

## Build and install

1. Open the repository-root Unity project in **Unity 6000.7.1f1**.
2. Open **DEAD-EARTH → World → Build + Install Red Bay into Chapter 01**.
3. The command opens `Assets/Scenes/Chapter01.unity`, rebuilds generated Terrain, PBR maps, vegetation, routes, landmarks and outpost, bakes the full-world NavMesh, saves the Scene and runs the structural audit.
4. Review `Documentation/Reports/RED_BAY_WORLD_AUDIT.md` generated by the Editor.
5. Inspect coast, terrain transitions, outpost, forest routes, river banks and landmark silhouettes in Scene and Game views.
6. Run Play Mode through all Chapter 01 mission beats, including objective interaction, patrol navigation, outpost traversal, cave approach and extraction.
7. Build and profile on the minimum supported Android device and at least one mid-tier device.

The older **Assemble Red Bay Open World (1 km)** menu remains available for generation into the currently active scene. The Chapter 01 installer is the preferred path.

## Reused production asset libraries

The world builder now reuses the existing production asset work instead of duplicating it:

- Eight 1024 px PBR architecture prefabs and ten shared URP material families from `RedBayRealismAssetBuilder`.
- A deterministic 500-placement, 24 m sector-combined environmental detail pass.
- Twelve LOD prop families from `RedBayPropPackBuilder`, with 28 authored placements across the cove, wreck, outpost, river crossing, ridge and radar station.
- Ten concept reference sheets under `Assets/ArtSource/RedBay/ConceptSheets/`.
- An 8.2 MB Caspian fishing-skiff GLB source under `Assets/ArtSource/RedBay/Generated/`. The hero import pipeline deliberately does not fabricate LODs or collision; the skiff remains a source asset, not a runtime-ready placed object.

### 2026-12-29 coastal and river PBR expansion

The shared generator now authors three additional deterministic, seamless URP/Lit surface families (1,024² BaseColor, tangent-space Normal, packed Metallic/AO/Height/Smoothness Mask and dedicated AO):

- `WetCaspianSilt`: dark, saturated fine sediment with high moisture response and restrained micro-relief; bound to optional Route C, the narrow wet Hyrcanian drainage path.
- `SaltCrustEfflorescence`: pale mineral bloom and shallow crystalline relief, suppressed where the surface remains wet; bound to exposed hull and mast faces at POI 05, The Salt Wreck.
- `RiverBiofilmStone`: damp olive biofilm and porous mineral stone response; bound to the culvert at POI 03, Flooded River Crossing.

The material terms are deterministic periodic fields. Per-pixel salt coverage is proportional to exposed/drying conditions, while biofilm coverage is moisture-biased; normal maps are derived from the wrapped height field with central differences. No random runtime material mutation, external-source texture overwrite, mission ID change or new runtime actor is introduced. These maps are generated by the existing Editor builder on the next authorized Red Bay build; they have not yet been generated/imported by Unity in this CI-only execution.

## Quality boundary

This pass upgrades the terrain material pipeline, foliage variation, understory, continuous terrain and navigation integration. It does not convert all five landmarks into final bespoke AAA assets. Several landmark subassemblies remain procedural blockout geometry and must be replaced or dressed with authored hero/mid-tier assets, final UVs, PBR maps, LODs and collision proxies.

The communications outpost uses the existing licensed modular kit and retains its CC0 provenance. Do not silently replace source assets or remove the license record.

## Structural and release acceptance

- [ ] Unity compiles runtime and Editor scripts without errors.
- [ ] Terrain has no holes and no legacy 36 × 288 m floor mesh/collider is spawned.
- [ ] Five terrain layers have diffuse, normal and linear mask maps.
- [ ] Three tree prototypes, at least 2,500 tree instances and four ecological detail prototypes (grass / fern / near-bank reed / floodplain sedge) are present.
- [ ] Floodplain sedge is limited to the authored later-valley envelope, outer river banks, low slopes and access-clearance masks; the active channel and crossing/pump footprints remain clear.
- [ ] The Editor audit samples low-slope forest-floor cells and confirms at least 55% contain grass, samples eligible low-slope outer-bank cells for at least 45% sedge coverage, and confirms the reed band is non-empty without overlapping sedge.
- [ ] Outpost is authored once, grounded to Terrain and included in baked navigation.
- [ ] Terrain and outpost NavMesh surfaces connect without stacked or unreachable islands.
- [ ] Player movement, enemy patrols, objective interactions, checkpoints and mission transitions pass in Play Mode.
- [ ] Coast, forest, river and landmarks are visually reviewed at Low / Medium / High quality.
- [ ] Water, rain, foliage, shadows and transparent effects are checked for overdraw.
- [ ] CPU, GPU, memory, draw calls, texture residency and loading stalls are measured on Android.

## Validation

Run:

```bash
python -m unittest discover -s scripts/tests -p "test_red_bay_world_builder.py" -v
```

These tests check source-level invariants only. They do not substitute for Unity Editor compilation, Scene generation, Play Mode, NavMesh traversal, visual review or device profiling.
