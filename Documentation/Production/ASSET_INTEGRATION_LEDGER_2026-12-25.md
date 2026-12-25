# DEAD-EARTH Asset Integration Ledger — 2026-12-25

## Incoming asset decisions

| Input | Inventory finding | Destination / disposition | Current state |
|---|---|---|---|
| Army Character 1 GLB | CC-BY 4.0 metadata; ~9,761 triangles; no skin or animation | `Assets/ArtSource/Characters/EnemyCandidates/ArmyCharacter1/` | SOURCE_STAGED; rig/axis/scale review required |
| Satellite panel computer GLB | CC-BY 4.0 metadata; ~38,209 triangles; one animation; very large local bounds | `Assets/ArtSource/RedBay/Props/SatellitePanelComputer/` | SOURCE_STAGED; scale/pivot/visual/collider/LOD review required |
| Rockets Gun GLB | CC-BY 4.0 metadata; ~133,486 triangles; very large local bounds | `Assets/ArtSource/Weapons/Candidates/RocketsGun/` | SOURCE_STAGED; scale and Android optimization required |
| Blacktail GLB + 4 maps | GLB internal paths identify `RE4MAKE/BLACKTAIL_AC`; no licence metadata | `SourceIntake/2026-12-25/Models` + `Textures` | BLOCKED pending rights |
| Laser Headphones GLB + 11 maps | No creator/source/licence metadata; 3-joint skin; role not established | `SourceIntake/2026-12-25/Models` + `Textures` | QUARANTINED |
| Ajax_new.zip | AjaxMedium GLB plus React/Vite viewer; model facts already recorded in `USER_SUPPLIED_ASSET_IMPORT_STATUS_FA.md` | `SourceIntake/2026-12-25/Archives` | QUARANTINED; extract only the GLB after rights and hash gates; never import viewer app |
| Seven-package test ZIP | Seven nested model packages; licence and nested archive validation pending | `SourceIntake/2026-12-25/Archives` | QUARANTINED |
| Full project ZIP and optimized split ZIP | Historical root project snapshots plus separate FieldPlayer/public payload and duplicate GLB/audio files | `SourceIntake/2026-12-25/Archives` | RETAIN AS RECOVERY MATERIAL; NEVER WHOLESALE-MERGE |
| Other prop/model ZIPs | Mixed GLB/OBJ/texture packages, many with no embedded source/licence | `SourceIntake/2026-12-25/Archives` | QUARANTINED pending per-package provenance and import review |

## Archive evidence boundary

- All 20 top-level archive indexes were inspected.
- The optimized four-part archive concatenates to 72,878,395 bytes and exposes 1,607 central-directory entries.
- The separate project ZIP exposes 887 entries.
- Top-level path/symlink/encryption metadata did not reveal unsafe flags in the indexed entries.
- CRC/decompression, nested archive contents and malware scanning were not run; do not mark archives safe or complete.

## Runtime dependency audit

- Chapter 01 `Landing.json`: 1,703 props / 18 kinds; 13 targets; 17 enemy spawn entries.
- All referenced prop/target/enemy model keys resolve to current model inventory.
- The 17 enemy spawns use only Sentry and Warden model families.
- Audio manifest: 137 entries; 8 paths currently do not resolve to tracked OGG/WAV/MP3 files.
- Unity structure: one missing core script `.meta` is present; Unity-generated lock/settings files are absent.
- No scene placement or runtime model mapping changed in this intake pass.

## Rulings

- **Ruling:** Keep source-only candidates in `Assets/ArtSource/`, not `Assets/Resources/`, until Unity and quality gates pass — this prevents automatic runtime availability of unreviewed geometry; cost if wrong is that a useful asset remains non-runtime for one extra review cycle.
- **Ruling:** Block Blacktail and franchise-named Half-Life/Silent Hill packages until rights are documented — source names strongly indicate third-party game-derived content; cost if wrong is delayed use of an asset that may later prove licensed.
- **Ruling:** Do not merge full project archives — they contain historical Unity and FieldPlayer trees plus duplicate model payloads; cost if wrong is that a useful historical file remains in recovery storage until individually diffed.
- **Ruling:** Do not fabricate Unity `.meta`, `packages-lock.json` or `ProjectSettings.asset` — only Unity 6000.7.1f1 can generate authoritative importer/project state; cost if wrong is that repository static validation remains blocked until Editor access.

## Execution status

- Source candidate classification: completed by GLB container/JSON metadata inspection.
- Source promotion and documentation update: pending commit verification.
- Static repository CI: pending fresh PR run.
- Unity Editor import/compile, prefab bake, scene placement, PlayMode, Android build, visual review and device profiling: not run in this environment.


## Purpose-built BLACKTIDE Scout candidate

The connected Creations3D workspace reports model 3ceebz4plbPjduTH5IrB as ready: GLB, 17,914 triangles, 364,588 bytes, dimensions approximately 0.454 × 1.820 × 1.538 m. This is the art-directed BLACKTIDE Scout candidate and takes priority over the generic Army Character 1 upload. The model binary could not be materialized into the repository through the available connector actions. Rig, skin weights, Humanoid mapping, UV/PBR, deformation, clips, weapon sockets, LOD and Android profile remain unverified. Planned source destination after binary retrieval and review: Assets/_Project/Art/Characters/Enemies/BlacktideScout/.

## Fresh static CI result

Run 51812102352 (commit dfeff49e1da0360dc8cb3f40dfdaa31106abd67f): campaign, enemy roster, audio/loot, cinematic, mission-scene and world-scale validators passed. Unity structure audit failed on one missing core .meta for Assets/Editor/RedBayModularPropKitImporter.cs; it also reported 52 imported payloads without .meta (including the three new GLBs), 469 unique GUIDs, zero duplicates and zero unresolved script GUID references. Unity Editor tests were gated/skipped. See Documentation/Production/REPOSITORY_DATA_DEPENDENCY_AUDIT_2026-12-25.md.
