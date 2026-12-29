# RED BAY — Chapter 01 Master Map & Level-Design Blueprint v2

**Document role:** canonical spatial and mission-flow specification for the Chapter 01 Red Bay map.  
**Revision:** 2.0 — coastal-entry and landmark-alignment correction.  
**Status:** design-authoritative; selected source corrections are committed, but Unity generation, visual inspection, Play Mode traversal and device profiling remain unverified.  
**Related branch:** `world/red-bay-open-world-rebuild`

---

## 1. Design decision

Red Bay is the southern coastal sector of the quarantined island, inspired by the southern Caspian shoreline and Hyrcanian ecology. It is not a literal recreation of mainland Mazandaran and it is not a generic zombie arena.

Chapter 01 is a continuous, authored survival-thriller route:

**southern beach insertion → helicopter wreck → relay shack → fog forest → communications outpost → holding annex → river cave → near-bank extraction.**

The emotional progression is:

**disorientation → vulnerability → competence → suspicion → discovery → urgency → commitment.**

The player is sent to recover a relay data core. The physical evidence gradually shows that the stated mission is incomplete. General Crow's military quarantine and Dr. Marlowe's research programme are connected, but Chapter 01 must not reveal the entire conspiracy. Dr. Eldraski is a witness with incomplete evidence, not an omniscient exposition device. Echo Trace reconstructs damaged records and must preserve uncertainty.

The chapter remains exactly three missions:
- **01-01 — Shore Landing**
- **01-02 — Fog Forest**
- **01-03 — Forest Escape**

Do not add a fourth mandatory mission, convert the setting into a zombie outbreak, or make optional exploration mandatory.

## 2. Canonical scale, coordinates and orientation

### 2.1 Current playable terrain

The active Chapter 01 Terrain is **1,024 × 1,024 metres (1.048576 km²)**.

| Parameter | Canonical value |
|---|---:|
| Terrain size | 1,024 × 1,024 m |
| Terrain local X bounds | -512 to +512 m |
| Terrain local Z bounds | -60 to +964 m |
| Terrain object translation | (-512, -0.3, -60) m |
| Heightmap | 1,025 × 1,025 |
| Alphamap | 1,024 × 1,024 |
| Coordinate unit | metres |
| X axis | east / west |
| Z axis | north / south |
| North | +Z |
| South | -Z |
| East | +X |
| West | -X |

The old **1,600 × 1,600 m** figure is a future master-island expansion target only. It is not the dimensions of the current Chapter 01 Terrain and must not be mixed into current scene coordinates. Future districts may extend beyond this terrain after a separate world-streaming and coordinate-mapping design.

All current Chapter 01 world coordinates are local to the Red Bay world root. For mission 01-01, `Landing.json` coordinates remain unscaled and authoritative. Do not multiply them by the old 36 m corridor scale or by the 1 km Terrain dimensions.

### 2.2 Water and coast

The corrected playable insertion beach is on the **southern edge**. The western shoreline remains, forming a broad south-western coastal sector.

- Sea surface target: world Y = 1.75 m.
- Southern sea shelf: outside the south Terrain edge, aligned to the landing beach.
- Western sea shelf: outside the western Terrain edge, aligned to Fisherman's Cove and The Salt Wreck.
- The southern beach rises gently from the waterline toward the crash site.
- The main opening route must remain dry; the first playable equipment cluster must not be underwater.
- The western cove jetty must physically reach the water rather than stop on dry ground.

This corrects a major previous mismatch: the old builder placed water only along the west edge while the player and the opening mission objectives were at X≈0. The player therefore began hundreds of metres inland despite the mission being called Shore Landing. The new south-coast shelf puts the entry point on a real shoreline without changing stable mission IDs or objective coordinates.

### 2.3 Spatial logic

- The coast occupies the south and west.
- The southern landing opens north into the first service route.
- Fisherman's Cove sits on the western shore.
- The central and north-central land rises into wet Hyrcanian broadleaf forest.
- The river drains from higher northern terrain toward the south-east.
- The eastern and north-eastern ridges hold the watchtower, radar station and later strategic routes.
- The north and east edges represent continuation into the island, not an artificial island boundary.

Roads follow usable gradients. Buildings sit on stable pads. Water follows low ground. The river does not cross ridges. The player should be guided by landform, vegetation breaks, power cables, antenna silhouettes, sound and civilian/military signage—not by floating waypoint markers alone.

### 2.4 Top-down reading schematic (not to scale)

```text
                                  NORTH  +Z
     WEST  -X                                                   EAST  +X
  ┌────────────────────────────────────────────────────────────────────┐
  │  Forest Ranger Shelter (-190,560)       River / Flooded Valley     │
  │                                                Crossing (90,455)    │
  │                                      Pump House (160,510)           │
  │                                                                      │
  │  Fisherman's Cove (-350,150)       Hyrcanian Forest                 │
  │  [west-coast detour]               [outpost / jammer / annex]        │
  │                                     Outpost (-10,130)                │
  │                                     Relay (3,73)                     │
  │                                                                      │
  │  Salt Wreck (-430,-15)             SOUTH BEACH / SPAWN (0,0)         │
  │  WEST SEA                          Wreck (-5,12) → NORTH              │
  └────────────────────────────────────────────────────────────────────┘
                         SOUTHERN SEA  -Z

  North ridge continuation: Watchtower (285,670) → Radar Station (365,825)
  Chapter 01 objective spine: (0,0) → (3,73) → (-10,130) → (0,224) → (-4,278)
```

This sketch communicates adjacency and route intent only; use the machine-readable map layout for exact coordinates and terrain bounds.

## 3. Player entry and first ten minutes

### 3.1 Entry point

**Initial runtime spawn:** (0, 0, 0), authored in `QuietLanding.cs` as `new Vector3(0,.02f,0)`. A saved resume position may subsequently restore its own persisted transform.  
**Helicopter wreck centre:** approximately (-5.3, 12), retained from the existing prop data.  
**First playable heading:** north, toward the relay and tree line.  
**Water is behind the player to the south; the forested interior is ahead.**

The runtime spawn source is verified in `Assets/Scripts/Story/QuietLanding.cs`; the actual ground contact, camera framing and waterline relationship still require Unity Editor generation and Play Mode inspection.

Opening composition:
- wet pebble/sand underfoot, shallow receding water and storm debris behind;
- broken helicopter fuselage and rotor debris provide immediate cover and orientation;
- the relay mast is a distant vertical landmark to the north;
- the tree line is visible but not an opaque wall;
- a weak warning beacon and a cut-off radio transmission imply a controlled perimeter;
- the western coast and fishing settlement can be glimpsed through rain/fog, not fully explained.

Do not attack the player immediately. The opening minute is for camera, movement, standing, orientation and the first equipment interaction.

### 3.2 Existing objective coordinates — preserve IDs

| Order | Stable objective ID | X, Z (m) | Player-facing purpose |
|---:|---|---:|---|
| 1 | `shore.radio` | (0, 7) | Recover damaged field radio |
| 2 | `shore.medkit` | (5, 17) | Find trauma kit |
| 3 | `shore.cache` | (-1, 30) | Collect weapon cache |
| 4 | `shore.reach_relay` | (3, 73) | Reach injured airman at relay |
| 5 | `forest.map` | (-9, 91) | Collect forest route map |
| 6 | `forest.patrol` | (6, 117) | Observe/intercept patrol information |
| 7 | `forest.disruptor` | (-6, 147) | Disable communications jammer |
| 8 | `forest.free_eldraski` | (8, 164) | Free Dr. Eldraski |
| 9 | `forest.trace` | (2, 176) | Reconstruct erased transmission |
| 10 | `escape.smoke` | (-5, 196) | Deploy smoke at river path |
| 11 | `escape.cave` | (0, 224) | Navigate river cave |
| 12 | `escape.scout` | (7, 247) | Disable scout beacon |
| 13 | `escape.extract` | (-4, 278) | Signal extraction on near bank |

The existing objective IDs, coordinates, mission IDs, campaign choice IDs and save-facing identifiers are compatibility constraints. This map revision does not rename them.

### 3.3 01-01 — Shore Landing (20–30 minutes)

1. Ajax wakes beside the wreck. Camera and movement are introduced without a forced firefight.
2. Radio, trauma kit and weapon cache form a compact equipment triangle around the wreck.
3. Two existing sentry patrols secure the inland service route. They are observable and avoidable; the player can use wreckage, low shoreline cover or the tree line.
4. The relay shack is the first safe-ish landmark. The injured airman gives a short, incomplete warning.
5. Echo Trace 01 — **Shore Interference** — reveals that the official timeline/channel has been altered. It does not prove who altered it.
6. The player enters the forest with basic equipment and a reason to distrust the briefing.

**Correction:** the Relay Service Hut is now authored at (3, 73), aligned to `shore.reach_relay`. The former placement at (-35, 95) was roughly 44 m away from the authored objective and made the “reach the relay” target spatially ambiguous.

### 3.4 01-02 — Fog Forest (30–40 minutes)

1. The forest map at (-9, 91) gives a diegetic route sketch and marks restricted infrastructure.
2. At (6, 117), the player observes the patrol before committing. A clear overlook and partial canopy occlusion let the player read the patrol loop.
3. The communications outpost is centred near (-10, 130). It is a former weather/communications facility adapted for military containment.
4. The jammer at (-6, 147) is on the north perimeter/service yard, not a huge science-fiction device.
5. Dr. Eldraski is held in a **detached secure holding annex** near (8, 164), connected to the outpost by a fenced utility yard. This corrects the old narrative wording that placed him inside the main building even though his authored objective coordinate is outside its footprint.
6. Echo Trace 02 at (2, 176) compares a damaged transmission with a physical log. The player chooses whether to retain the raw file or surrender it under command instruction. The choice is not timed.
7. Disabling the jammer creates a detectable event. The purge begins in readable stages: acknowledgement, distant engines/rotors, warning light, loudspeaker/radio notice, then a survivable route threat.

The outpost should have at least two feasible approaches:
- the direct service entrance: faster and more exposed;
- a western drainage/forest flank: slower, concealed and less certain;
- an eastern utility route: more exposed, with generator noise that can mask or reveal movement depending on player behaviour.

The player must be able to disengage after detection. The compound is not a mandatory room-by-room combat gauntlet.

### 3.5 01-03 — Forest Escape (15–25 minutes)

1. Ajax and Eldraski leave the compound toward the river valley.
2. Smoke blocks sightlines for a limited duration; it does not erase sound or make Ajax invulnerable.
3. The cave entrance at (0, 224) is a compact erosion passage, locally reinforced by old service work. The main route is readable, with one optional alcove and a clear exit cue.
4. The scout beacon at (7, 247) maintains an enemy location fix. Disabling it creates a brief but understandable opportunity to move.
5. Extraction at (-4, 278) is on the near bank, immediately south of the river channel. The player signals from a visible, defensible patch of ground.
6. The river crossing landmark at (90, 455) is a separate strategic landmark for the wider map; it is **not** the Chapter 01 extraction point.

The chapter ends with Ajax and Eldraski escaping the immediate cleanup perimeter. The radar ridge and restricted zone are visible from the extraction ascent, foreshadowing Chapter 02 without exposing the entire island.

## 4. World regions and landmarks

| Region / POI | Approx. anchor (X, Z) | Purpose | Chapter 01 access |
|---|---:|---|---|
| South Landing Beach | (0, 0) | Player entry and helicopter crash | Primary |
| Relay Service Hut | (3, 73) | Injured airman, first radio clue | Primary |
| Communications Outpost | (-10, 130) | Patrol, jammer, containment records | Primary |
| Secure Holding Annex | (8, 164) | Dr. Eldraski rescue | Primary |
| River Cave | (0, 224) | Escape passage | Primary; hero geometry missing |
| Near-bank Extraction | (-4, 278) | Extraction signal | Primary |
| Fisherman's Cove | (-350, 150) | Civilian life, fishing ledger, optional supplies | Optional |
| The Salt Wreck | (-430, -15) | Grounded cargo vessel and later cargo evidence | Visible/optional approach |
| Field Clinic | (-48, 260) | Optional medical/evidence interior | Optional |
| Quarantine Checkpoint | (42, 310) | Evacuation and perimeter history | Foreshadowed/optional |
| Flooded River Crossing | (90, 455) | Broken bridge and future traversal decision | Later/optional |
| Water Pump House | (160, 510) | Flood control and industrial evidence | Later |
| Forest Ranger Shelter | (-190, 560) | Optional human records and route cache | Later/optional |
| Ridge Watchtower | (285, 670) | Long sightline and surveillance clue | Visible/foreshadowed |
| Black Pine Radar Station | (365, 825) | Strategic communications ridge | Foreshadowed |
| Maintenance Warehouse | (405, 850) | Industrial logistics | Later |
| Dead Zone | north-east continuation | Restricted research complex | Restricted/foreshadowed |

### Landmark authenticity

The current builder's radar station, watchtower, bridge and ship subassemblies are procedural blockout geometry. They are not final hero assets. The cave entrance has no dedicated production geometry in the current builder and is a **Missing** critical landmark until a complete entrance, interior passage, collision, lighting and exit are authored. Do not mark these as Production Ready from their names or presence in code.

## 5. Player freedom and route topology

Freedom means meaningful tactical choice, not a featureless 1 km field. Every route must rejoin at an understandable landmark or choke point. Optional routes never gate the mandatory story.

### Route A — Main service route
- Fastest and easiest to read.
- Uses the southern landing track, relay approach, outpost service entrance and river-cave path.
- More exposed to sentries and compound sightlines.
- Best for players who prioritize mission tempo.

### Route B — Western shoreline / Fisherman's Cove
- Branches west from the forest-map area toward (-350, 150).
- Longer, with lower exposure to the outpost's direct sightlines.
- Contains the fishing ledger, evacuation evidence and modest survival supplies.
- Connects back toward the northern forest route; it must not become a dead-end collectible pocket.

### Route C — Western forest flank
- Uses drainage cuts, roots, rock shelves and dense broadleaf cover to approach the outpost's west side.
- Slower and harder to navigate.
- Offers concealment but shorter sightlines and more sound-sensitive wet ground.
- Rejoins near the outpost's north utility yard.

### Route D — Eastern utility flank
- Follows cable trays, generator service ground and the edge of a wet clearing.
- Shorter than the western flank but more exposed.
- Generator noise can mask footsteps while increasing the chance that the player misses patrol audio.
- Rejoins near the jammer/holding annex.

### Route E — River escape
- The cave is the main pressure route.
- A near-bank service path remains available as a recovery route if the player deploys smoke poorly.
- The river itself is a barrier, not a shallow walkable plane.
- The extraction signal point must remain clear of patrol spawn/route overlap.

Do not create invisible walls across visually traversable ground. Use steep slope, deep water, dense impassable vegetation, secured fencing or a clearly communicated boundary. Any blocked route needs a diegetic reason and a readable alternative.

## 6. Encounter topology and fairness

The ten patrol definitions in `Assets/Resources/Landing.json` remain authoritative. Do not duplicate or silently relocate them during the map pass.

| Patrol IDs | Approx. route | Role |
|---|---|---|
| `beach.a`, `beach.b` | z≈43–64 | First readable human threat; awareness/cover tutorial |
| `ridge.a` | z≈102–107 | Forest approach observation |
| `station.a`, `station.b`, `station.c` | z≈131–161 | Outpost perimeter, including one heavier guard |
| `river.a`, `river.b`, `river.c`, `river.d` | z≈203–272 | Escape search and scout pressure |

Encounter requirements:
- first patrol can be observed before it detects Ajax;
- cover has real collision and readable height;
- stealth and combat are both viable;
- no unavoidable damage without warning;
- enemy memory uses last-known position and evidence, never hidden live player coordinates;
- sound propagation and foliage occlusion are consistent;
- patrols do not spawn inside the player's objective interaction radius;
- escape patrols leave a recovery route and do not form an unbroken firing line.

## 7. Terrain, hydrology and biome rules

### Coast and landing
- Wet sand/pebble transition at the south edge; darker saturated material near water.
- Salt-stained timber, washed-up branches, rope, broken floats and rotor debris.
- Shoreline should be irregular, with shallow drainage and small debris fans.
- Do not place tree trunks, rocks or collision props in the player spawn/equipment clearance.

### Hyrcanian forest
- Broadleaf identity: Persian ironwood, hornbeam and alder.
- No generic conifer plantation and no uniform wall of trees.
- Use canopy, midstory, ferns, roots, leaf litter, fallen limbs and occasional wet clearings.
- Density is masked by slope, soil moisture, route clearance and river proximity.
- Tree variation must be silhouette-driven, not merely random scale changes.

### River and ridge
- River follows the low valley from north toward the south-east.
- Shallow shelves, deeper channel, silt bars, rounded stones, undercut banks and exposed roots.
- Bridge deck and approach ramps align with the river at (90, 455).
- Ridge paths respect gradient and use switchbacks where a direct line would be too steep.
- Cave passage is compact, navigable and not a maze.

### Environmental timeline
The same location should communicate four layers: civilian life, emergency evacuation/quarantine, military occupation and covert research. Use believable object placement and condition states rather than random clutter. Evidence must have provenance and can be incomplete or contradictory.

## 8. Audio and atmosphere

- **Beach:** surf, wind, rigging tension, hull creaks, distant gulls and a damaged radio.
- **Relay:** transformer hum, intermittent relay clicks, generator vibration and clipped radio traffic.
- **Forest:** canopy wind, wet leaf movement, insects, sparse birds, trickling water and branch creaks.
- **Outpost:** generator low-frequency bed, cable vibration, electrical buzz, warning beacon and spatial radio.
- **Cave:** close water, drips, wet footfalls and restrained low-frequency reflections.
- **River:** broad moving-water bed, near-bank splashes, valley wind and distant metal resonance.

Every ambience layer needs a controlled fade-in, steady-state level, fade-out, spatial attenuation and non-obvious loop seam. Silence is intentional. Music should enter only at the crash, first contradiction, purge escalation and extraction.

## 9. Implementation and acceptance gates

### Corrections committed in this revision
- Added a southern Caspian water shelf aligned to the Chapter 01 landing edge.
- Added a southern beach height/material blend.
- Raised the opening route baseline above the sea plane to prevent the first playable area from being submerged.
- Moved the Relay Service Hut to the existing `shore.reach_relay` objective anchor.
- Extended the western cove jetty to reach the water.
- Added a direct west-coast trail connection from the forest route to Fisherman's Cove.
- Disabled the obsolete 360 × 420 m terrain menu item so it cannot accidentally create a second, undersized Red Bay Terrain.
- Added regression assertions for the coast, relay alignment and cove connection.

### Still required before calling the map production-ready
1. Verify the actual player spawn transform against (0, 0) in the Unity scene/runtime.
2. Generate the Terrain and inspect the south/west waterline, beach slope and shoreline mesh intersections.
3. Inspect the relay hut door, interior floor and interaction radius at (3, 73).
4. Build the secure holding annex at (8, 164) and validate its connection to the outpost yard.
5. Author the River Cave hero entrance and complete traversable interior.
6. Replace procedural blockout landmark geometry with bespoke hero/mid-tier assets.
7. Verify all route branches with player capsule, camera collision, patrol navigation and sightline tests.
8. Verify the full-world NavMesh connects terrain, building floors, bridge surfaces and cave floor without gaps or stacked islands.
9. Capture orthographic map, player-eye screenshots and route walkthrough evidence.
10. Profile terrain, foliage, water, rain, shadows, memory and draw calls on minimum and mid-tier Android devices.

### Status vocabulary

- **Production Ready:** source, geometry, material, UV, collision, LOD, navigation and visual acceptance verified.
- **Needs Upgrade:** exists but has known quality or integration gaps.
- **Missing:** required content is absent.
- **Unverified:** evidence is insufficient to make a reliable claim.

A code builder or concept sheet alone is not proof of a finished asset. No Unity Editor run, Play Mode traversal, visual review or Android profiling is claimed by this document.

## 10. Source-of-truth files

- Mission IDs, objective IDs, patrol routes and mission choices: `Assets/Resources/Landing.json`.
- Current Terrain dimensions, origin, coast, heightfield and landmarks: `Assets/Editor/RedBayOpenWorldBuilder.cs`.
- Runtime local-coordinate handling: `Assets/Scripts/World/LandingIsland.cs`.
- Chapter story and character canon: `Documentation/RED_BAY_CHAPTER01_WORLD_DESIGN.md`.
- Asset quality and release contract: `Documentation/AAA_GAME_VISION_AND_QUALITY_BAR.md`.
- Machine-readable spatial mirror: `Documentation/Production/RED_BAY_CHAPTER01_MAP_LAYOUT_V2.json`.

If these sources disagree, preserve stable mission/runtime identifiers and resolve the disagreement through an explicit coordinate migration—not a silent scale or offset.

---

## 12. Map diversity implementation update — 28 December 2026

**Implementation state:** editor-builder changes authored on a feature branch; Unity generation, scene traversal, visual inspection and device performance remain unverified.

### Two outpost approaches

The optional approaches already defined in the map layout are now authored by the 1 km world builder:

- **Route C — Western Forest Flank:** `(-30,105) → (-52,130) → (-45,158) → (-18,180)`. A 2.2 m wet-footpath ribbon, drainage cues and a weathered survey marker support the slower, more concealed approach.
- **Route D — Eastern Utility Flank:** `(18,105) → (38,126) → (42,153) → (22,178)`. A 3.2 m utility-gravel ribbon, service cabinet, two poles and cable communicate the faster but more exposed route.

Both routes are built from three terrain-sampled mesh segments with MeshColliders. Their tree and environmental-dressing samplers reserve explicit centerline clearance, so generated vegetation and debris are less likely to seal the approaches. The route fixtures remain optional; they do not add mandatory objectives.

### Hero landmarks in the continuous world

The open-world builder now preflights and installs the existing authored Chapter 01 source prefabs under `RED BAY | 1 km Open World/Red Bay | Chapter 01 Hero Assets`:

| Landmark | Canonical anchor |
|---|---:|
| Eldraski holding annex | (8,164) |
| Echo Trace recorder | (2,176) |
| River cave mouth | (0,224) |

The annex's NavMesh input includes explicit floor/threshold/cage walkable surfaces and wall/cage obstacle proxies. The cave's source meshes and measured side-pier/overhead-spandrel volumes are registered as non-walkable NavMesh inputs without adding a solid envelope collider over its opening. The authored portal-clearance target is 6.4 m wide × 4.1 m high. The annex's barred window is explicitly sealed in its AI navigation proxy. These are authored inputs to the upcoming bake, not proof that the final agent polygons or collision traversal already pass.

### Canon and acceptance gates

The objective coordinates, stable identifiers, 3-mission structure, narrative progression and candidate Route Graph runtime-disabled state are unchanged. The separate legacy hero-instance container is removed only when its exact generated-prefab ownership can be established; other scene content is preserved.

Before approval, run the map builder in Unity 6000.7.1f1, inspect the generated prefab/terrain alignment, bake and inspect NavMesh connectivity, traverse both flanks, open the annex/cage and cross the cave in both directions, run all Chapter 01 objectives/save flows in Play Mode, then profile the Android target. The repository-side report and static contract tests are in `Documentation/Reports/RED_BAY_MAP_DIVERSITY_SLICE_2026-12-28.md` and `Tools/tests/test_red_bay_map_expansion.py`.
