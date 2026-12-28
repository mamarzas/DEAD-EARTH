# DEAD-EARTH — Enemy Model, Character Roster and License Audit

**Evidence snapshot:** 2026-12-28  
**Audited ref:** `main` at `7048224f40ee3e86c2d6ef436e599c29320c293a`  
**Unity version:** 6000.7.1f1  
**Scope:** repository-root Unity project and its authored runtime data. Counts below are separate measures and must not be added together.

## 1. Verified inventory

| Measure | Count | What it means | What it does not mean |
|---|---:|---|---|
| Chapter 01 enemy-presence entries | **50** | Spawn/patrol entries across mission 01-01, 01-02 and 01-03 | 50 unique enemy characters |
| Chapter 01 enemy profile records | **50** | Authored identity/behavior profile records in `EnemyProfiles/Chapter01.json` | 50 unique meshes or prefabs |
| Runtime model keys | **2** | `Sentry`, `Warden` | A broad unique character roster |
| Runtime model families | **2** | Sentry and Warden families | Mobile payload variants as extra characters |
| Character expansion catalogue entries | **34** | Authored design/archetype records | 34 generated, imported or accepted models |
| BLACKTIDE / SURVIVORS / INFECTED catalogue split | **20 / 7 / 7** | Faction allocation in the design catalogue | Runtime faction population |
| Catalogue asset states | **1 / 33** | One `candidate_exists_needs_review`, 33 `design_ready_model_not_generated` | Any approved production character |

The 50-presence count is derived from 17 entries in `Assets/Resources/Landing.json` plus 33 entries in the `01-02` and `01-03` mission layouts in `Assets/Resources/Campaign/MissionLayouts.json`. All three datasets currently use the same two runtime model keys. The profile file contains 50 records and uses only the Sentry/Warden portrait resources.

## 2. Interpretation and production truth

- Encounter density and profile authoring have expanded substantially: the first three Chapter 01 missions contain 50 authored enemy appearances and 50 profile records.
- Character-model diversity has **not** expanded at the same rate. The active runtime roster remains two model families.
- The 34-entry character catalogue is valuable authored production data: identity, faction, role, visual direction, narrative fields and generation prompts. It is not a model inventory.
- One catalogue entry is labelled as having an existing candidate that still needs review. The other 33 explicitly say the model has not been generated. No candidate is automatically accepted because a reference ID or prompt exists.
- A profile, spawn entry, archetype record, external model candidate, imported source mesh, Unity prefab and device-approved character are distinct production states. Report each separately.

## 3. Model acceptance gate

A new enemy family may be counted as runtime-integrated only after all applicable evidence is present:

1. Source asset exists in the repository or an approved immutable source location.
2. Creator, exact source URL, license/version, attribution and redistribution rights are recorded.
3. Mesh topology, scale, orientation, normals, UVs, material maps and texture budgets are reviewed.
4. Humanoid/Generic rig mapping, skin weights, bind pose and animation clips are verified in Unity.
5. Import settings, LODs, colliders, materials and mobile compression are configured.
6. A stable prefab and runtime model key resolve through the project's actual loading path.
7. Chapter 01 scene/encounter behavior is exercised in Unity PlayMode.
8. Android device visual, animation, memory and performance checks are recorded.

Until then, retain the asset in its current candidate/design state and do not increase the runtime character count.

## 4. Repository rights

- No root-level `LICENSE`, `LICENCE` or `COPYING` file is present in the audited tree; GitHub reports no repository license. The project therefore has no detected repository-wide open-source license.
- Third-party notices such as `Assets/GameArt/CC0ShooterLibrary/README.md` and `Documentation/ThirdPartyLicenses/ModKit-CC0-1.0.txt` apply only to the assets they identify. They do not license the entire game, story, code or art.
- Do not add a root project license without the owner's explicit licensing decision.
- For each future asset, record the exact asset page, creator, source URL, format, license identifier/version, attribution, download date, local path and SHA-256.

## 5. Automation and limitations

`scripts/audit_enemy_assets.py` is a static repository/data audit. It can count files, spawn entries, runtime keys, profile records and unresolved references. It does not import models, inspect rig quality, validate animation, prove prefab behavior, run Unity scenes or measure Android performance.

The current CI workflow invokes the audit with a five-presence threshold and a twenty-archetype catalogue target. These are separate policy thresholds; they do not change the observed runtime model-family count. The current main CI run (52195627283) failed during Git LFS checkout before the audit executed. The last successful static run inspected for this snapshot is 52058627177 on commit `60757dc52d55`; it is historical evidence, not a pass for current main.

## 6. Next production priority

The highest-value gap is not adding more spawn placements or profile records. It is converting the authored 34-character catalogue into a small, technically diverse, licensed and visually approved set of actual runtime character families, then validating rigs, animation, materials, prefabs and Android budgets. A smaller accepted roster is preferable to inflating counts with ungenerated designs.
