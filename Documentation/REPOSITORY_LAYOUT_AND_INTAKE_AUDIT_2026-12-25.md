# Repository layout and root-upload intake audit — 2026-12-25

## Scope and baseline

- Repository: `mamarzas/DEAD-EARTH`
- Base: `main` at `a9a27eda68ca7edcb9805f41e02716fc8b3bffb8`
- Canonical Unity project: repository-root `Assets/`, `Packages/`, `ProjectSettings/`
- Unity editor pin: `6000.7.1f1` (from the canonical project version file)

This change is a non-destructive organization pass. It relocates loose root-level source uploads into `SourceIntake/2026-12-25/` while preserving each original Git blob byte-for-byte. It does not merge historical projects, extract archives, create Unity metadata, alter gameplay data, or promote candidates into runtime folders.

## Findings

| Finding | Evidence | Decision |
|---|---|---|
| Canonical Unity project is already at repository root | `README.md` and `AGENTS.md` | Preserve root `Assets/`, `Packages/`, `ProjectSettings/` as the only active project. |
| Two nested project copies remain | `DEAD-EARTH/` and `IMPORT_EXTRACTED/DEAD-EARTH/` | Retain as historical reference only. Do not merge or delete them in this pass. |
| Loose uploads were mixed into repository root | 40 files: 20 archives/split parts, 5 GLBs, 15 PNGs | Move to top-level `SourceIntake/`, outside Unity's `Assets/`, without changing blob content. |
| One texture payload is duplicated under two names | `blacktail_ac_m_2@channels=B.png` and `blacktail_ac_m_2@channels=G.png` share Git blob SHA `f770bf97029465bbd62cbdbacd8a1ff0ef2a40de` | Preserve both names. Flag for channel/texture review; do not deduplicate automatically. |
| Split archive set is present | `dead-earth-game-development-optimized.zip-1.part01` and `.part02`–`.part04` | Preserve each part unchanged. Completeness, ordering, archive integrity and extraction safety are not certified. |
| Unity-generated files remain absent | `Packages/packages-lock.json` and `ProjectSettings/ProjectSettings.asset` are absent from the canonical tree | Do not fabricate them. Generate/review with the pinned Unity Editor when the licensed Editor environment is available. |

## Staged inventory

- Total staged files: **40**
- Archives and split parts: **20**
- Loose GLB candidates: **5**
- Loose PNG candidates: **15**
- Total staged bytes: **305,218,668**
- Original Git blob hashes and byte sizes: recorded per file in `SourceIntake/2026-12-25/INTAKE_MANIFEST.json`.

Every entry is marked `QUARANTINED_UNREVIEWED`: licence `UNVERIFIED`, provenance `UNKNOWN`, technical validation `NOT_RUN`, Unity metadata not generated, and runtime integration `NOT_CONNECTED`.

## Boundaries preserved

- No edits to canonical Unity scripts, scenes, prefabs, save data, mission IDs, GUIDs or approved model payloads.
- No wholesale copy/merge of either nested historical project.
- No extraction or execution of any archive or third-party import workflow.
- No attempt to infer that a filename proves an asset's game role, source, licence or technical suitability.
- No Unity Editor, PlayMode, Android, device, visual or performance verification is claimed.

## Next acceptance sequence

1. Resolve source URL, creator, licence and redistribution status for every package.
2. Inspect archives in an isolated environment under the repository's archive-security policy.
3. Verify SHA-256, model/texture references, topology, UVs, scale, rigging, materials and texture channel semantics.
4. Run the approved import pipeline in Unity `6000.7.1f1`; let Unity create metadata.
5. Review visual placement and runtime dependencies before promotion from intake to production.
6. Keep EditMode/PlayMode, Android and physical-device verification at the end of the project as previously directed.
