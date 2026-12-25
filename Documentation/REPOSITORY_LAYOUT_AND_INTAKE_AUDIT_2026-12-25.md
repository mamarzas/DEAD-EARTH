# Repository layout and root-upload intake audit — 2026-12-25

## Scope and baseline

- Repository: `mamarzas/DEAD-EARTH`
- Base: `main` at `a9a27eda68ca7edcb9805f41e02716fc8b3bffb8`
- Canonical Unity project: repository-root `Assets/`, `Packages/`, `ProjectSettings/`
- Unity editor pin: `6000.7.1f1`

This pass preserves the 40 original loose root uploads and moves only three files with embedded CC-BY 4.0 source metadata into domain-specific `Assets/ArtSource/` folders. They are source-only candidates, not production prefabs or runtime dependencies.

## Root upload disposition

- Original uploads: **40** (20 archives/split parts, 5 GLBs, 15 PNGs; 305,218,668 bytes).
- Source-only candidates moved to `Assets/ArtSource/`: **3 CC-BY 4.0 GLBs**.
- Files remaining in `SourceIntake/2026-12-25/`: **37** (20 archives, 2 GLBs, 15 PNGs).
- All moved files retain their exact original Git blob SHA and byte size.
- Duplicate texture payload: `blacktail_ac_m_2@channels=B.png` and `blacktail_ac_m_2@channels=G.png` share SHA `f770bf97029465bbd62cbdbacd8a1ff0ef2a40de`; both are retained pending channel inspection.

### Source-only candidate decisions

| Asset | Canonical source location | Static GLB facts | Decision |
|---|---|---|---|
| Army Character 1 | `Assets/ArtSource/Characters/EnemyCandidates/ArmyCharacter1/` | 7 meshes, 9,878 vertices, ~9,761 triangles, 7 materials, no skin, no animations; bounds axis/scale unresolved | CC-BY attribution recorded. Candidate only; cannot enter enemy runtime until rig, Humanoid mapping, animation, axis/scale, UV/material and deformation checks pass. |
| Satellite panel computer | `Assets/ArtSource/RedBay/Props/SatellitePanelComputer/` | 3 meshes, 32,198 vertices, ~38,209 triangles, 2 materials, one animation named `01`; local bounds 62.892 × 34.370 × 6.832 units | CC-BY attribution recorded. Candidate only; unusually large bounds require scale/pivot review, then visual, collider, LOD and Android review. |
| Rockets Gun | `Assets/ArtSource/Weapons/Candidates/RocketsGun/` | 9 meshes, 76,960 vertices, ~133,486 triangles, 5 materials; local bounds 75.570 × 851.385 × 257.513 units | CC-BY attribution recorded. Candidate only; high triangle count and unusual bounds block runtime import pending optimization and weapon-contract review. |

No candidate was placed in a scene, added to `Landing.json`, added to the runtime Resources loader, or used to replace Ajax/Sentry/Warden.

### Remaining loose GLBs

- `blacktail.glb`: 4 meshes, ~24,503 triangles, one 8-joint skin, no animations. Internal mesh/node names include `RE4MAKE/BLACKTAIL_AC`; no creator, source URL or licence metadata was found. **Blocked from game use pending rights evidence.**
- `laser headphones.glb`: 3 meshes, ~10,956 triangles, one 3-joint skin, no animations and no licence/source metadata. Eleven similarly named loose PNGs are retained with it. **Quarantined: role and rights unverified.**

## Archive inventory and safety boundary

All 20 top-level ZIP/split archive indexes were inspected without extraction. The four optimized parts concatenate to a 72,878,395-byte ZIP with **1,607 entries**. Its central directory contains 108 GLB entries, 339 OGGs, 163 PNGs and 231 JPGs, alongside a full nested `DEAD-EARTH/` snapshot and a separate `public/` / FieldPlayer tree. It is a historical project snapshot, not a clean asset pack; it must not be merged over the canonical root.

The separate `dead-earth-game-development (1).zip` contains **887 entries**, including 638 under `DEAD-EARTH/` and a separate web/FieldPlayer payload. It is also a historical snapshot, not a safe project overlay.

`تست زیپ.zip` contains seven nested archives: UTCM POV, T-90M, TSM 2.1 Foot, TSM 2.1 Bottom, Transmission Impossible, Sunglasses and Rocket 2. Their source licences and intended game roles remain unverified. Several other archives contain nested archives or loose GLB/texture pairs without creator/licence notices.

The top-level central-directory metadata checks found no absolute/traversal paths, symlink flags or encrypted-entry flags in the indexed entries. **This is not a CRC/integrity pass.** Nested archive contents were not recursively extracted, no malware scan was run, and compressed payloads were not executed. Keep all such content quarantined.

### Archive disposition summary

| Package group | Findings | Decision |
|---|---|---|
| Ajax_new.zip | 16 entries; one `public/models/soldier_lite.glb` (5,592,472 bytes) plus React/Vite preview source | Keep archive intact. AjaxMedium is a documented source candidate, but binary extraction/prefab bake remains pending source-rights and Unity validation. Never import the preview app into Unity. |
| bottle / drone-head / keyboard / locker / med-table / motorola / headphones / security-camera | GLB and texture packages; several have no embedded creator/licence metadata | Quarantine until exact source pages/licences and visual/gameplay fit are established. |
| gun / centurion / office-chair | Nested ZIP/OBJ packages and textures | Quarantine; nested contents and provenance not validated. |
| Half-Life 2 clock / Silent Hill camera | Names identify third-party franchise-derived content; no licence evidence | Block from game use pending explicit rights. |
| T-90M and other seven nested test packages | Nested source packages, no licence proof in outer archive | Quarantine pending per-package provenance and import review. |
| Full project ZIP and optimized split ZIP | Duplicate project snapshots, web/FieldPlayer payload and many mirrored GLBs/audio files | Retain as historical recovery material only; never wholesale-merge. |

## Canonical project data/dependency audit

Static inventory of the canonical root project:

| Area | Current repository evidence |
|---|---|
| Unity project | Root `Assets/`, `Packages/`, `ProjectSettings/`; Unity pin `6000.7.1f1`; URP 17.7.0; glTFast 6.21.0 |
| Canonical Assets | 935 tracked files; 43 custom `.bytes` model payloads; 8 imported weapon GLBs; 16 scenes; 3 prefab assets |
| Unity metadata | 469 tracked `.meta` files; one core source file lacks its `.meta`: `Assets/Editor/RedBayModularPropKitImporter.cs` |
| Project reproducibility | `Packages/packages-lock.json` and `ProjectSettings/ProjectSettings.asset` are absent; do not fabricate them |
| Chapter 01 world data | `Landing.json`: 1,703 props across 18 kinds, 13 targets, 17 enemy spawn entries; all referenced model keys resolve to current `.bytes` or imported weapon model inventory |
| Enemy visual diversity | The 17 spawn entries use only two unique model keys: `Sentry` and `Warden` |
| Campaign scenes | 16 scene files: MainMenu plus 15 mission scene files; product truth remains that only 01-01 through 01-03 are connected to playable campaign flow |
| Audio | Manifest has 137 entries; 113 OGG files exist under `Assets/Resources/Audio/`; 8 manifest resource paths do not resolve to a tracked audio file |
| Existing automated gates | `unity-ci.yml` runs Python tests, campaign director validation, audio/loot validation, mission scene/layout validation, world-scale validation, Unity structure/GUID audit and repository readiness checks |

### Audio paths that currently do not resolve

`et_echo_trace_pulse`, `et_radio_carrier_lost`, `et_three_impulse`, `int_evidence_seal`, `m_quarantine_gate`, `m_relay_power_on`, `mus_blacktide_pressure`, `mus_three_impulses`.

Do not fill these with silent clips or arbitrary placeholders. Resolve them to approved source audio or revise the manifest and its callers together. Existing audio acceptance must include audible attack/release, click-free ends, loop-seam testing, 48 kHz source verification, bus routing, spatial settings and human listening.

## Required static and Editor checks

The repository already contains targeted validators:
- `scripts/audit_unity_structure.py` — duplicate GUIDs, missing core `.meta`, build-scene GUID/path integrity, serialized script GUID references, historical project warnings and missing Unity-generated project files.
- `scripts/validate_campaign_director_scripts.py` — campaign director data contracts.
- `scripts/validate_campaign_mission_scenes.py` — mission scene/layout consistency.
- `scripts/validate_campaign_world_scale.py` — world dimensions and coordinate mapping.
- `scripts/validate_audio_loot_design.py` — audio manifest and loot catalogue.
- `scripts/validate_cinematic_asset_manifest.py` — cinematic asset manifest.

These validators are wired into `.github/workflows/unity-ci.yml`; their result for this updated branch must be read from the fresh PR workflow run. No Unity Editor import/compile, EditMode/PlayMode execution, Android build, visual review, audio listening or physical-device profiling is claimed here.

## Non-destructive boundaries

- No gameplay code, scenes, prefabs, save data, stable mission IDs, mission progression or existing model payloads were changed.
- No new asset has been connected to runtime or scene placement.
- No archive was extracted or executed.
- No Unity `.meta` GUID or generated project settings file was fabricated.
- Nested historical projects and FieldPlayer remain outside the canonical game runtime.
