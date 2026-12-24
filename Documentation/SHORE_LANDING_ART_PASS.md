# 01-01 — Shore Landing art pass

**Mission:** 01-01 / Shore Landing / ساحل فرود  
**Scene:** `Assets/Scenes/Chapter01.unity`  
**World foundation:** `RedBayOpenWorldBuilder` (1 km Red Bay terrain)  
**Status:** Unity art-pass source and the GLB installer are committed on the integration branch. The separate [3D Jutsu Shore Landing scene](https://higgsfield.ai/3d-jutsu/8a6b82ab-7210-430e-b922-e6ab7f16096a) has a 458-object authored scene (357 mesh objects) with catalog tree/fern/rock/boat/shack/fence assets, wreck detailing, objective props, animated water/flag/canopy and a relay beacon. Revision 26 adds a dedicated 32-object story-prop collection: field medical bag, waterproof evidence sleeve, broken emergency signal canister and mooring rope coil. The committed GLB export is 43,902,352 bytes (ETag `efda9dcbc8aa303e0d4962ef8aedfc21`). Its GLB is an export artifact and is not yet checked into the repository; the editor installer below consumes it once copied to the source path.

## Narrative-to-space translation

The opening mission is a short, exposed coastal survival route. The player wakes among helicopter wreckage, recovers the field radio, medical kit and weapon cache, then approaches the injured airman at the coastal relay. The environment should communicate that the shore was inhabited before it became a quarantine perimeter.

The art pass adds visual evidence rather than new mission logic:

- **Crash site:** snapped rotor spar, bent blade, broken tail spar, torn alloy fragments and a subtle fuel sheen reinforce the existing `Wreck` placement. The original wreck remains the single focal object.
- **Human traces:** a child's shoe, open ration tin, evacuation ledger, waterproof evidence sleeve, abandoned field medical bag, cut mooring rope and broken signal canister make the coast feel abandoned rather than procedurally empty.
- **Fishing traces:** a suspended torn net, new hand-laid mooring rope coil and salt-bleached driftwood establish a Caspian fishing settlement history.
- **Relay destination:** a bent mast, cabinet, signal lens, incomplete evacuation ledger, blank delivery receipt and three-impact marker visually support the mission's conflicting evacuation report and the recurring three-knock motif.
- **Tide edge:** deterministic shale and limestone scatter sits beyond the legacy corridor boundary, preserving the player route and the 01-01 interaction anchors.

## Spatial and gameplay constraints

- The existing 36 m × 288 m legacy floor, its mission targets, enemy patrols, save IDs and navigation ownership remain authoritative.
- The art pass does not edit `Landing.json`, `CampaignContent`, `DirectorScripts` or objective identifiers.
- The radio, medkit, weapon cache and injured-airman target coordinates are intentionally left clear.
- The relay mast/cabinet are placed on the eastern shoulder so the approach remains readable.
- All added detail meshes are non-colliding visual dressing. Existing gameplay colliders and NavMesh remain authoritative; this pass must not create invisible blockers or alter enemy cover logic.
- Meshes are combined by material and saved as reusable assets under `Assets/Resources/World/RedBay/ArtPass` to constrain renderer count on Android.

## Build and install the authored 3D scene

Open the canonical repository-root Unity project in **Unity 6000.7.1f1**. The project already declares `com.unity.cloud.gltfast` 6.21.0; glTFast's Editor importer turns a `.glb` in `Assets` into a native Unity prefab asset.

1. In 3D Jutsu, export the latest committed Shore Landing scene as GLB. The scene's export root carries a +30 m depth offset so the authored Blender-Y range around the crash/relay maps to the Chapter 01 Unity-Z band. Verify the resulting transform in the Unity scene before release.
2. Copy the GLB to **`Assets/ArtSource/RedBay/RedBay_ShoreLanding.glb`**. Keep it outside `Resources` so the raw interchange file is not pulled into the Android build as a runtime resource.
3. Let Unity/glTFast finish importing the GLB. Confirm the `.glb` has a `GameObject` main asset in the Project window.
4. Run **DEAD-EARTH → World → Build + Install Red Bay into Chapter 01**. The builder installs the procedural art pass and, when the GLB exists, instances the authored scene beneath it. The GLB installer enables material GPU instancing and leaves Animator-controlled objects out of static batching.
5. For a GLB-only refresh after the world is installed, run **DEAD-EARTH → World → Install Shore Landing GLB into Chapter 01**. For the procedural fallback only, run **DEAD-EARTH → World → Build 01-01 Shore Landing Art Pass**.
6. Inspect the imported prefab hierarchy, transform, ground contact, shadows, animation clips and all four 01-01 objective anchors. Confirm the legacy floor and relay approach remain unobstructed.
7. Run EditMode/PlayMode mission tests, inspect collision and NavMesh, then profile the first 90 m on low- and mid-range Android devices.

## Acceptance gates

- [ ] Unity Editor compiles the builder and glTFast installer; the GLB appears as a native prefab asset.
- [ ] Re-running either builder is idempotent and leaves exactly one art-pass root.
- [ ] All four 01-01 objective anchors remain reachable and unobstructed.
- [ ] The wreck remains readable as the opening focal point; the net and debris do not cover the radio/medkit/cache.
- [ ] The relay destination remains visible from the authored approach without blocking the airman interaction.
- [ ] No new gameplay colliders, NavMesh sources or mission IDs are introduced.
- [ ] Imported material GPU instancing is enabled where supported; animated water/flag/tree nodes are not static-batched.
- [ ] Static batching/combined meshes reduce renderer count; Android CPU/GPU/memory and sustained frame-time budgets are measured before release.

This is an authored environment pass and import pipeline, not a claim that the map has passed Unity visual QA or reached final AAA art quality. The 3D Jutsu scene uses curated catalog meshes and procedural materials; bespoke hero meshes, PBR texture atlases, decal integration, collision/occlusion review, animation playback verification, audio ambience and device profiling remain production gates. The GLB binary itself is not currently committed; its exact destination and installer are now defined above. The revision-26 export is available from the 3D Jutsu project, but license/provenance review, binary transfer into the repository, Unity import, visual review and Android profiling remain open. Structural inspection passed for the new prop groups (32 objects / 25 mesh objects; no mesh without a material slot); the rendered preview could not be retrieved for direct visual inspection in this environment.
