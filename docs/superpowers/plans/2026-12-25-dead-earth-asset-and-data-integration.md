# DEAD-EARTH Asset and Data Integration Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Safely classify incoming assets, stage licensed source candidates in correct domain folders, and produce a traceable static audit of campaign, model, audio and Unity references.

**Architecture:** Preserve original archives and unapproved content in `SourceIntake/`. Promote only candidates with embedded, attributable licences into domain-specific `Assets/ArtSource/` folders; keep runtime prefab/scene wiring behind Unity import and quality gates. Reuse the existing repository validators and Unity CI rather than introducing a second audit framework.

**Tech Stack:** GitHub Git trees/blobs, JSON manifests, Unity 6000.7.1f1, URP 17.7.0, glTFast 6.21.0, existing Python validators and GitHub Actions.

**Spec:** `docs/superpowers/specs/2026-12-25-dead-earth-asset-and-data-integration.md`

## Global Constraints

- Canonical Unity project is repository root: `Assets/`, `Packages/`, `ProjectSettings/`.
- Preserve Ajax identity and all stable mission/save/evidence IDs.
- No archive is wholesale-merged into the canonical project.
- No Unity `.meta`, package lock or generated ProjectSettings file is fabricated.
- Source staging is not runtime integration; do not modify scenes or `Landing.json` without visual and gameplay review.
- Android/offline single-player and Unity 6000.7.1f1 remain the target.

## Review Focus

- GLB files with valid containers but missing skeletons, wrong axes or unrealistic scale.
- Third-party files whose internal names imply a copyrighted game extraction despite lacking explicit licence metadata.
- Nested ZIPs and split archives that appear valid from the central directory but fail CRC/decompression or contain unsafe nested paths.
- Manifest entries that resolve syntactically but have no tracked runtime audio file.
- Unity scene/prefab GUID references that resolve to a package or missing script rather than an asset under `Assets/`.

---

### Task 1: Classify and promote licensed GLB sources

**Files:**
- Modify: `SourceIntake/2026-12-25/INTAKE_MANIFEST.json`
- Modify: `SourceIntake/README.md`
- Create: `Assets/ArtSource/Characters/ExternalUnreviewed/ArmyCharacter1/army_character_1.glb`
- Create: `Assets/ArtSource/RedBay/Props/SatellitePanelComputer/gun_satellite_panel_computer.glb`
- Create: `Assets/ArtSource/Weapons/Candidates/RocketsGun/rockets_gun.glb`
- Create: `Documentation/Production/ASSET_SOURCE_CANDIDATES_2026-12-25.json`

**Interfaces:**
- Consumes: original GLB Git blob SHAs and sizes from the intake manifest.
- Produces: source-only candidate paths, CC-BY attribution, static geometry facts and explicit blockers.

- [x] Verify each source GLB Git blob SHA and byte size against the original intake entry.
- [x] Move only the three files with embedded CC-BY 4.0 metadata into the exact domain folders above; keep bytes unchanged.
- [x] Record creator, source URL, licence, required attribution, mesh/vertex/triangle/material/image/skin/animation counts and unresolved scale/rig blockers.
- [x] Keep Blacktail and Laser Headphones in quarantine; do not stage them into runtime folders.
- [x] Confirm no new `.meta` file is fabricated and no runtime/scene/mission file is changed.
- [x] Parse both JSON manifests and compare the three promoted Git blob SHAs with the original values.
- [ ] Commit as `chore: stage attributed asset candidates by domain`.

### Task 2: Audit archives and record disposition

**Files:**
- Modify: `SourceIntake/2026-12-25/INTAKE_MANIFEST.json`
- Modify: `Documentation/REPOSITORY_LAYOUT_AND_INTAKE_AUDIT_2026-12-25.md`
- Create: `Documentation/Production/ASSET_INTEGRATION_LEDGER_2026-12-25.md`

**Interfaces:**
- Consumes: Task 1 candidate manifest and the original 20 archive Git blobs.
- Produces: per-package status, safe/quarantine/block decisions and a non-destructive archive audit record.

- [x] Index every top-level ZIP/split archive without extracting or executing payloads.
- [x] Record full-project backups separately from reusable asset packages; never merge either backup over the canonical root.
- [x] Record nested archives as unreviewed until each nested package receives its own path, CRC, licence and payload inspection.
- [x] Record archive checks as metadata-only unless CRC/decompression and malware scans were actually run.
- [x] Keep all unlicensed, IP-unclear and role-unclear assets quarantined.
- [ ] Commit as `docs: record incoming asset disposition and archive findings`.

### Task 3: Audit campaign, model, audio and Unity references

**Files:**
- Create: `Documentation/Production/REPOSITORY_DATA_DEPENDENCY_AUDIT_2026-12-25.md`
- Reuse: `scripts/audit_unity_structure.py`
- Reuse: `scripts/validate_campaign_director_scripts.py`
- Reuse: `scripts/validate_campaign_mission_scenes.py`
- Reuse: `scripts/validate_campaign_world_scale.py`
- Reuse: `scripts/validate_audio_loot_design.py`
- Reuse: `.github/workflows/unity-ci.yml`

**Interfaces:**
- Consumes: canonical `Landing.json`, model payload inventory, audio manifest, Unity scene tree and existing validator commands.
- Produces: measured dependency counts and explicit unresolved references without changing gameplay data.

- [x] Compare every `Landing.json` prop/target/enemy model key with the canonical model payload and imported weapon inventory.
- [x] Compare every audio manifest resource path with tracked files under `Assets/Resources/Audio/`.
- [x] Record unique Unity GUID, missing core `.meta`, build-scene GUID and script-reference audit findings.
- [x] Record mission-scene count separately from the missions currently connected to playable campaign flow.
- [x] Trigger/inspect the fresh PR Unity CI repository-audit job; report the exact exit status and failures.
- [x] Do not claim EditMode/PlayMode, Android, visual or audio QA unless those jobs actually run.
- [ ] Commit as `docs: record campaign and asset dependency audit`.

### Task 4: Final review and acceptance boundary

**Files:**
- Modify: `docs/superpowers/plans/2026-12-25-dead-earth-asset-and-data-integration.progress.md`

- [ ] Review the full branch diff against the spec.
- [ ] Confirm no gameplay data, save IDs, existing model payloads, scenes or prefabs were changed.
- [ ] Record all static CI results and all unresolved Unity Editor/device gates.
- [ ] Leave the PR draft until project-owner review and Unity acceptance.

## Expected acceptance boundary

The plan can complete its repository-side tasks while assets remain source-only. It does **not** authorize promoting unrigged/high-poly/unscaled candidates into runtime, placing them in Chapter 01 scenes, or claiming Unity/Android verification. Those are later lifecycle states and require the pinned Unity Editor plus visual/device review.
