# DEAD-EARTH — Weapon and combat-item asset selection

**Audit date:** 2026-12-29  
**Target:** Unity 6000.7.1f1, URP 17.7.0, offline single-player Android  
**Visual direction:** grounded, worn, contemporary paramilitary equipment for the coastal/forest survival thriller; no sci-fi silhouettes, toy proportions or arcade loot presentation.

## Selection result

The six existing firearm identities are kept. Their gameplay IDs, damage, firing modes, RPM, magazine sizes, reloads, ranges, weights, recoil, progression gates and save compatibility are not re-authored by this art intake.

| Existing project ID | Selected visual | Source author | License | Source detail |
|---|---|---|---|---|
| K9 | SIG M17 service pistol | paxantriu | CC BY 4.0 | 4K Base Color / Normal / Metallic-Roughness; body, magazine, slide and trigger are separate nodes |
| AR4 | M4A1 carbine | Firewarden | CC BY 4.0 | 4K PBR set; body, bolt, charging handle, rear sight, magazine, trigger and stock are separate nodes |
| SentinelAR | AK-12 | ICEDICE | CC BY 4.0 | 4K PBR set; body, bolt, magazine and trigger are separate nodes |
| ViperSMG | SIG MPX | DU1701 | CC BY 4.0 | 4K PBR set; body, bolt carrier, charging handle, rear sight, magazine and trigger are separate nodes |
| Breach12 | Benelli M4 / M1014 | Se_Oscar_Ya | CC BY 4.0 | Three material sets with 4K maps; bolt and trigger are separate nodes |
| Longwatch | M2010 ESR bolt-action rifle | TMC (own work) | CC0 1.0 | 4K Albedo / Normal / ORM; bolt, magazine and trigger are separate nodes |
| CombatKnife | Clip-point field combat knife | TMC (own work) | CC0 1.0 | 4K texture set; separately modeled grip, ribs, guard, ricasso, blade and pommel |
| FragGrenade | Compact fragmentation grenade | TMC (own work) | CC0 1.0 | 4K texture set; body seam, band, fuze, spoon, split pin and pull ring are separate nodes |
| SmokeGrenade | Modern smoke grenade | TMC (own work) | CC0 1.0 | 4K texture set; vent ports, fuze, spoon, split pin and pull ring are modeled separately |
| FlashGrenade | Modern flashbang | TMC (own work) | CC0 1.0 | 4K texture set; split pin and pull ring are separate nodes |

The exact mesh counts, triangle counts, imported node names, per-map SHA-256 values, source sizes, output sizes and runtime texture checks are generated in `WEAPON_ASSET_IMPORT_MANIFEST.json` by the pinned intake script. The manifest is the source of truth for measured values; this document does not estimate them.

## Source and rights

The selected models are bundled in [zees-games/fc-weapons](https://github.com/zees-games/fc-weapons), pinned to commit `7c5f6917fe050211ab05974baa646a0cf0bbe113`. This is not a single blanket license: the individual firearm models above are attributed under CC BY 4.0, while the M2010, knife and three grenade models are explicitly listed as TMC own work under CC0 1.0. The pack's MIT code license is **not** used as a substitute for the per-model asset licenses.

Per-creator source URLs and license notices are preserved in:
- `Assets/Resources/ArtCredits/WeaponAssets.txt` for inclusion in the project's shipped resource content;
- `Documentation/Production/WEAPON_ASSET_IMPORT_MANIFEST.json` for machine-readable provenance, modifications and SHA-256 checksums;
- the per-model attribution below.

CC BY 4.0 source pages:
- M17 — [paxantriu](https://sketchfab.com/3d-models/sig-sauer-m17-standart-upgrade-ee895b5045914472bf31d4fc7043e390)
- M4A1 — [Firewarden](https://sketchfab.com/3d-models/m4a1-40d8ef818c7549a896371cbb1f64fec6)
- AK-12 — [ICEDICE](https://sketchfab.com/3d-models/ak-12-low-poly-game-ready-4k-hd-pbr-2773c2d8528241488e8e384cd151c41e)
- SIG MPX — [DU1701](https://sketchfab.com/3d-models/low-poly-sig-sauer-mpx-f463e09df70f4aa39bb896ede6af3cda)
- Benelli M4 / M1014 — [Se_Oscar_Ya](https://sketchfab.com/3d-models/benelli-m4-7f88ac8b30084142b74443bfd173b33d)

CC0 models:
- M2010 ESR, CombatKnife, FragGrenade, SmokeGrenade and FlashGrenade — TMC own-work entries in the pinned [FC Weapons credits ledger](https://github.com/zees-games/fc-weapons/blob/7c5f6917fe050211ab05974baa646a0cf0bbe113/CREDITS.md).

## Texture and Android policy

The upstream runtime GLBs contain compact embedded maps, while the pack's corresponding `originals/fc_weapons/models` source textures are native 4096×4096. The intake script replaces image payloads by material-name mapping where possible; for the M1014 and the unlabelled knife/grenade maps, it uses a one-to-one minimum-error image assignment against the embedded source maps and fails instead of guessing when no match is sufficiently close.

Two outputs are produced per model:
- **4K source master:** `Assets/ArtSource/Weapons/Source/<ID>_4K.glb.bytes`. It retains the full-resolution 4096×4096 maps and is not placed under Resources.
- **2K runtime GLB:** `Assets/Resources/Models/Imported/Weapons/<ID>.glb` or `Assets/Resources/Models/Imported/CombatItems/<ID>.glb`. This is a high-quality Lanczos 2048×2048 derivative for the Android runtime path.

The 4K master is kept for future close-up/desktop work and regeneration; the 2K derivative avoids shipping all ten assets with multiple uncompressed 4K material maps into the mobile runtime. Runtime compression, GPU texture residency and device-specific texture override remain Unity/Android profiling gates.

## Runtime integration

- Weapon IDs remain `K9`, `AR4`, `ViperSMG`, `Breach12`, `SentinelAR` and `Longwatch`.
- K9 and AR4 resolve by their stable IDs. The other four WeaponDefinition assets now set `visualModelName` to their unchanged stable ID.
- The imported models are still resolved by `FieldModels.Spawn` through the canonical Resources path.
- Firearm models use the upstream grip-origin/metre coordinate convention. The import inserts a `Muzzle` transform using the front-most geometry bounds, so `WeaponController` can bind its muzzle-dependent presentation/feedback without inventing a muzzle offset.
- Separate nodes for slides, bolts, charging handles, triggers, stocks, magazines, fuze spoons and pins are retained for future event-driven animation. The imported GLBs do **not** contain skin rigs or animation clips; do not describe them as rigged.
- Combat items resolve through the additive `Models/Imported/CombatItems` branch in `FieldModels.Spawn`.

## Explicitly not claimed as complete

This is a licensed visual-asset replacement and Resources integration, not a finished firearm-combat overhaul. The intake does not author skeletal rigs, reload/fire animation clips, knife attacks, grenade throw/fuse/damage logic, smoke/flash VFX, collision/physics, mesh LODs, or audio. These require their own vertically integrated production tasks with the existing animation/audio/AI/survival owners.

The new Editor tests check Resources resolution, muzzle markers and selected mechanical nodes. Python repository validation checks GLB structure, 4K source maps, 2K runtime maps, provenance and stable weapon mappings. Unity ScriptedImporter/Editor compilation, PlayMode, shoulder-camera grip/orientation review, PBR response, generated `.meta` files, Android IL2CPP, target-device memory/frame-time and thermal profiling remain separate gates. No visual or Android sign-off is claimed before those tests have actually run.

## Search and rejected alternatives

The search screened a few hundred search-result records across GitHub repository/code queries and asset-library listings. Duplicate forks, repeated mirrors and irrelevant code repositories were not counted as independent assets. It would be inaccurate to claim that 200–300 different repositories had each been fully downloaded and license-audited; only the shortlisted sources below received deeper review.

- [Touhid-HZ/shooter-asset-library](https://github.com/Touhid-HZ/shooter-asset-library): legitimate CC0 Kenney/Quaternius provenance, but its selected weapon silhouettes are low-poly transitional assets and not an upgrade over the desired texture/detail bar.
- [zuujis-cc0/polyhaven-models-weapons](https://github.com/zuujis-cc0/polyhaven-models-weapons): CC0 source mirror; fewer contemporary tactical models for the exact six project roles.
- [petroulacl/fps-asset-kit](https://github.com/petroulacl/fps-asset-kit): large archive, but the inspected weapon content is flat-shaded/stylized and misses the project's realistic visual direction.
- [OctavianTocan/Low-Poly-Shooter-Pack](https://github.com/OctavianTocan/Low-Poly-Shooter-Pack): explicitly low-poly and too small to replace the current models.
- [LPmitCrush/fpsWeaponPack](https://github.com/LPmitCrush/fpsWeaponPack), [tianzhongrongzhi1-wq/weapons_pack](https://github.com/tianzhongrongzhi1-wq/weapons_pack) and [lamkavan/Thompson_3D_Model](https://github.com/lamkavan/Thompson_3D_Model): not promoted because asset-by-asset redistribution rights, consistent PBR provenance and/or Unity-ready structure were not established to the same confidence.
- Poly Haven service-pistol / bolt-action models were considered as CC0 fallbacks, but their style/era and static presentation were less suitable than the M17/M2010 options.
- Higher-detail Sketchfab candidates such as a rigged M150 sniper and Haenel RS-8 were not imported because their public Download API requires authenticated account access. No login, token or access-control bypass was attempted. Free Standard assets were excluded when their redistribution terms did not permit embedding the model as a project asset.

The selection is quality- and provenance-led, not a first-result import: the chosen models have distinct creators, multiple independent CC BY/CC0 sources within the audited asset ledger, native 4K source maps, useful mechanical part separation and a reproducible 2K Android derivative.
