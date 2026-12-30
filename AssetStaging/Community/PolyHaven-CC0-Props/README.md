# Poly Haven CC0 props — source and importer preparation

This directory contains 18 pinned Poly Haven CC0 source models selected for
DEAD-EARTH's Red Bay / BLACKTIDE / field-clinic environments. Original source
GLBs are immutable staging payloads. A separate ImporterPrep directory contains
derived GLBs for importer compatibility review.

## Provenance

- Asset source: Poly Haven, CC0-1.0.
- Immutable mirror snapshot: je55pr/zombonz at commit
  00ab4b23fd9770b6a9f4c7db069b5acd5fb1fb60.
- Source manifest: public/assets/props/manifest.json, Git blob
  8836d152669ab7e894e2d746bccd4e621e042e57.
- DEAD-EARTH allowlist and per-file Git blob SHA-1 / byte counts:
  Tools/CommunityAssetIntake/polyhaven-props.v1.json.
- Each asset's original Poly Haven page is recorded in that catalog. CC0 is the
  underlying asset license; the mirror repository is not represented as the
  original creator.

## Narrative use

- Red Bay / outpost: generator, power box, utility box, jerrycan, ammo box,
  wall lamp and caged ceiling light.
- Field clinic / survivor evidence: hospital bed, wheelchair and crutches.
- Industrial logistics / maintenance: hand truck, steel shelves, office desk,
  bench vice, crowbar and cement bag.
- Foggy treeline: dead tree and tree stump.

Existing barrel, crate, pipe, FieldRadio and plank assets were deliberately
excluded to avoid duplicate semantic roles.

## Source and ImporterPrep boundary

- Original source payloads live at <asset-id>/model.glb.
- PNG-backed derivatives live at ImporterPrep/<asset-id>/model.glb.
- The converter preserves the original files and checks GLB container bounds,
  bufferView references, source hashes and embedded image decoding.
- WebP images are decoded and re-encoded as PNG, and the EXT_texture_webp
  image source is moved to the core glTF texture.source field.
- Other material extensions are preserved rather than approximated. Their
  actual values and importer compatibility are recorded in
  ImporterPrep/IMPORT-PREP-MANIFEST.v1.json.
- Khronos validator reports are stored under Validation/Khronos/Source and
  Validation/Khronos/ImporterPrep.

Neither source nor derived GLBs are inside Unity Assets or Runtime Resources.
No Unity GUID or .meta file is fabricated. These assets have not been imported
into Unity, placed in scenes, converted into Prefabs, or runtime-approved.

The automated pipeline validates exact source hashes, byte counts, GLB 2.0
containers, image decode, geometry and Khronos glTF structure. Later promotion
must still pass Unity 6000.7.1f1 import, glTFast 6.21.0 / URP material review,
scale/axis/pivot and ground-contact checks, LOD/material/draw-call budgets,
colliders, scene placement, and Android memory/frame-time profiling.
