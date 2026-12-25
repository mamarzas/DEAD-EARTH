# FAROS SYROY — External Asset Intake

## Intake status

**Status:** Candidate recorded; binary asset is not imported.
**Target project:** Repository-root Unity project, Unity 6000.7.1f1, URP 17.7.
**Proposed use:** Fictional lighthouse / coastal navigation landmark for Red Bay, using the model as an architectural source reference rather than asserting that the Greek site exists in the game's Caspian setting.

## Source

- Model: FAROS SYROY
- Creator: Topographers.gr
- Sketchfab model: https://sketchfab.com/3d-models/faros-syroy-6663ee701cbe40be99f8a209d240b702
- Model UID: 6663ee701cbe40be99f8a209d240b702
- Creator profile: https://sketchfab.com/Topographers.gr

## Rights gate — unresolved

Do not download through unofficial extraction methods, redistribute, commit, or ship this model until the model page's current downloadable status and exact license are verified. Record the license identifier, attribution text, creator URL, source URL, and date checked here before import. A viewable Sketchfab model is not automatically downloadable or commercially usable. If the license is CC BY, preserve attribution in the shipped credits/provenance; reject NC or ND terms for a commercial game or any workflow requiring modification.

## Required source package

Obtain the creator-authorized downloadable archive from Sketchfab and provide the original archive or extracted GLB/glTF package, including every referenced texture. Do not provide only the viewer iframe or a screenshot.

Preferred intake format: GLB or glTF 2.0 with external texture files. Preserve the untouched source package outside runtime folders.

## Technical acceptance gates

Before runtime placement, inspect and record:

- triangle and vertex counts, submesh count, material count and mesh bounds;
- texture inventory, dimensions, formats, color-space requirements and total decoded memory;
- UV channel coverage, overlaps, texel density, normals, tangents and missing texture references;
- physical dimensions and orientation against a known scale;
- mesh topology, non-manifold/open surfaces and whether the scan contains hidden terrain/background geometry;
- render-pipeline compatibility and whether source materials require URP/Lit reconstruction;
- collision strategy: simplified compound primitives or a separately authored low-poly collision mesh; never use the photogrammetry render mesh as a complex runtime MeshCollider by default;
- LOD0/LOD1/LOD2 (and impostor/billboard only if justified by viewing distance), with measured triangle reduction and silhouette preservation;
- occlusion, lightmap UV suitability if baked lighting is used, and static batching/instancing implications.

## Proposed integration destination

Keep the untouched source and provenance under:

- `Assets/ArtSource/RedBay/External/FarosSyroy/`

Only after technical acceptance, place optimized Unity-importable runtime content under:

- `Assets/GameArt/Environment/RedBay/Landmarks/Lighthouse/`

The precise folder must be reconciled with the existing active asset conventions before creating Unity assets or metadata.

## Red Bay art direction

The lighthouse should read as a believable, weather-exposed coastal landmark within the fictional southern Caspian / Hyrcanian setting. Do not preserve conspicuous Greek location-specific signage or contextual elements as if they belonged to Red Bay. Retain the core architectural silhouette; use restrained salt staining, wind-driven rain streaks, damp lower masonry, localized moss/lichen, chipped paint, corroded metal and selective damage. Avoid uniform procedural grunge or excessive destruction.

Any weathering must be layered non-destructively where possible, with natural scale and directional consistency. Keep the source scan intact in the source archive; create derived meshes/materials as separate outputs.

## Mobile / URP constraints

The project targets offline Android and URP 17.7. No high-poly source mesh should be placed directly into a runtime scene before profiling. Use texture compression and mipmaps appropriate to target hardware, cap texture resolution based on screen-space contribution, and validate GPU memory, draw calls, overdraw, CPU cost and frame time on representative devices.

## Scene placement

No exact world coordinate or scene placement is approved yet. Candidate placement is a coastal landmark visible from the Red Bay shoreline, subject to the canonical Chapter 01 master map, sightline review, terrain height, navigation, mission-route and narrative checks. Do not modify the master map or mission data as part of intake.

## Completion criteria

The asset is considered integrated only after all of the following are true:

1. License and attribution are verified and recorded.
2. Original source archive and all textures are present.
3. Static asset audit passes and metrics are recorded.
4. Optimized meshes, materials, LODs and collision are authored.
5. Unity import succeeds in the pinned Editor version.
6. Prefab and any scene placement are reviewed in Unity.
7. Play Mode and Android visual/performance checks are completed.
8. Provenance and credits are updated.

Until these gates pass, this record is an intake candidate only, not an imported or runtime-ready asset.
