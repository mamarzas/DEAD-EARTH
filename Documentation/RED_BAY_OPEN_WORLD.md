# Red Bay Open World — Chapter 01 integration

**Project target:** Unity 6000.7.1f1, URP 17.7, offline Android survival game.  
**Status:** Editor-time world-generation pipeline committed. The generated Terrain/prefab and the installed Chapter 01 scene are created by running the Unity Editor command; they are not pre-generated binary assets in Git. Unity import, scene execution, NavMesh traversal, Android profiling and visual acceptance remain unverified until run in the target Editor/device environment.

## World identity and playable route

Red Bay is the southern coastal sector of the quarantined island, using the southern Caspian and Hyrcanian environment as ecological and architectural references. It is not a literal recreation of mainland Mazandaran.

Chapter 01 retains its three authored missions:

1. **01-01 — Shore Landing:** exposed coast, wreckage, equipment recovery and first human patrol.
2. **01-02 — Fog Forest:** wet broadleaf forest, gullies, service tracks, communications outpost and evidence discovery.
3. **01-03 — Forest Escape:** river valley, damaged crossing, cave/service passage and extraction bank.

The generated 1 km world is a geographic foundation for this route, not a claim that every district or landmark is a fully playable destination.

## What the Editor builder creates

- 1,024 m × 1,024 m Unity Terrain, 1,025 × 1,025 heightmap, 1,024 alphamap and a real TerrainCollider.
- Five generated TerrainLayers: Caspian pebble, wet sand, forest soil, Hyrcanian grass and exposed limestone.
- 1,450 deterministic broadleaf tree instances with a reusable prefab.
- A western Caspian water shelf and a curved river surface through the Flooded Valley. Both use a lightweight vertex-animated URP water shader.
- Five named landmarks: Fisherman's Cove, Black Pine Radar Station, Flooded River Crossing, Ridge Watchtower and The Salt Wreck.
- Packed-earth trails following the authored route network.
- A local rain emitter capped at 560 particles, following the active camera, plus restrained exponential-squared fog drift.
- A coarse Editor-baked NavMesh asset and a runtime bootstrap. The world does not bake NavMesh on Android startup.

## 01-01 Shore Landing art pass

The open-world builder now invokes `ShoreLandingArtPassBuilder` during world assembly. This adds a deterministic, editor-authored art layer to the opening 01-01 route: helicopter crash secondary wreckage, torn fishing net, driftwood, small human traces, evacuation-ledger evidence, a three-knock marker and a coastal relay mast. The source and acceptance gates are documented in [SHORE_LANDING_ART_PASS.md](SHORE_LANDING_ART_PASS.md).

The pass preserves the existing `Landing.json` objectives and patrol data. Added detail is visual-only and combined by material into persistent mesh assets under `Assets/Resources/World/RedBay/ArtPass`; it does not add NavMesh sources or gameplay colliders. This is a narrative-dressing and renderer-budget pass, not final bespoke environment art or proof of visual acceptance. Inspect the combined mesh bounds and all 01-01 interaction anchors in Unity before release.

## Protecting the existing mission

The existing LandingIsland runtime owns the original Chapter 01 gameplay corridor (approximately x = -18..18, z = -5..283), including its floor, prop sectors, modular communications outpost and runtime navigation. The open-world Terrain punches a matching hole in that footprint; the new coarse NavMesh source also omits that corridor. When the generated world root is present in Chapter01, LandingIsland keeps the floor and interior cover but omits only the four perimeter barriers so the player can leave the starter corridor. Without the world root, the original bounded layout remains unchanged. New open-world trails begin at the northern edge instead of laying a second road across the old mission floor.

This is a compatibility boundary, not proof that the transition is correct. The first Unity review must verify the Terrain hole edge, the connection between the old runtime NavMesh and the new baked NavMesh, player spawn, enemy patrols, mission targets, save/checkpoint restoration and collision at the z≈288 m join. Do not delete the original LandingIsland floor or navigation to make the new terrain appear cleaner.

## Build and install

1. Open the repository-root Unity project in **Unity 6000.7.1f1**.
2. Open **DEAD-EARTH/World/Build + Install Red Bay into Chapter 01** from the Unity menu.
3. The command opens Assets/Scenes/Chapter01.unity, rebuilds the generated world idempotently, creates the reusable prefab and generated assets under Assets/Resources/World/RedBay, then saves the scene.
4. Inspect the Terrain holes and shoreline in Scene view.
5. Enter Play Mode and verify the mission route, river crossing, collision, player spawn, enemies, objectives, weather and console.
6. Build and profile on low- and mid-range Android devices before release.

The older **Assemble Red Bay Open World (1 km)** command remains available for building into the currently active scene. The Chapter 01 installer is the preferred path.

## Art-quality boundary

This pass adds actual terrain, biome masks, water, rain, fog, trails and landmark placement. The generated tree and landmark geometry are still procedural blockout meshes (for example, primitive canopy clusters and modular boxes), not final bespoke AAA environment art. The existing modular Red Bay outpost and licensed CC0 environment kit remain separate assets; they are not silently replaced or claimed to be fully integrated into every generated landmark.

Final art still needs authored Hyrcanian tree variants, ground-cover clusters, shoreline debris, fishing props, weathered building kits, rock formations, decals, material breakup, LODs, occlusion and carefully composed vistas. Asset provenance and mobile texture budgets must be retained.

## Acceptance gates

- [ ] Unity compiles all Editor and runtime scripts without errors.
- [ ] Generated Terrain holes leave the existing Chapter 01 corridor intact.
- [ ] TerrainCollider, shoreline, river banks and bridge have no visible or physical gaps.
- [ ] Existing and new NavMesh data connect where the authored route requires it; no duplicate or unreachable islands.
- [ ] Player spawn, all three Chapter 01 missions, enemies, objectives and checkpoints remain valid.
- [ ] Rain emitter follows the camera and remains within the particle cap.
- [ ] Water shader compiles on the Android graphics APIs selected by the project.
- [ ] Low/mid Android profiling confirms acceptable CPU, GPU, memory, draw calls and 30 FPS stability.
- [ ] Visual review replaces blockout landmarks/vegetation before any AAA-quality claim.

## Validation available in this repository

Run python -m unittest discover -s scripts/tests -p "test_red_bay_world_builder.py" -v to check source-level invariants for the builder, legacy corridor preservation, river alignment, animated water and bounded rain. These tests do **not** substitute for Unity Editor compilation, Play Mode, NavMesh or device QA.
