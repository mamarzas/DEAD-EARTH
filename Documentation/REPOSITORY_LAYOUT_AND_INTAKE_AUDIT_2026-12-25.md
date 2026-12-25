# Repository layout and root-upload intake audit — 2026-12-25

## Scope

- Repository: mamarzas/DEAD-EARTH
- Canonical project: repository-root Assets/, Packages/, ProjectSettings/
- Unity editor pin: 6000.7.1f1
- Baseline: a9a27eda68ca7edcb9805f41e02716fc8b3bffb8

## Root upload disposition

- Original loose uploads: **40** (20 archives/split parts, 5 GLBs, 15 PNGs; 305,218,668 bytes).
- Three GLBs with embedded Sketchfab CC-BY 4.0 metadata were moved byte-for-byte into domain-specific Assets/ArtSource/ folders.
- Remaining quarantine: **37** files (20 archives, 2 GLBs, 15 PNGs).
- All 40 original Git blob payloads are preserved; the three moved models retain their original Git blob SHAs and sizes.
- Duplicate texture payload: blacktail_ac_m_2@channels=B.png and blacktail_ac_m_2@channels=G.png share Git blob SHA f770bf97029465bbd62cbdbacd8a1ff0ef2a40de; both names are retained pending channel inspection.

## Domain source locations

| Source | Destination | Review state |
|---|---|---|
| Army Character 1 | Assets/ArtSource/Characters/ExternalUnreviewed/ArmyCharacter1/ | CC-BY attribution recorded; no rig/animation, axis/scale and art-direction fit unverified. Not a BLACKTIDE replacement. |
| Satellite panel computer | Assets/ArtSource/RedBay/Props/SatellitePanelComputer/ | CC-BY attribution recorded; bounds are unusually large and animation/pivot/visual/collider/LOD remain unreviewed. |
| Rockets Gun | Assets/ArtSource/Weapons/Candidates/RocketsGun/ | CC-BY attribution recorded; ~133,486 triangles and very large bounds require scale and Android optimization. |

The purpose-built BLACKTIDE Scout candidate is available in the connected Creations3D workspace (model ID 3ceebz4plbPjduTH5IrB, 17,914 triangles, 1.82 m, 364,588 bytes). Its model metadata is ready, but the binary is not present in the repository. It remains the primary character candidate; the generic Army Character 1 upload is not a substitute.

No candidate is in Assets/Resources/, prefab-baked, placed in a scene, added to Landing.json, or connected to runtime. Unity must generate all missing .meta files.

## Remaining loose GLBs

- blacktail.glb: internal names include RE4MAKE/BLACKTAIL_AC; no creator/source/licence metadata. Blocked pending rights evidence.
- laser headphones.glb: no creator/source/licence metadata; eleven loose PNGs appear related by material/image names. Quarantined pending rights and project-role review.

## Archive inventory

All 20 top-level ZIP/split archive indexes were inspected without extraction. The four optimized parts concatenate to a 72,878,395-byte ZIP with **1,607 entries**, including 108 GLBs, 339 OGGs, 163 PNGs and 231 JPGs. It contains a historical DEAD-EARTH/ project tree and a separate public/ / FieldPlayer tree; it is not a clean asset pack.

The separate dead-earth-game-development (1).zip contains **887 entries**, including 638 under DEAD-EARTH/ and a separate web/FieldPlayer payload. It is another historical snapshot, not a safe project overlay.

تست زیپ.zip contains seven nested packages: UTCM POV, T-90M, TSM 2.1 Foot, TSM 2.1 Bottom, Transmission Impossible, Sunglasses and Rocket 2. Their licences and roles remain unverified. Other packages contain nested ZIP/OBJ files or GLB/texture pairs without creator/licence notices.

Top-level central-directory metadata revealed no absolute/traversal paths, symlink flags or encrypted-entry flags in indexed entries. **CRC/decompression, recursive nested-archive inspection and malware scanning were not run.** No archive was extracted or executed. Full project archives remain recovery material and must never be wholesale-merged over root Assets/.

## Related audits

The detailed campaign, model, audio and Unity metadata findings are recorded in Documentation/Production/REPOSITORY_DATA_DEPENDENCY_AUDIT_2026-12-25.md. Asset source attributions are recorded in Documentation/ThirdPartyLicenses/CC-BY-4.0-Attributions.md.

## Non-destructive boundary

- No gameplay code, scenes, prefabs, save data, stable mission IDs or existing model payloads changed.
- No unlicensed/IP-unclear asset was promoted.
- No Unity .meta, packages-lock.json or generated ProjectSettings file was fabricated.
