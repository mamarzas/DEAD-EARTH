# DEAD-EARTH — Enemy Model and License Audit

**Audit date:** 2026-12-26 (roster reconciled after the 2026-12-26 Chapter 01 encounter expansion)  
**Unity version:** 6000.7.1f1  
**Scope:** the canonical Unity project at the repository root. `FieldPlayer/`, `IMPORT_EXTRACTED/`, nested historical project copies and archive files are not counted as active Unity runtime content.

## Findings

### Repository structure and rights

- `README.md` is present and identifies the root `Assets/`, `Packages/` and `ProjectSettings/` folders as the canonical Unity project.
- No root-level `LICENSE`, `LICENCE` or `COPYING` file is present. GitHub also reports no repository license. The project therefore has **no detected repo-wide open-source license**. Do not assume the whole game can be copied, modified or redistributed just because selected third-party folders contain CC0 assets.
- Existing asset-specific notices remain separate: `Assets/GameArt/CC0ShooterLibrary/README.md` declares CC0 1.0 for that collection, and `Documentation/ThirdPartyLicenses/ModKit-CC0-1.0.txt` records the ModKit source license. Those notices apply only to their identified assets, not to the full repository.
- This audit intentionally does not add a root `LICENSE`; choosing a license for the original game code, story, art and other project content is an owner decision.

### Active Chapter 01 enemy inventory

| Measure | Verified count | Meaning |
|---|---:|---|
| Runtime enemy spawn entries | 17 | Authored patrol-presence entries in `Assets/Resources/Landing.json`; not unique enemy characters |
| Unique model keys used by those entries | 2 | `Sentry` and `Warden` |
| Enemy prefabs | 2 | `Sentry.prefab` and `Warden.prefab` |
| Enemy model payload files | 4 | `Sentry`, `SentryMobile`, `Warden` and `WardenMobile` `.bytes` payloads |
| Distinct enemy character families | **2** | Mobile payloads are platform variants, not extra characters |
| Missing model payloads referenced by Chapter 01 | 0 | Both runtime model keys resolve to existing payloads |
| Target gap against 20 unique models | **18** | The current runtime roster does not meet the requested target |

The 17 patrol-presence entries still use only two model keys, `Sentry` and `Warden`; the expansion added encounter placements and gating, not seven new enemy character families. The repository also contains 43 custom `.bytes` model payloads in `Assets/Resources/Models/`. These are not 43 enemy characters. The additional standard model files in the canonical Unity `Assets/` tree are environment-oriented assets; they must not be added to the enemy-character count.

### Existing 20-model intake is not a completed import

`.github/workflows/acquire-enemy-assets.yml` describes an intake of 20 CC0 GLB source models (16 creature/enemy candidates and four humanoid/robot bases). However, `Assets/ThirdParty/EnemyLibrary/Source/` is absent from the current tree, so those files are **not staged in the repository and are not part of the Unity project**. The workflow must be run separately to create a review branch and pull request.

The existing source selection is explicitly stylized/low-poly. It can support prototypes, but it does not satisfy the grounded semi-realistic visual target by itself. Do not report those 20 candidates as imported, rigged, animated, wired to prefabs, or production-ready.

### Runtime compatibility gate

The current `FieldModels` runtime path reads a project-specific GLB-derived `.bytes` payload. A new `.glb` or `.fbx` file placed in a folder is not automatically a working enemy character. Before a new character can be counted as integrated, it needs a verified import path, skeleton/skin-weight inspection, scale and orientation checks, working animation clips, a tested prefab, and a Chapter 01 runtime check. Keep original source files and their license records separate from converted Unity payloads.

## Source and license guidance

These are references for future **character animation and environment materials**, not a record of files imported by this audit:

- **Adobe Mixamo:** Adobe's FAQ says Mixamo characters and animations can be used royalty-free in personal, commercial and non-profit projects, including games. Confirm the current Adobe terms for the actual downloaded item before accepting it into the project: https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html
- **Poly Haven:** its asset license page states that its HDRIs, textures and 3D models are CC0 1.0: https://polyhaven.com/license
- **ambientCG:** its license page states that downloadable assets are CC0 1.0, including commercial use: https://docs.ambientcg.com/license/

For every future asset, record the exact asset page, original creator, source URL, file format, license identifier/version, attribution text (if required), download date, local path and SHA-256 checksum. A site-wide license statement is not a substitute for checking the specific pack's notices and provenance.

## Automation added with this audit

`scripts/audit_enemy_assets.py` reports runtime spawn count, unique model keys, enemy prefabs, enemy payload files, format counts, unresolved runtime references, root-level license presence and whether the documented third-party intake has actually been staged. It scopes its scan to the canonical `Assets/` tree and does not count the exporter mirror or historical copies.

The audit treats the target of 20 as a reportable production gap rather than a CI failure. Use `--fail-below-target` only when the project owner deliberately wants the pipeline to block until that roster exists. Unit tests verify that mobile payloads and repeated spawn entries are not miscounted as distinct enemy characters.

## Verification boundary

- Static audit logic: covered by Python unit tests.
- Repository inventory: manually cross-checked against the Git tree, `Landing.json`, enemy prefab paths and current license files on 2026-12-20.
- Unity import, rigging, animation, scene execution, Android packaging, visual quality and device performance: **not verified by this audit**. The repository's existing Unity CI readiness gates remain authoritative for those checks.
- No existing gameplay asset or prefab was deleted or overwritten.
