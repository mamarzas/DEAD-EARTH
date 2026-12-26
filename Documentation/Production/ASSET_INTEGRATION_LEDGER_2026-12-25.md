# DEAD-EARTH Asset Integration Ledger — updated 2026-12-26

## Intake summary — disposition updated 2026-12-26

- The original upload contained 40 files / 305,218,668 bytes.
- Three GLBs with embedded Sketchfab CC-BY 4.0 metadata remain source-staged under domain folders in `Assets/ArtSource`, with attribution and source checksums recorded in the license and candidate manifests.
- The other 37 unreviewed uploads (20 archives/split parts, two rights-unclear GLBs and 15 associated PNGs) were removed from the current branch because they had no runtime dependency and had not passed source-rights or technical acceptance.
- The former `SourceIntake/` staging directory is no longer part of the current repository tree. The prior Git history is not rewritten.
- The satellite-panel source is referenced by an Editor-time candidate-prefab builder; none of the three licensed candidates is claimed as a live gameplay prefab.

## Individual asset decisions

| Input | Technical finding | Correct source destination / disposition | Current state |
|---|---|---|---|
| Army Character 1 | ~9,761 triangles; 7 meshes; 7 materials; no skin, no animations; axis/scale and visual fit unverified | Assets/ArtSource/Characters/ExternalUnreviewed/ArmyCharacter1/ | SOURCE_STAGED only; not a BLACKTIDE replacement |
| Satellite panel computer | ~38,209 triangles; 3 meshes; one animation named 01; local bounds 62.892 × 34.370 × 6.832 units | Assets/ArtSource/RedBay/Props/SatellitePanelComputer/ | SOURCE_STAGED; scale/pivot, animation, visual, collider, LOD and Android review required |
| Rockets Gun | ~133,486 triangles; 9 meshes; no animation; local bounds 75.570 × 851.385 × 257.513 units | Assets/ArtSource/Weapons/Candidates/RocketsGun/ | SOURCE_STAGED; scale/orientation and mobile optimization required |
| Blacktail GLB + 4 maps | Internal names include RE4MAKE/BLACKTAIL_AC; no creator/source/licence metadata; 8-joint skin | Removed from current branch (rights/runtime role not established) | BLOCKED pending rights evidence |
| Laser Headphones GLB + 11 maps | No creator/source/licence metadata; 3-joint skin; role not established | SourceIntake/2026-12-25/Models and Textures | QUARANTINED |
| Ajax_new.zip | AjaxMedium GLB plus React/Vite preview; 16 archive entries | Removed from current branch (unreviewed archive) | QUARANTINED; extract only the exact GLB after source-rights and hash gates; never import viewer app |
| Seven-package test ZIP | Seven nested model packages; source licences and nested archive validation pending | SourceIntake/2026-12-25/Archives | QUARANTINED |
| Full project ZIP and optimized split ZIP | Historical project snapshots with FieldPlayer/public payloads and mirrored models/audio | SourceIntake/2026-12-25/Archives | RETAIN AS RECOVERY MATERIAL; NEVER WHOLESALE-MERGE |
| Other prop/model ZIPs | Mixed GLB/OBJ/texture packages; several have no creator/licence metadata | SourceIntake/2026-12-25/Archives | QUARANTINED pending per-package review |

## Priority character source

The purpose-built BLACKTIDE Scout candidate exists in the connected Creations3D workspace:

- Model ID: 3ceebz4plbPjduTH5IrB
- Page: https://creations3d.com/models/3ceebz4plbPjduTH5IrB
- Export metadata: GLB, 364,588 bytes, 17,914 triangles, approximately 0.454 × 1.820 × 1.538 m.
- Provenance: generated in the connected Creations3D workspace; no third-party source URL declared.
- State: EXTERNAL_READY_BINARY_NOT_STAGED.

This art-directed Scout is the primary character candidate and takes priority over the generic Army Character 1 upload. The export action returned only a temporary signed URL; the binary could not be materialized into the repository through the available connector actions. Rig, skin weights, Humanoid mapping, UV/PBR channels, deformation, clips, weapon sockets, LODs and Android performance remain unverified. Do not mark it imported or runtime-ready.

The current FieldModels loader reads a narrow custom GLB-derived .bytes payload. FieldActor uses a legacy Animation contract and expects specific clip names and weapon-mount hierarchy. A general rigged GLB cannot be copied into Resources/Models and assumed compatible.

## Archive evidence boundary

- All 20 top-level ZIP/split archive indexes were inspected without extraction.
- The optimized four-part archive reconstructs to 72,878,395 bytes and exposes 1,607 entries, including 108 GLBs, 339 OGGs, 163 PNGs and 231 JPGs, plus historical Unity and FieldPlayer/public trees.
- The separate project ZIP exposes 887 entries, including a nested DEAD-EARTH project and web/FieldPlayer payload.
- Top-level central-directory metadata showed no absolute/traversal paths, symlink flags or encrypted-entry flags in indexed entries.
- CRC/decompression, nested archive extraction and malware scanning were not run. Do not mark the archives safe or complete.

## Runtime/data audit

- Landing.json: 1,703 props / 18 kinds, 13 targets, 17 enemy entries in mission 01-01; every model key resolves.
- Across missions 01-01 / 01-02 / 01-03: 50 enemy appearances and 50 complete profiles, but only two runtime model families (Sentry and Warden); target is five.
- The 34-entry character expansion catalog is design/profile data, not 34 meshes or prefabs.
- Audio manifest: 137 unique IDs; 129 file-backed; 8 Editor-generated outputs pending; 113 unique OGG files in canonical Resources.
- Campaign director, mission scenes, world scale, audio/loot, enemy roster and cinematic manifest validators passed.
- Unity structure: 469 unique GUIDs; 0 duplicate GUIDs; 0 unresolved script GUID references; 16 build scenes.
- One blocking core metadata file is missing: Assets/Editor/RedBayModularPropKitImporter.cs.meta.
- 52 imported payloads lack .meta (49 pre-existing plus the three newly staged GLBs).
- Packages/packages-lock.json and ProjectSettings/ProjectSettings.asset are absent and must be generated by Unity 6000.7.1f1.

## Fresh CI result

GitHub Actions run 51812102352 for commit dfeff49e1da0360dc8cb3f40dfdaa31106abd67f:
- Passed: Python tests, campaign director, enemy roster, character expansion, audio/loot, cinematic manifest, mission scenes and world scale.
- Failed: Unity structure audit, due to the single missing core .meta.
- Warnings: 52 payloads without .meta; missing package lock and ProjectSettings.
- Unity Editor import/compile and EditMode/PlayMode checks were gated/skipped.
- No Android build, visual review, audio listening or device profiling ran.

## Decisions

1. Keep source-only candidates outside Resources until Unity import and model acceptance pass.
2. Do not route Army Character 1 into BLACKTIDE; it has no rig and is not the art-directed Scout.
3. Prioritize the purpose-built BLACKTIDE Scout binary once it can be exported and staged.
4. Block Blacktail and Half-Life/Silent Hill franchise-derived packages until rights are documented.
5. Never merge full project archives over the canonical root.
6. Never fabricate Unity .meta GUIDs, packages-lock.json or ProjectSettings.asset.
7. Do not change mission IDs, save data, scenes, prefabs or runtime model mapping until asset review and Editor validation pass.

## Remaining acceptance work

Unity 6000.7.1f1 must generate missing metadata and project files. Then import the Scout and prop candidates, inspect rig/scale/materials/animations, build native prefabs, place approved assets in their authored mission contexts, and run EditMode/PlayMode plus Android/device QA. This environment has no connected Unity Editor bridge, so those steps are not claimed as complete.


## Red Bay communications-outpost placement plan — 2026-12-25

The only incoming candidate with a plausible static environment role is the CC-BY 4.0 Satellite Panel Computer. Its Editor-gated pipeline is now defined in `Assets/Editor/RedBayOpenWorldBuilder.cs` and is intentionally additive:

- Source: `Assets/ArtSource/RedBay/Props/SatellitePanelComputer/gun_satellite_panel_computer.glb`.
- Import gate: glTFast GameObject, X/Y/Z aspect-ratio check against the inspected source bounds, <=45,000 triangles, valid UVs/normals, and textured materials.
- Normalization: target width 0.80 m; height/depth are computed from the imported bounds (expected approximately 0.437 m / 0.087 m). The wrapper pivot is normalized to bottom-centre. The source GLB remains immutable.
- Intended scene: `Assets/Scenes/Chapter01.unity`, inside `RED BAY | 1 km Open World / Red Bay - Abandoned Communications Outpost`.
- Outpost-local placement: **(8.00, 1.45, -3.90) m**, rotation **(0, 0, 0)**, unit wrapper scale. This anchors the panel to the existing `SM_Wall_Straight_4m` module at (8, 0, -4), with the assumed +Z front facing the room.
- Gameplay boundary: visual-only. No collider, interaction, save key, mission objective or NavMesh obstacle is added. The existing outpost LOD builder includes the panel in its distant silhouette.
- The imported animation clip `01` is preserved but disabled; its intent and timing have not been reviewed.

**Execution status:** the Editor build/placement automation and coordinates are committed, but this environment has no connected Unity Editor session. Therefore the candidate prefab and scene instance have **not** been generated here. The map will include it after running `DEAD-EARTH > World > Build Satellite Panel Candidate Prefab`, then `DEAD-EARTH > World > Build + Install Red Bay into Chapter 01` in Unity **6000.7.1f1**, followed by the visual axis/wall-fit review and production audit.

The other two staged GLBs remain intentionally unplaced: Army Character 1 has no skin or animation and cannot serve as a humanoid enemy; Rockets Gun is ~133,486 triangles with unverified axes/scale and no grip/muzzle/weapon contract. The external BLACKTIDE Scout binary is still not staged. These are not silently inserted into the map.
