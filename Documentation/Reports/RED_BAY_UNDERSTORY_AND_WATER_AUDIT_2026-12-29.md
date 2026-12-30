# Red Bay — terrain coverage and water-boundary audit

**Date:** 2026-12-29  
**Repository baseline:** `main` at `1d130c69ae8b5e5702245a2279ca1761290d2276`  
**Unity target:** 6000.7.1f1 / URP 17.7  
**3D authoring project:** [DEAD-EARTH | Red Bay Chapter 01 | Full World Blockout](https://higgsfield.ai/3d-jutsu/94a3ee55-0eb8-4e21-bf5c-3daa83dce2c4)

## Executive result

The repository audit found an actual forest-floor density defect: both grass and fern detail layers were multiplied by a narrow river-distance mask. Since that mask reaches zero 22 m from the river centerline, most of the intended Hyrcanian forest floor received neither grass nor fern detail. The patch replaces that coupling with three separate ecological layers and adds a measurable Editor audit.

The 3D authoring scene also contained a confirmed water-transform error. The western Caspian mesh was already modeled at 260 × 1,024 m locally, but its object scale multiplied those dimensions a second time. The southern shelf was scaled to only 60% of its intended north/south extent. Both surfaces were normalized and their shared boundary was numerically checked.

This report does not claim that Unity has executed the Terrain builder, that a generated Scene has been visually signed off, or that Android performance has been measured.

## Findings from the inspected source and scene

### Forest-floor vegetation defect

Before the patch, `AddTerrainDetails` used:

- forest X mask: approximately -55 to +465 m;
- low-slope mask: fades out between 26° and 42°;
- river mask: `1 - SmoothStep(8, 22, abs(x - RiverCenterX(z)))`;
- grass and fern counts were both multiplied by that river mask.

Consequently, a forest-floor point more than 22 m from the river centerline received zero grass and zero fern, irrespective of forest biome membership. The 512 × 512 density grid represents 2 m × 2 m terrain cells, so the defect affected the majority of eligible forest-floor cells, not merely a few visual gaps.

### Water transform defect

The 3D Jutsu scene was queried at revision 62. The measured local vertex bounds and object scales established:

| Surface | Local mesh footprint | Old object scale | Old world footprint |
|---|---:|---:|---:|
| Western Caspian shelf | 260 × 1,024 m | (260, 1,024, 0.28) | 67,600 × 1,048,576 m |
| Southern Caspian shelf | 1,400 × 180 m | (1, 0.6, 0.28) | 1,400 × 108 m |

The western surface's extreme bounds were a real transform multiplication error, not a terrain-boundary interpretation. The southern shelf stopped 36 m short of the southern terrain edge, leaving an unintended dry gap.

## Implemented corrections

### 1. Ecology-driven terrain detail

`Assets/Editor/RedBayOpenWorldBuilder.cs` now builds three GPU-instanced billboard layers on the existing 512 × 512 detail grid:

1. **Grass:** broad forest-floor coverage, driven by the Hyrcanian X/Z biome mask, macro-patch noise, slope and route clearance. River proximity slightly reduces grass but does not gate it.
2. **Fern:** lower background density on forest soil, smoothly increased by riparian moisture. Fern height was raised to a more legible ground-cover range.
3. **Reed:** a dedicated narrow river-bank band, beginning outside the channel and fading toward the outer floodplain. The active channel remains clear.

All three layers use the same authored route and slope masks. Reeds are not placed on the river centerline. The density remains bounded (maximum per-cell values are small integers), uses deterministic noise inputs, and keeps the existing 78 m draw distance and instanced billboard rendering.

The generated reed alpha silhouette is authored as a compact 64 × 128 RGBA texture and imported through the existing texture-import configuration. No external runtime dependency was introduced.

### 2. Density acceptance gate

`Assets/Editor/RedBayOpenWorldAudit.cs` now:

- requires three detail prototypes (grass, fern and reed);
- reads the generated detail layers;
- samples every fourth density cell in the high-confidence forest biome;
- excludes slopes at or above 26° from the eligible sample set;
- measures grass coverage over eligible low-slope forest-floor samples;
- requires at least 55% sampled coverage; and
- requires a non-empty riparian reed layer.

The audit records total grass, fern and reed instance counts in its generated report. This turns the earlier qualitative “there are enough detail prototypes” check into a measurable spatial-coverage test.

### 3. 3D authoring water correction

The live 3D authoring project was updated from revision 62 to **revision 63** using one guarded scene mutation:

- Western shelf scale normalized to `(1, 1, 0.28)`: world footprint is now 260 × 1,024 m, bounds X [-650, -390], northing [-60, 964].
- Southern shelf scale set to `(1300/1400, 1, 0.28)`: world footprint is now 1,300 × 180 m, bounds X [-650, 650], northing [-240, -60].
- Shared south/west shelf boundary gap: **0.0 m**.
- Water-surface height difference at the shared boundary: approximately **0.00039 m**.

The scene edit retained both source meshes and their material assignments. Only the incorrect object scales were normalized.

## 3D authoring scene — material and foliage measurements

The live 3D Jutsu authoring project was queried again after the water correction (revision 63):

- **123 materials** in the project; 116 use Principled BSDF and 7 are volume materials.
- **24 materials** reference image textures; those references resolve to three unique **768 × 768** atlas images: base colour (BC), packed ORM and normal.
- **105 materials** also contain procedural texture nodes (Noise, colour ramps, vector operations and bump/normal processing). Therefore, the other materials must not be labelled “untextured”: much of their surface response is procedurally generated.
- **18 materials** have neither image-texture nor procedural-texture nodes; this set includes the seven fog/volume materials and small utility/legacy materials. They are not 18 missing hero-material texture sets.
- The authoring scene contains **1,238 tree mesh objects** and **380 fern mesh objects**. Their object centres occupy **258 / 441** 50 m × 50 m audit cells (**58.5%** combined occupancy). This is an instance-centre distribution metric only: it is not a pixel-based vegetation coverage estimate and does not include the four large procedural canopy-fill meshes, fallen-log/root systems, all trail dressing or Terrain Detail layers.
- The authoring project is a large editable source scene (about **153.9 MB** Blend and **104.8 MB** current GLB export). It is not the final Android runtime package.

The earlier 50 m tree/fern-centre table above was a coarse first pass and is superseded by a second, more conservative audit of the live revision-64 scene. The revised pass uses 25 m × 25 m cells, separately records object bounding-box intersection and object-centre occupancy, and excludes terrain/water/route/system geometry. It still measures authoring-object distribution, not rasterized ground coverage or what the player camera actually sees.

| Canonical region | Area | BBox-intersection cell occupancy | Object-centre cell occupancy | Object centres / km² |
|---|---:|---:|---:|---:|
| Fog Forest | 64,000 m² | 100% | 97.66% | 18,750 |
| Fisherman's Cove | 30,000 m² | 100% | 97.92% | 12,433 |
| River Escape | 19,800 m² | 100% | 98.74% | 18,636 |
| Flooded Valley | 65,600 m² | 100% | 64.79% | 4,436 |
| North Ridge | 75,000 m² | 100% | 80.00% | 4,200 |
| South Landing | 27,000 m² | 44.44% | 25.46% | 5,444 |

The density coefficient of variation across 25 m cells is 1.394 in Fog Forest, 2.338 in Fisherman's Cove, 0.901 in River Escape, 1.618 in Flooded Valley, 1.637 in North Ridge, and 3.629 on South Landing. High variation is not automatically a defect: the beach, river margins, crossing approaches and ridgeline need readable negative space. The result argues against indiscriminately placing trees or props into every empty-looking cell. Flooded Valley is the one broad region where further low-profile wetland detail is more appropriate than additional canopy or hero props; a separate constrained sedge proposal is tracked in PR #157. The 25 m grid ratios must not be described as pixel, terrain-surface or visible-coverage percentages.

Four separately authored canopy-fill meshes add roughly **218,364 vertices / 131,280 faces** across the Fog Forest, North Valley, North Ridge and Fisherman's Cove. They occupy large spatial extents, supplementing the discrete tree-instance centres.

A refreshed revision-64 inventory counted **3,115 visible mesh objects**, of which **47 have no UV layer** and **27 have no material slots**. The no-UV/no-material sets are dominated by collision proxies, trigger/route utility geometry, terrain/water surfaces and procedural ribbons. These exclusions should be validated by role rather than treated as automatic art defects. This corrects the earlier narrower 3,062-object query; neither count validates UV packing, texel density, tangents, or material appearance.

This measurement gives a more precise material diagnosis: the source scene already has substantial procedural surface work, but its reusable image-texture set is only three 768 px atlases. Close camera-facing hero surfaces need a separate 1K–2K material/UV review (or detail decals and trim-sheet strategy); a blanket resolution increase across all terrain and foliage would be unjustified without Android memory and GPU measurements. The Unity world builder separately specifies five 512 px TerrainLayer sets and ten shared 1K building-surface families (after the 2026-12-29 coastal/river PBR source-code expansion; the three new texture sets still require Unity Editor generation and review); those Unity-generated assets are not proof that the 3D authoring project's 768 px atlases have already been replaced or imported into the runtime.

## Current asset-quality inventory and remaining gaps

The source inventory currently declares:

- 5 terrain surface layers, each with diffuse, normal and linear mask maps at a 512 px tile baseline;
- 7 shared architecture surface families with generated 1K PBR map sets;
- 8 story-building prefabs with detailed LOD0 and simplified LOD1 silhouettes;
- 12 reusable LOD prop families with 28 authored placements;
- a 500-placement sector-combined environmental dressing pass;
- 2,800 target Terrain tree instances across 3 broadleaf prototypes;
- 3 instanced terrain-detail species currently on main (grass / fern / reed); a fourth, low floodplain-sedge layer is proposed separately in draft PR #157 and has not been merged or generated by Unity.

The 500-point dressing pass is a sparse story/environment-prop layer, not a substitute for biome vegetation. Its geometry is deliberately lightweight and some instances are built from primitive base meshes. It remains a quality gap for close-up hero views: the visible wreck, cove, outpost, annex, crossing, cave and ridge still require per-shot review for final bespoke asset fidelity, UV quality, wear/decal detail and contact.

Terrain diffuse/normal/mask maps remain 512 px per tile as the current mobile baseline; the shared building surfaces are 1K. Any increase to terrain texture resolution or tree count must be justified by measured Android memory, texture residency, overdraw and GPU time rather than applied as an unmeasured global multiplier.

## Files changed in the implementation branch

- `Assets/Editor/RedBayOpenWorldBuilder.cs` — on main, ecological grass/fern/reed density generation (PR #148); draft PR #157 proposes the fourth floodplain-sedge layer.
- `Assets/Editor/RedBayOpenWorldAudit.cs` — on main, measurable forest-floor coverage and riparian reed checks; draft PR #157 extends this with an outer-bank wetland coverage gate.
- `scripts/tests/test_red_bay_world_builder.py` — source-contract and spatial sampling regression cases; draft PR #157 adds sedge-envelope and clearance contracts.
- `Documentation/RED_BAY_OPEN_WORLD.md` — integration and acceptance contract.
- `Documentation/RED_BAY_WORLD_PRODUCTION_SPEC.md` — ecology masks and density policy.
- This report.

## Review-camera frustum correction and visual inspection

A first 480 × 270 diagnostic render revealed that the existing orthographic world camera used a 1,000 m far clip while the terrain's farthest corner was about 2,251 m from the camera. The render therefore clipped the north/east/west portions of the 1 km terrain and made the map appear incomplete. This was a review-camera error, not a missing terrain mesh.

The scene was updated to revision **64**:

| Camera | Near clip | Far clip | Farthest terrain-corner distance | Far-clip margin |
|---|---:|---:|---:|---:|
| World overview | 0.5 m | 2,600 m | 2,250.8 m | 1.155× |
| Top-down layout | 0.5 m | 1,700 m | 1,508.2 m | 1.127× |
| Story corridor | 0.5 m | 1,500 m | 1,309.2 m | 1.145× |

The map review output was restored to a 4:3 1,280 × 960 working resolution. The final low-resolution overview render after this correction shows the full 1 km terrain extent, western water shelf and southern Caspian shelf inside the frame. This corrects the review framing; it is not a substitute for in-game camera screenshots at player height.

A full 640 × 480 overview render attempt and the two earlier full hero-camera renders exceeded the 3D worker's 300-second operation limit. A separate 360 × 270 cave-hero preview was successfully rendered and published as an artifact, but its signed download could not be retrieved for image inspection in this audit session; therefore no cave hero-camera visual sign-off is claimed. The previously corrected low-resolution world-overview render remains the only overview framing evidence; it showed the complete terrain bounds and both sea shelves, not final in-game visual quality.

A subsequent object-level inspection materially corrects the earlier gap classification: **River Cave and Eldraski Holding Annex source geometry are present in the 3D authoring scene**. The cave has a visible production source mesh, tunnel shell, entrance arch, ribs, floor, alcove, cable trays and portal details; the Annex has a production source mesh and a detailed modular replacement collection. The old `BLD_*` placeholder cubes are hidden blockouts, not the current source geometry. The authoring-scene cave source mesh has measured world bounds of approximately **10.78 m wide × 12.0 m deep × 7.25 m high** with 5,892 evaluated vertices and 3,184 polygons. The source-model README describes ~22 m outer wings and a nominal 6.4 m clear span; the measured source-object AABB is narrower than that claimed outer span. That measurement discrepancy requires review of source-mesh bounds and intended rock-wing assembly; do not solve it by blindly scaling the whole cave mesh. Portal ray probes show an approximately 6.1–6.3 m clear span through most of the mid-height opening, narrowing toward the crown.

The Communications Outpost has a substantial authored hero-architecture collection and a separate 30 m lattice communications tower; its canonical state correctly remains `modular_blockout_needs_visual_qa`. Fisherman's Cove and the Salt Wreck also have dedicated hero-dressing collections. The genuine remaining visual-quality priorities are per-POI shot review, final UV/texel-density validation, surface-wear/contact-detail review, approved collision and Unity prefab integration, not missing Cave/Annex meshes. The canonical map still flags Fisherman's Cove, Salt Wreck, River Crossing, Watchtower and Radar Station as procedural/blockout upgrades, which should be prioritized according to mission visibility and gameplay value rather than filled with random props.

## Validation boundary

For the merged three-layer baseline (PR #148), GitHub Actions run #1660 reported 239 Python tests passing, 6 route-graph tests passing and Roslyn syntax validation passing; the broader readiness gate still reported project-generation prerequisites and did not execute Unity/Android build validation. For the current draft sedge proposal head `172f4fef7614b833becbcf77ae25cd5064b3de57` (PR #157), Unity CI run **#1697** completed successfully for repository invariants/readiness, including **239 Python tests** (the sedge ecology regression passed) and **14 route/graph tests**; its Roslyn C# syntax job also completed successfully. Red Bay Map Slice Validation run **#8** completed successfully, including canonical route/anchor checks and the separate Roslyn pass. The gated Unity/Android job was explicitly **skipped**; this is static/source validation, not a Unity Editor build or device result.

The Unity Editor audit has **not** been run in Unity 6000.7.1f1 in this operation. Generated TerrainData, serialized Scene output, actual prefab import, NavMesh bake/connectivity, mission traversal, Play Mode, final player-height visual review and physical Android profiling remain release gates.

The separate 3D authoring-scene scale correction did execute successfully and produced revision 63 with the numerical bounds above. It is not a substitute for a Unity import or device validation.
