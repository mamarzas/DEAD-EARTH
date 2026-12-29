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

## Current asset-quality inventory and remaining gaps

The source inventory currently declares:

- 5 terrain surface layers, each with diffuse, normal and linear mask maps at a 512 px tile baseline;
- 7 shared architecture surface families with generated 1K PBR map sets;
- 8 story-building prefabs with detailed LOD0 and simplified LOD1 silhouettes;
- 12 reusable LOD prop families with 28 authored placements;
- a 500-placement sector-combined environmental dressing pass;
- 2,800 target Terrain tree instances across 3 broadleaf prototypes;
- 3 new instanced terrain-detail species.

The 500-point dressing pass is a sparse story/environment-prop layer, not a substitute for biome vegetation. Its geometry is deliberately lightweight and some instances are built from primitive base meshes. It remains a quality gap for close-up hero views: the visible wreck, cove, outpost, annex, crossing, cave and ridge still require per-shot review for final bespoke asset fidelity, UV quality, wear/decal detail and contact.

Terrain diffuse/normal/mask maps remain 512 px per tile as the current mobile baseline; the shared building surfaces are 1K. Any increase to terrain texture resolution or tree count must be justified by measured Android memory, texture residency, overdraw and GPU time rather than applied as an unmeasured global multiplier.

## Files changed in the implementation branch

- `Assets/Editor/RedBayOpenWorldBuilder.cs` — ecological grass/fern/reed density generation.
- `Assets/Editor/RedBayOpenWorldAudit.cs` — measurable forest-floor coverage and riparian reed checks.
- `scripts/tests/test_red_bay_world_builder.py` — source-contract and spatial sampling regression cases.
- `Documentation/RED_BAY_OPEN_WORLD.md` — integration and acceptance contract.
- `Documentation/RED_BAY_WORLD_PRODUCTION_SPEC.md` — ecology masks and density policy.
- This report.

## Validation boundary

The mathematical sample regression is authored in the Python test suite. GitHub Actions must execute it against the branch before its result can be called passed. The Unity Editor audit has been expanded but has **not** been run in Unity 6000.7.1f1 in this operation. Terrain generation, serialized Scene output, NavMesh bake/connectivity, mission traversal, Play Mode, visual review and physical Android profiling remain release gates.

The separate 3D authoring-scene scale correction did execute successfully and produced revision 63 with the numerical bounds above. It is not a substitute for a Unity import or device validation.
