# 01-01 — Shore Landing art pass

**Mission:** 01-01 / Shore Landing / ساحل فرود  
**Scene:** `Assets/Scenes/Chapter01.unity`  
**World foundation:** `RedBayOpenWorldBuilder` (1 km Red Bay terrain)  
**Status:** source-level authoring pass committed; generated Unity prefab/mesh assets are produced by the pinned Unity Editor and are not yet present as checked-in binary outputs. A separate [3D Jutsu visual reference scene](https://higgsfield.ai/3d-jutsu/8a6b82ab-7210-430e-b922-e6ab7f16096a) contains the coastal blockout, wreck, relay and animated tide/flag for art-direction review; it is not the Unity scene asset.

## Narrative-to-space translation

The opening mission is a short, exposed coastal survival route. The player wakes among helicopter wreckage, recovers the field radio, medical kit and weapon cache, then approaches the injured airman at the coastal relay. The environment should communicate that the shore was inhabited before it became a quarantine perimeter.

The art pass adds visual evidence rather than new mission logic:

- **Crash site:** snapped rotor spar, bent blade, broken tail spar, torn alloy fragments and a subtle fuel sheen reinforce the existing `Wreck` placement. The original wreck remains the single focal object.
- **Human traces:** a child's shoe, open ration tin, cut mooring rope and cracked fishing float make the coast feel abandoned rather than procedurally empty.
- **Fishing traces:** a suspended torn net, hemp rope and salt-bleached driftwood establish a Caspian fishing settlement history.
- **Relay destination:** a bent mast, cabinet, signal lens, incomplete evacuation ledger, blank delivery receipt and three-impact marker visually support the mission's conflicting evacuation report and the recurring three-knock motif.
- **Tide edge:** deterministic shale and limestone scatter sits beyond the legacy corridor boundary, preserving the player route and the 01-01 interaction anchors.

## Spatial and gameplay constraints

- The existing 36 m × 288 m legacy floor, its mission targets, enemy patrols, save IDs and navigation ownership remain authoritative.
- The art pass does not edit `Landing.json`, `CampaignContent`, `DirectorScripts` or objective identifiers.
- The radio, medkit, weapon cache and injured-airman target coordinates are intentionally left clear.
- The relay mast/cabinet are placed on the eastern shoulder so the approach remains readable.
- All added detail meshes are non-colliding visual dressing. Existing gameplay colliders and NavMesh remain authoritative; this pass must not create invisible blockers or alter enemy cover logic.
- Meshes are combined by material and saved as reusable assets under `Assets/Resources/World/RedBay/ArtPass` to constrain renderer count on Android.

## Build

Open the canonical repository-root Unity project in **Unity 6000.7.1f1**.

1. Run **DEAD-EARTH → World → Build + Install Red Bay into Chapter 01**. The open-world builder now invokes the Shore Landing art pass before saving the world prefab.
2. To rebuild only the dressing after the world is installed, run **DEAD-EARTH → World → Build 01-01 Shore Landing Art Pass**.
3. Inspect the combined mesh bounds and prefab hierarchy. Confirm the legacy floor, radio/medkit/cache anchors and the relay approach remain unobstructed.
4. Run EditMode/PlayMode mission tests, inspect collision and NavMesh, then profile the first 90 m on low- and mid-range Android devices.

## Acceptance gates

- [ ] Unity Editor compiles the new builder and creates the combined mesh/material assets.
- [ ] Re-running either builder is idempotent and leaves exactly one art-pass root.
- [ ] All four 01-01 objective anchors remain reachable and unobstructed.
- [ ] The wreck remains readable as the opening focal point; the net and debris do not cover the radio/medkit/cache.
- [ ] The relay destination remains visible from the authored approach without blocking the airman interaction.
- [ ] No new gameplay colliders, NavMesh sources or mission IDs are introduced.
- [ ] Static batching/combined meshes reduce renderer count; Android CPU/GPU/memory and sustained frame-time budgets are measured before release.

This pass is a narrative and environment-dressing foundation, not a claim that the map has passed Unity visual QA or reached final AAA art quality. Final material textures, authored tree/rock meshes, decals, animated cloth, audio ambience and device profiling remain separate production gates.
