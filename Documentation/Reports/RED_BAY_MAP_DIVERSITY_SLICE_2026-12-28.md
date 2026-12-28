# Red Bay — Map Diversity and Hero-Landmark Integration

**Date:** 2026-12-28  
**Branch:** `world/red-bay-map-diversity-slice-2026-12-28`  
**Scope:** Chapter 01 open-world builder, optional outpost approaches, existing source-model hero landmarks.  
**Status:** Source implementation and repository-side contracts authored; Unity import, scene generation, navigation bake and runtime QA remain pending.

## Design intent

Red Bay remains the quarantined southern Caspian sector. The chapter still follows the canonical chain: southern beach insertion → relay → fog forest → communications outpost → Eldraski holding annex → Echo Trace → river cave → near-bank extraction. The changes increase tactical and environmental variety without adding a mandatory mission, changing the three mission IDs, changing objective IDs, or moving any canonical objective.

## 1. Two playable outpost approaches

### Route C — Western Forest Flank

The existing design-authoritative centerline is now represented by three terrain-sampled mesh segments with MeshColliders:

`(-30,105) → (-52,130) → (-45,158) → (-18,180)`

The path uses a **2.2 m** nominal ribbon width and a **6.0 m** centerline clearance radius for the tree sampler. The 500-point environmental dressing sampler uses a 5.2 m centerline exclusion to preserve a little more natural debris close to the track while preventing large dressing from occupying the path. Its surface material is a wet Hyrcanian footpath. The route gains a weathered ranger survey marker and a washed drainage headwall/culvert as environmental navigation cues.

Piecewise Euclidean centerline length:

`L_C = Σ ||p(i+1) − p(i)|| = 96.9915 m`

### Route D — Eastern Utility Flank

The design-authoritative centerline is similarly built as three collision-backed terrain ribbons:

`(18,105) → (38,126) → (42,153) → (22,178)`

The track uses a **3.2 m** width and a **7.0 m** tree-sampler clearance radius; the detail sampler clears 6.0 m from the centerline. The exposed utility-gravel treatment is intentionally broader than Route C:

`w_D / w_C = 3.2 / 2.2 ≈ 1.455`

Centerline length:

`L_D ≈ 88.3103 m`

Route D is approximately **8.68 m (8.95%) shorter** than Route C. Its visual language includes a weatherproof generator-service cabinet, two utility poles and a connecting cable. These props are visual-only and are offset from the path centerline so they do not consume its nominal traversal width.

### Sampling and collision contract

Each polyline segment is sampled at approximately 1.15 m intervals, clamped to 24–96 samples. Each ribbon samples the existing Terrain heightmap, is built as a static mesh and receives a MeshCollider. Both the 2,800-tree placement pass and deterministic 500-point detail pass reject points around the new route corridors. This is a geometric authoring contract, not evidence that the route has already passed player traversal in Unity.

## 2. Chapter 01 hero landmarks connected to the 1 km world builder

The existing authored OBJ assets are now preflighted before the open-world builder removes/replaces the previous generated world. Missing imported model assets or prefabs are imported/built, then structurally checked before destructive world rebuild begins.

| Asset | Canonical anchor (X,Z) | Runtime/source integration |
|---|---:|---|
| Holding Annex | (8,164) | OBJ-derived prefab, mesh collision, authored walkable floor/threshold/cage NavMesh sources and wall/window/roof/fence obstruction proxies |
| River Cave Mouth | (0,224) | Open-arch OBJ-derived prefab, mesh collision without an envelope collider; LOD0 rock surfaces and bounded side-pier/overhead-spandrel NavMesh volumes preserve a 6.4 m × 4.1 m portal target |
| Echo Trace Recorder | (2,176) | OBJ-derived prefab with interaction-scale BoxCollider and LOD bands |

The annex's source OBJ bounds were inspected before preparing navigation proxies. Its attached detention cage projects toward **negative Z** (source bounds approximately X −8.1…+8.1 m and Z −7.37…+5.1 m); the proxy layout follows that measured orientation rather than assuming it projects along +X. The cave source is an open arch with an approximately 6.4 m × 4.1 m nominal clear portal. The NavMesh inputs include bounded side-pier and overhead-spandrel volumes, while the actual collision and navigation still require in-Editor clearance testing.

The new installer places the three prefab instances under `RED BAY | 1 km Open World/Red Bay | Chapter 01 Hero Assets`. A separate legacy scene-only container is deleted only if it contains exactly the three corresponding generated prefab instances; unknown or user-extended content is preserved.

## 3. Navigation and compatibility

- Terrain under the annex/cage footprint is excluded from the terrain NavMesh source; explicit box sources describe the annex floor/threshold/cage floor and non-walkable wall/window/roof/fence volumes.
- Cave LOD0 mesh sources plus bounded left/right side-pier and overhead-spandrel volumes are registered as non-walkable NavMesh inputs. The proxy preserves the 6.4 m × 4.1 m nominal portal, but cave floor continuity and entrance clearance still need Editor verification.
- The two optional routes are visual/collision geometry; the work does **not** enable route-graph fixtures or claim a verified graph-to-NavMesh path.
- All existing objective IDs and coordinates remain unchanged. The three Chapter 01 missions remain unchanged.
- The candidate Route Graphs remain `runtimeEnabled=false` and edges remain `validationState=unverified`.

## 4. Validation evidence and release gates

Repository-side checks are added in `Tools/tests/test_red_bay_map_expansion.py`. They verify route coordinates against the canonical JSON and builder, compute centerline lengths, check corridor widths and vegetation clearances, confirm hero-source availability and builder preflight ordering, preserve objective IDs/coordinates, and ensure the route graphs remain disabled.

**Not run in this environment:** Unity 6000.7.1f1 import/compilation; generated prefab material/collider review; full-world terrain/NavMesh generation; ground contact; player traversal; mission objective/Save compatibility in Play Mode; Android CPU/GPU/memory profiling. Do not mark the map slice production-ready until these gates pass.

## Acceptance targets for the Unity run

1. The world rebuild creates exactly one active copy of each hero landmark under the open-world root; no duplicate legacy instance remains.
2. The annex main door and cage gate remain traversable; the cage and annex wall collision do not seal the doorway or overlap the mission interaction.
3. The cave is traversable through the arch in both directions, with no collision/navmesh cap across the opening.
4. Route C remains a distinct narrow, concealed/wet approach and Route D a wider, exposed/service approach; no tree or dressing instance blocks the clear walking surface.
5. The 3 mission scenes, save IDs, player spawn and all 13 canonical Chapter 01 objectives continue to resolve at their original coordinates.
6. Structural audit, Play Mode, visual review and target-device performance QA pass before promoting the branch to `main`.
