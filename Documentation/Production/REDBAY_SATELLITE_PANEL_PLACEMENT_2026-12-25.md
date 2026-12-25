# Red Bay Satellite Panel Computer — Placement & Build Plan

**Target:** Unity 6000.7.1f1 · URP 17.7.0 · Android · Chapter 01 / Red Bay  
**Source state:** `SOURCE_STAGED` (CC-BY 4.0)  
**Runtime state:** not connected; visual candidate only

## Why this is the only staged prop candidate selected for a map placement

The Satellite Panel Computer has a coherent communications-outpost role and 38,209 source triangles, 3 meshes, 2 materials and one animation clip named `01`. Its source bounds have a strong panel-like aspect ratio. It is the only incoming staged GLB that can reasonably be prepared as a static environmental visual without inventing a character rig or weapon gameplay contract.

The source remains immutable at:

`Assets/ArtSource/RedBay/Props/SatellitePanelComputer/gun_satellite_panel_computer.glb`

## Exact target placement

The existing Red Bay outpost is authored from `Assets/Resources/Environment/RedBay/OutpostLayout.json` and placed by `RedBayOpenWorldBuilder` at world X/Z anchor (-10, 130) m. Its north interior wall contains an `SM_Wall_Straight_4m` module centered at outpost-local (8, 0, -4) m.

| Parameter | Value |
|---|---:|
| Scene | `Assets/Scenes/Chapter01.unity` |
| World parent | `RED BAY | 1 km Open World / Red Bay - Abandoned Communications Outpost` |
| Local position | **X 8.00 / Y 1.45 / Z -3.90 m** |
| Local rotation | **0° / 0° / 0°** |
| Wrapper scale | **1 / 1 / 1** |
| Target physical bounds | **0.80 m wide**, height/depth derived from verified imported proportions (expected ~0.437 / ~0.087 m) |
| Pivot | bottom-centre |
| Intended facing | +Z, into the room (must be visually confirmed) |

The panel is mounted just inside the wall plane. It does not occupy the doorway at X=12 and is not placed on the vent module on the east wall. The 0.80 m width leaves clear margins on the 4 m wall segment.

## Editor pipeline

The guarded build action is implemented in `Assets/Editor/RedBayOpenWorldBuilder.cs`:

1. `DEAD-EARTH > World > Build Satellite Panel Candidate Prefab`
   - Force-imports the staged GLB through the project's pinned glTFast 6.21.0 importer.
   - Requires a valid imported GameObject and non-degenerate bounds.
   - Checks that imported X/Y/Z proportions still match the audited panel orientation; axis-swapped or malformed imports abort instead of guessing.
   - Requires <=45,000 triangles, non-empty renderers/materials/textures, valid UVs and normals.
   - Uniformly normalizes the model to 0.80 m width, computes height/depth from the actual imported bounds and shifts the pivot to bottom-centre.
   - Preserves the imported animation but disables automatic playback. No guessed collider or fake LOD mesh is created.
   - Saves a candidate prefab outside `Resources` at `Assets/Generated/RedBaySatellitePanelCandidate/Prefabs/DE_RB_SatellitePanelComputer_Candidate.prefab`.

2. `DEAD-EARTH > World > Build + Install Red Bay into Chapter 01`
   - Rebuilds the existing authored 1 km Red Bay world.
   - Installs the candidate under the communications outpost at the coordinates above, if and only if the candidate prefab exists.
   - Includes its renderers in the outpost's compound distance silhouette.
   - Does not add a collider, interaction, objective, save state, or NavMesh obstacle.

## Other incoming models

- **Army Character 1:** do not place. It has no skin and no animation; it cannot enter the BLACKTIDE humanoid roster.
- **Rockets Gun:** do not place or connect. ~133,486 triangles, unusual source bounds, unverified axis/scale, and no grip/muzzle/reload/weapon-definition contract.
- **BLACKTIDE Scout:** purpose-built external model is a promising character candidate, but the binary is not staged in this repository; rig, Humanoid mapping, clips, materials, LODs and Android cost remain unverified.
- Unlicensed/unclear models and archives remain quarantined.

## Acceptance gates after Unity execution

- Inspect front/back/left/right/top/bottom and confirm +Z is the panel's front; adjust yaw only after this visual check.
- Confirm panel sits flush to the interior wall with no z-fighting, clipping, or overlap with wall trim.
- Inspect animation clip `01`; decide whether it is a deliberate interaction animation or should remain disabled.
- Review embedded textures, mipmaps, Android compression and memory.
- Add a real reduced LOD and collision/interaction only if the final gameplay contract needs them.
- Run `DEAD-EARTH > World > Run Red Bay Production Audit`, EditMode/PlayMode tests, Android build, and device profiling.

## Honest completion boundary

The guarded Editor automation and exact placement plan are committed to the asset-intake branch. This session has no live Unity Editor bridge or local Unity project process, so it cannot generate Unity-imported sub-assets, a native prefab, a baked NavMesh, or a modified `.unity` scene. The candidate is **not** reported as placed until those Editor commands run and the visual acceptance checks pass.
