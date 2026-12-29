# DEAD-EARTH — Red Bay Open-World Production Specification

> **Canonical spatial authority:** [RED_BAY_CHAPTER01_MASTER_MAP_V2.md](RED_BAY_CHAPTER01_MASTER_MAP_V2.md) and [RED_BAY_CHAPTER01_MAP_LAYOUT_V2.json](Production/RED_BAY_CHAPTER01_MAP_LAYOUT_V2.json). Use those files for player entry, mission route, objective coordinates, access topology and coast corrections. This document remains the terrain/material/performance implementation specification.

**Status:** implementation pass in progress  
**Target:** Unity 6 / URP / Android-first open-world chapter  
**World footprint:** 1,024 × 1,024 metres  
**World origin:** X = -512 m, Z = -60 m  
**Design identity:** Caspian coastal settlement → quarantined Hyrcanian forest → flooded valley → military communications ridge

---

## 1. World-design intent

Red Bay is not a generic forest arena. Its geography must communicate a place that was inhabited, evacuated, militarised and partially repurposed by a covert research operation. The environment should tell this history without relying on exposition.

Four narrative layers must remain legible:

1. **Civilian life:** fishing huts, nets, moorings, boats, food storage, repair areas, personal belongings and ordinary service paths.
2. **Evacuation and quarantine:** blocked roads, warning signage, improvised barriers, abandoned transport, checkpoint evidence and contradictory evacuation notices.
3. **Military occupation:** observation positions, generator compounds, communications infrastructure, patrol routes, cable runs, field repairs and controlled access.
4. **Dead Earth research:** monitoring equipment, sealed containers, environmental sampling, erased records and evidence that conflicts with official radio traffic.

Echo Trace is an evidence-reconstruction mechanic, not an omniscient truth detector. Environmental evidence must be incomplete and occasionally contradictory.

## 2. Macro geography and traversal

The Terrain is continuous. The retired 36 × 288 m legacy floor must not be recreated as a separate mesh, BoxCollider or Terrain hole.

| Zone | Approximate world area / anchor | Gameplay and narrative purpose |
|---|---|---|
| Caspian shore | Western lowland, X ≈ -430 to -285 | Landing, wreckage, fishing settlement, exposed wet sand and pebble shelf |
| Coastal approach | X ≈ -80 to +80, Z ≈ -15 to 288 | Opening mission route; shallow relief and readable cover |
| Hyrcanian forest | X ≈ -20 to +390 | Dense broadleaf canopy, understory, hidden paths and patrol concealment |
| Flooded river | Curving channel, Z ≈ 292 to 970 | Crossing decisions, marsh edges, water sound and broken infrastructure |
| Ridge system | X ≈ 250 to 430, Z ≈ 600 to 900 | Long sightlines, watch positions and radar station approach |

Primary landmarks are authored at these anchors:

- Fisherman's Cove: (-350, 150)
- Black Pine Radar Station: (365, 825)
- Flooded River Crossing: (90, 455)
- Ridge Watchtower: (285, 670)
- The Salt Wreck: (-430, -15)

The opening route starts near (0, -15) and continues north through the forest trail network. Side routes should provide tactical choice, not merely decorative detours.

## 3. Biome and material language

### Coast
- Caspian pebble, wet sand, salt-stained timber, oxidised steel and dark shoreline rock.
- Use a distinct wet/dry transition band and tide residue decals.
- Avoid a uniform beach-colour strip; break it with drainage channels, driftwood, boat scars and local debris.

### Hyrcanian forest
- Temperate broadleaf canopy; do not turn the region into a conifer plantation.
- Use three primary silhouette families: Persian ironwood, hornbeam and alder.
- Layer canopy, midstory, fern/reed understory, leaf litter and exposed roots.
- Tree clusters must create readable lanes and controlled sightline breaks.

### River and ravine
- Wet clay, rounded river stones, exposed limestone, silt shelves, root systems and water-worn concrete.
- The river must have shallow margins, deeper channel sections and foam/shore transitions.
- Crossing geometry must read clearly from both banks.

### Military and research compounds
- Weathered concrete, corroded steel, faded signal paint, cable bundles, field repairs and selective warning illumination.
- Research equipment should feel more deliberate and maintained than the surrounding military structures.
- Use decals and prop clusters to explain function; avoid relying on coloured cubes or text labels.

## 4. Asset production tiers

| Tier | Assets | Recommended authoring target |
|---|---|---|
| Hero | Helicopter wreck, fishing vessel, radar dish, relay compound, bridge, cave entrance | Unique silhouette, authored UVs, 2K PBR set, collision proxy, LOD0–2 |
| Mid | Huts, sheds, generators, containers, watchtower modules, boats, barricades | Modular kit, 1K PBR, shared trim sheets, LOD0–1 |
| World architecture | Eight named story buildings authored as reusable prefabs | 1K PBR surfaces, LOD0 detailed geometry, LOD1 silhouette proxy, interior floor slab, authored openings, collision and NavMesh classification |
| Environmental dressing | 500 sector-combined detail placements | Static combined meshes, 24 m sectors, no per-detail collider |
| LOD prop pack | 12 reusable prop families; 28 world placements | LOD0/LOD1, root BoxCollider, obstacle contribution to NavMesh where required |
| Small props | Nets, rope coils, crates, barrels, tools, signs, personal evidence | 512–1K texture, GPU-instancing where possible |
| Foliage | Three tree families, broken trees, saplings, ferns, reeds, ground cover | Terrain tree prototypes, billboard/crossfade, density masks |
| Decals | Mud, tire tracks, salt, moss, rust streaks, bloodless disturbance marks, warning paint | Atlas-based, distance/angle fade, controlled overdraw |

Do not treat primitive blockout meshes as final assets. Every hero asset needs a final material pass, collision proxy and distance strategy before integration.

## 5. Terrain and rendering requirements

- Terrain: 1,024 × 1,024 m; heightmap 1,025 × 1,025.
- Five biome layers: Caspian pebble, wet sand, forest soil, Hyrcanian grass and exposed limestone.
- Each terrain layer uses a diffuse map, normal map and linear mask map (metallic / AO / height / smoothness channels); current generator targets 512 px tiling textures as a mobile-conscious baseline.
- Story architecture uses ten shared URP/Lit PBR material families with 1K base-colour, normal and metallic/gloss maps.
- The 500-point detail pass is combined into 24 m sector meshes; the 28 placed prop instances use LODGroup-based distance transitions.
- Terrain understory uses a 512 × 512 density grid over the 1,024 m terrain (2 m per cell), with separate grass, fern and reed layers. The grass mask is bounded by the Hyrcanian forest's X/Z biome extents and slope mask; it is deliberately not multiplied by river proximity. Fern density uses a smooth riparian-moisture factor, while reeds use a bank band approximately 7–105 m from the river centerline and never the active channel. A common route mask is applied to all three layers. The runtime keeps the existing 78 m detail draw distance and GPU-instanced billboard rendering.
- Terrain must have no legacy corridor holes.
- Terrain route relief should transition continuously into inland slopes.
- Terrain trees use three distinct broadleaf prototypes.
- Understory density is ecology-driven rather than a river-only mask: grass covers the broad forest floor, ferns are biased toward moist/shaded river margins, and reeds occupy only the riparian bank band. A shared slope/route exclusion prevents vegetation from obscuring traversal or objectives.
- Water and rain should not cast unnecessary real-time shadows.
- Hero props need authored LODs and simplified collision meshes.
- Use decals selectively; avoid stacked transparent surfaces and large full-screen particle emitters.

## 5A. Integrated environmental AI and rendering stack

The implementation contract and runtime boundaries are specified in [RED_BAY_ENVIRONMENTAL_AI_FRAMEWORK_FA.md](RED_BAY_ENVIRONMENTAL_AI_FRAMEWORK_FA.md). The canonical world build now installs the following systems from `RedBayEnvironmentalFrameworkBuilder`:

- deterministic offline utility AI for Coast, Forest, Outpost, River, Cave and Ridge;
- five weather patterns with hysteresis and bounded transition times;
- connection to the canonical AcousticStimulusBus and public CampaignDirector events;
- weather-driven shader globals, surface wetness, wind and biome-local particles;
- fair fog/rain sight-range attenuation in the existing evidence-based EnemyCombatBrain;
- procedural RGBAHalf overcast sky cubemap and URP color/white-balance/ACES profile;
- speed- and event-gated CameraOnly motion blur;
- throttled near-field Planar Reflection for the Caspian shelves;
- four local light-shaft volumes and wind/transmission foliage shader response.
- three local 8-step scene-depth-clipped raymarched fog volumes, disabled on the lowest graphics-memory tier;
- opt-in URP character SkinSSS with painted thickness-map input, single-scattering back-light, shared tileable pore/roughness/redness/blemish maps and explicitly named material conversion;
- actor temperature/wetness propagation from the biome weather authority into NeuroBody/physiology and per-material skin property blocks.

This is an offline **utility-based environmental game AI**, not a cloud LLM or a trained deep-learning model. It does not mutate campaign/save state, spawn encounters, reveal hidden player/objective state or bypass line-of-sight rules. The procedural HDR sky is a generated RGBAHalf cubemap rather than a photographed location HDRI. Light shafts remain a geometric approximation; the additional local fog volumes use an eight-step depth-clipped ray integration and still require visual and device validation. SkinSSS is a mobile single-scattering approximation, not a multi-layer diffusion profile.

### 5C. Terrain morphology and route elevation

The continuous 1,024 m Terrain uses the versioned profile Documentation/Production/RED_BAY_TERRAIN_MORPHOLOGY_V1.json as the single source for authored coefficients and route centerlines. RedBayTerrainMorphology evaluates anisotropic Gaussian foothills, curved ridge cores/shoulders and perpendicular-distance drainage incision, then blends monotone cubic-Hermite elevation profiles into the five canonical routes: main mission, west cove, western forest flank, eastern utility flank and north ridge. The numerical source reference is Tools/red_bay_terrain_reference.py; its tests assert objective-anchor preservation, bounded relief, gully clearance and a 12% maximum analytical route-grade target.

The Editor audit samples the generated TerrainData along actual authored route polylines at no more than 0.5 m spacing and records a 65 × 65 Terrain-only slope distribution. These are source-authored acceptance checks, not evidence that TerrainData, route colliders or NavMesh have already passed in a licensed Unity Editor. The 12% bound describes the Terrain heightfield target; final walkable surfaces must still be measured after road/mesh blending and collider generation.

## 6. Mobile performance guardrails

These are provisional engineering budgets, not measured performance claims. Final values must be calibrated on the minimum supported Android device.

| System | Initial guardrail |
|---|---|
| Frame target | 30 FPS minimum on minimum tier; 60 FPS target on high tier |
| Main-thread frame budget | ≤ 25 ms at 30 FPS target |
| GPU frame budget | ≤ 25 ms at 30 FPS target |
| Visible terrain trees | Distance-cull and billboard; do not render every canopy at full detail |
| Understory | ≤ 80 m draw distance, low density, instanced |
| Hero props | LOD0 close, LOD1 mid, LOD2/impostor far |
| Shadow casters | Restrict to nearby hero objects and selected trees |
| Water/rain | No unnecessary shadow casting; quality-scaled particle counts |
| Collision | Primitive/convex proxies for small props; non-convex MeshCollider only for static architectural surfaces |
| Textures | Mipmaps, platform compression overrides, ASTC where supported |
| Streaming | Sector-based prop activation; keep distant world visuals static and low-cost |

A structurally passing Editor audit is not a substitute for Unity Profiler, Frame Debugger, Memory Profiler or device captures.

## 6.1 Floodplain micro-ecology

The later Flooded Valley uses a distinct low wetland-sedge layer rather than increasing tree density or filling the active river. With world position `(x,z)`, river centerline

`x_r(z)=118+55\sin(0.008z)+13\sin(0.021z)`

and lateral distance `d=|x-x_r(z)|`, the sedge density mask is:

`B_s(d)=S(38,46,d)\,[1-S(56,76,d)]`

`F_z(z)=S(315,355,z)\,[1-S(590,650,z)]`

`S_\theta(\theta)=1-S(18^\circ,30^\circ,\theta)`

`C(x,z)=[1-R(x,z)]\min(S(9,18,r_c),S(8,15,r_p))`

`\rho_s(x,z)=2.0\,F_z(z)\,B_s(d)\,S_\theta(\theta)\,C(x,z)\,[0.40+0.60N(x,z)]`

where `S(a,b,t)` is clamped cubic smoothstep, `R` is the existing route-influence mask, `r_c` and `r_p` are distances to the crossing and pump-house anchors, and `N\in[0,1]` is deterministic Perlin patch noise. The 512×512 terrain-detail grid gives 2 m cells. Density is integer-rounded to 0–2 GPU-instanced billboard clumps per cell. The near-channel reed band occupies 9–38 m; sedge begins only beyond that band and ramps in from 38–46 m before occupying the higher outer bank through 56 m and fading out by 76 m. The two density masks have no overlap, and the active water strip remains clear. A 9–18 m crossing clearance and 8–15 m pump-house clearance prevent the low plants from blocking the two later-world access footprints.

This is a low ground-cover layer, not a tree/prop multiplier. The Editor audit samples every fourth detail cell and requires at least 45% coverage among eligible low-slope outer-bank cells; it also retains the existing 55% forest-floor grass criterion and non-empty near-bank reed criterion.

## 7. Audio zones

- **Shore:** close surf, wind exposure, rope tension, loose hull creaks and distant gulls; avoid a constant loud wave loop.
- **Forest:** canopy wind, leaf movement, sparse birds/insects, wet footfall changes and occasional water trickle.
- **Outpost:** generator low-frequency bed, transformer hum, relay clicks, intermittent radio noise and cable vibration.
- **River:** broad water bed, near-bank detail, stone splashes, culvert resonance and cave reflections.
- **Ridge:** stronger wind exposure, distant forest wash and occasional metal mast resonance.

Each ambience layer needs an authored fade-in, steady-state level and fade-out. One-shot events should have spatial attenuation and cooldowns to prevent obvious repetition.

## 8. Unity installation and acceptance

Run:

**DEAD-EARTH → World → Build + Install Red Bay into Chapter 01**

The build performs Editor-time Terrain generation, material and foliage authoring, route/landmark assembly, baked NavMesh creation, Scene installation and a structural audit.

Acceptance gates:

1. No 36 × 288 m legacy floor mesh, floor BoxCollider or Terrain hole remains in 01-01.
2. TerrainData is 1,024 × 1,024 m with 1,025 height samples per axis.
3. All five terrain layers have diffuse and normal maps.
4. Three tree prototypes and at least 2,500 tree instances are present.
5. Four ecological detail prototypes are present: continuous forest-floor grass, moisture-biased ferns, near-channel reeds and low floodplain sedge.
6. The Editor density audit verifies at least 55% low-slope forest-floor grass coverage and at least 45% eligible outer-bank floodplain sedge coverage; river channel, traversable routes, crossing and pump-house access remain clear.
7. Full-world NavMesh asset is assigned and activated.
8. Player movement, enemy pathing, interactions and objective locations are checked in Play Mode.
9. Coast, forest, river and landmarks are reviewed in Game view at all quality tiers.
10. CPU, GPU, memory, draw calls, overdraw and texture residency are profiled on Android.
11. Screenshots and profiler captures are stored with the release candidate.

## 9. Known scope boundary

The repository changes author the world-generation pipeline and the removal of the old 01-01 floor. They do not fabricate a successful Unity Editor run. Generated TerrainData, prefabs, textures, NavMesh and Scene serialization are produced by the Unity Editor menu command and must be audited there. Final visual approval and Android performance approval remain explicit release gates.
