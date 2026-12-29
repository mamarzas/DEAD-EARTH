# Poly Haven CC0 props — source-only intake

This directory is a source-only intake boundary for 18 pinned Poly Haven models
selected for DEAD-EARTH's Red Bay / BLACKTIDE / field-clinic environments.

## Provenance

- Asset source: Poly Haven, CC0-1.0.
- Immutable mirror snapshot: \`je55pr/zombonz\` at commit
  \`00ab4b23fd9770b6a9f4c7db069b5acd5fb1fb60\`.
- Source manifest: \`public/assets/props/manifest.json\`, Git blob
  \`8836d152669ab7e894e2d746bccd4e621e042e57\`.
- DEAD-EARTH allowlist and per-file Git blob SHA-1 / byte counts:
  \`Tools/CommunityAssetIntake/polyhaven-props.v1.json\`.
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

## Acceptance boundary

All 18 files are **source candidates only**. They are outside \`Assets/\`, have
not been imported into Unity, placed in scenes, converted into Prefabs, or
enabled in runtime Resources. No Unity GUID or \`.meta\` file is fabricated.

The intake pipeline verifies source commit, Git blob SHA-1, byte count, SHA-256,
GLB 2.0 container integrity, embedded image decoding, geometry counts and
Khronos glTF validation. A later promotion must still pass Unity 6000.7.1f1
import, glTFast 6.21.0 / URP material review, scale/axis/pivot and ground-contact
checks, LOD/material/draw-call budgets, colliders, scene placement, and Android
memory/frame-time profiling.
