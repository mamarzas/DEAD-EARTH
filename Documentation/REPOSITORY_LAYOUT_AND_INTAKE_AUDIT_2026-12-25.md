# Repository layout and upload-intake disposition — 2026-12-26

## Scope

- Repository: `mamarzas/DEAD-EARTH`
- Canonical project: repository-root `Assets/`, `Packages/`, `ProjectSettings/`
- Unity editor pin: `6000.7.1f1`
- Cleanup baseline: `e87999aaf89637ef73358119994c0174cdda7ab0`

## Current branch disposition

The original 2026-12-25 intake contained 40 files (20 ZIP/split archives, 5 GLBs and 15 PNGs; 305,218,668 bytes).

Three GLBs with embedded Sketchfab CC-BY 4.0 attribution metadata were retained as domain-specific source candidates:

| Source | Current repository destination | Review state |
|---|---|---|
| Army Character 1 | `Assets/ArtSource/Characters/ExternalUnreviewed/ArmyCharacter1/` | CC-BY attribution recorded; no rig/animation, axis/scale and art-direction fit unverified; not a BLACKTIDE replacement. |
| Satellite panel computer | `Assets/ArtSource/RedBay/Props/SatellitePanelComputer/` | CC-BY attribution recorded; Editor-time candidate-prefab builder references it; scale/pivot, animation, visual, collider, LOD and Android review remain. |
| Rockets Gun | `Assets/ArtSource/Weapons/Candidates/RocketsGun/` | CC-BY attribution recorded; ~133,486 triangles and very large bounds require scale/orientation and Android optimization. |

The other 37 staged uploads (20 unreviewed archives/split parts, two GLBs without verified redistribution rights and 15 loose associated PNGs) were removed from the current GitHub tree. None had a gameplay/runtime reference, and their provenance, embedded content and technical suitability had not passed the intake gates. This removes the stale bulk staging area rather than leaving it in quarantine.

The three promoted files retain their original binary Git blob identities at their new domain paths. Their creator/license/attribution records remain in `Documentation/ThirdPartyLicenses/CC-BY-4.0-Attributions.md` and `Documentation/Production/ASSET_SOURCE_CANDIDATES_2026-12-25.json`.

## Historical archive evidence

The earlier intake pass indexed the archive central directories without wholesale extraction. One optimized split archive contained 1,607 entries, including a historical nested `DEAD-EARTH/` project and a separate web/FieldPlayer payload. Another project ZIP contained 887 entries, including a nested project snapshot and web content. Other packages contained nested model/texture bundles with incomplete licensing records.

The prior pass did **not** run full CRC/decompression validation, recursive nested-archive inspection or malware scanning. No archive contents were executed or promoted. Because the archives were unverified and not runtime dependencies, their staging binaries were removed from the current branch. The prior Git commits still contain the original blobs; this cleanup does not rewrite repository history.

## Duplicate project cleanup

The nested `DEAD-EARTH/` and `IMPORT_EXTRACTED/` trees were historical copies, not active build roots. Both have been removed from the current branch. The root Unity project remains canonical; its 43 `Assets/Resources/Models/*.bytes` payloads and metadata were not changed.

Archive extraction and whole-project import workflows that could recreate these trees were retired. Repository checks now fail if the deleted duplicate or bulk-intake roots return.

## Weapon variant dependency correction

Four weapon models were referenced by live `WeaponDefinition` assets, despite the prior quarantine note incorrectly describing all eight candidates as unused. The four referenced GLBs are now under `Assets/Resources/Models/Imported/Weapons/` and resolve through the existing `FieldModels` Resources loader:

- ViperSMG — SMG
- Breach12 — shotgun
- SentinelAR — alternate assault rifle
- Longwatch — precision rifle

The other four unreferenced variants were removed. The four retained models are acknowledged as low-poly transitional visuals, not final AAA-approved assets. Their replacement requires visual, material, grip/muzzle, LOD and Android acceptance before their resource mappings change.

## Non-destructive boundary

- Three licensed CC-BY source candidates and their attribution were retained.
- The 43 canonical `.bytes` model payloads, stable Unity metadata/GUIDs, Ajax identity, scenes, save IDs, mission/objective IDs, audio payloads and gameplay balance data were not deleted.
- No replacement character/weapon asset is claimed as generated or imported unless its binary and Unity reference are present.
- The four campaign weapon GLBs are the only retained members of the former low-poly weapon candidate set because their existing weapon definitions require four distinct silhouettes.
- Unity-generated folder/import metadata will be verified by the pinned Unity Editor; no new GUIDs were fabricated.
