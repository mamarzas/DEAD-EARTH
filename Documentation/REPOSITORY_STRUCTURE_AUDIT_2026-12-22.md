# DEAD-EARTH — Repository Structure & Runtime Ownership Audit

**Audit date:** 2026-12-22  
**Audited base:** `main` at `dae9ba450f9ffed6b2c394328f407634cf602c74`  
**Working branch:** `chore/architecture-hardening-dec-2026`  
**Canonical Unity root:** repository-root `Assets/`, `Packages/`, `ProjectSettings/`

## What changed in this pass

1. Removed the malformed root-level nested path whose directory name contained a full GitHub Actions workflow and whose leaf was `extract-zip.yml`. It was not a workflow under `.github/workflows/`; its embedded script extracted a ZIP into the repository and then ran `git add -A` and `git push` with write permission. The normal named archive workflows under `.github/workflows/` were left intact.
2. Removed `Assets/Scripts/Characters/AbstractEnemyBrain.cs` and its `.meta` from the canonical Unity project. It was an unreferenced, three-state Idle/Pursue/Return prototype. The active `EnemyCombatBrain` already owns the real patrol, suspicion, investigation, search, engagement, death, acoustic hearing and squad-coordination path. No serialized component reference to the removed script GUID was found in the repository's indexed content. The historical project copies were not modified.
3. Added a structural audit to catch duplicate Unity GUIDs, missing metadata on core Unity files, broken scene paths/GUIDs in `EditorBuildSettings.asset`, suspicious root entries and unresolved script GUIDs that require Editor review.
4. Fixed a spatial-audio ownership bug: attached looping 3D voices now retain their local offset and follow a moving emitter, while one-shot sounds remain at the world position where they were emitted. Added a PlayMode regression test and a static contract so this distinction cannot silently regress.
5. Added isolated Python tests for duplicate GUID detection, missing core metadata, scene GUID mismatches and a valid build-scene contract.

## Findings — keep versus remove

| Item | Finding | Decision |
|---|---|---|
| Root-level malformed ZIP workflow path | Misplaced workflow text embedded in a directory path; broad extraction and `git add -A` / push behavior | Removed from the canonical branch |
| `AbstractEnemyBrain` | Superseded pursuit-only AI; no canonical scene/prefab/code reference found | Removed from root Unity project |
| `EnemyCombatBrain` | Authoritative tactical AI with perception, investigation/search and combat lifecycle | Keep; continue integration and PlayMode coverage |
| `QuestJournal` | Generic side-quest module; not part of the current chapter progression bootstrap. `CampaignDirector` is the authoritative campaign owner | Keep dormant; do not mirror campaign objectives into it. Activate only for distinct optional side quests with their own save contract |
| `DialogueRunner` / `DialogueNode` | Reusable branching dialogue graph; not yet the Chapter 01 campaign presentation owner | Keep as an extension point; do not create a second campaign-state owner |
| ZIP archives and split archive parts | Source/recovery material used by archive audit/import processes | Retain until provenance and every consumer are formally retired |
| `DEAD-EARTH/` and `IMPORT_EXTRACTED/DEAD-EARTH/` | Historical duplicate project trees; not canonical Unity roots | Retain as references; never merge wholesale over root `Assets/` |
| Assets without `.meta` | 41 Unity payloads in the audited root snapshot: 23 GLB, 17 FBX and one JSON layout. One adjacent README also has no `.meta`, which is normal for documentation. | Preserve payloads. Let the pinned Unity Editor generate missing import metadata, inspect GUIDs/importer settings and commit the results; this script never invents Unity GUIDs |

## Structural validation contract

Run locally from the repository root:

```bash
python scripts/audit_unity_structure.py
python -m unittest discover -s scripts/tests -p "test_*.py" -v
python scripts/validate_repo.py
```

The structural audit is intentionally conservative:
- Duplicate GUIDs, missing stable metadata on C# / scenes / prefabs / ScriptableObject-like assets, and build-scene GUID mismatches fail.
- Missing metadata on imported payloads is reported, not automatically repaired. A generated GUID must be created by the actual Unity importer and reviewed.
- Script GUIDs outside the root `Assets/` index are warnings because they may belong to installed Unity packages. The Unity Editor remains the authority for package script resolution.
- Historical duplicate roots are warnings, not destructive cleanup targets.

## Remaining production gaps — no false completion claims

### P0 — Native Unity project reproducibility
- `Packages/packages-lock.json` is absent.
- `ProjectSettings/ProjectSettings.asset` is absent.
- The package manifest and Editor pin exist, but a clean pinned-Editor import/compile remains unverified.

### P0 — Executable game validation
- Latest main CI run `50928897490` passed repository-level static checks.
- Unity EditMode/PlayMode execution and Android development packaging were skipped because the Unity license and generated project prerequisites were unavailable.
- Physical Android testing, touch lifecycle, audio routing, frame-time, memory and thermal profiling remain unverified.

### P1 — Feature ownership and wiring
- `CampaignDirector` remains the single campaign-progress owner. `QuestJournal` must not duplicate it.
- `DialogueRunner` is not a substitute for wiring the authored campaign dialogue triggers and their actual presentation layer.
- Inventory, item economy, weapon progression, checkpoint recovery and save data need end-to-end cold-start / reload / process-death tests.
- The audio stack now has a persistent bus director, pooled 2D/3D voices, distance profiles, low-pass filtering, geometry-based occlusion and shared acoustic attenuation for enemy hearing. Attached looping 3D voices now follow their owner in local space; a PlayMode regression test was added for this. The full audio stack still needs Unity scene validation and Android headphone/speaker testing; a declared spatializer plug-in must not be assumed present.
- The legacy input backend remains `UnityEngine.Input`; do not partially migrate only one control path to the Input System.

### P1 — World and content
- Chapter 01 is the only currently wired playable chapter slice. Chapters 02–05 remain campaign data, not playable levels.
- Enemy spawn count is not the same as a distinct, licensed, rigged, animated and profiled enemy roster.
- Missing importer metadata on GLB/FBX content must be resolved in Unity before final asset-reference and build validation.

## Acceptance sequence

1. Open the repository root in Unity `6000.7.1f1`; generate and review `packages-lock.json`, `ProjectSettings.asset`, and the 41 Unity payload metadata files.
2. Perform a clean import and repair all missing scripts, package errors and GUID-resolution problems.
3. Run all EditMode and PlayMode tests; add tests for save recovery, campaign choices, AI acoustics and player lifecycle.
4. Build an Android ARM64 IL2CPP development player.
5. Test on representative Android hardware: landscape/safe areas, simultaneous touch, pause/resume, process death, audio direction/occlusion, frame time, GC, memory and thermal stability.
6. Only then mark the Chapter 01 vertical slice as release-candidate ready.

**Definition of done:** a system is not complete because a C# class exists. It must be reachable from the real scene, connected to its content, saved where relevant, tested at boundaries/failure modes, profiled on target hardware and documented with a verifiable acceptance result.
