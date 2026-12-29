# DEAD-EARTH — Evidence-Based Project Status

**Snapshot date:** 2026-12-28  
**Main commit audited:** `15134df08dfc5cd297affd42e7a76525e047892a`  
**Unity version:** 6000.7.1f1

This page is the compact status index for the audited commit. It deliberately separates design data, source implementation, repository integration, automated validation, Unity verification and physical-device acceptance.

## Status vocabulary

| State | Meaning |
|---|---|
| Authored | Design/data/documentation exists; runtime integration is not implied |
| Source implemented | Relevant code and contracts exist in the repository |
| Repository integrated | Data/assets/scenes are connected to canonical project paths |
| Static verified | A repository validator or automated non-Unity test passed on the stated commit |
| Unity verified | Unity Editor import/compile and relevant EditMode/PlayMode behavior passed |
| Device verified | Built and exercised on named physical target devices with captured results |

A higher state must not be inferred from a lower one.

## Current evidence matrix

| Domain | Observed on audited main | Current evidence level | Remaining boundary |
|---|---|---|---|
| Unity project root | Canonical project at repository root | Repository integrated | Unity-generated lock and project settings absent |
| Campaign catalogue | 5 chapters, 15 mission records | Authored | Not proof of five finished playable chapters |
| Mission scenes | 15 scene files; all 15 registered/enabled in Build Settings | Repository integrated | 14 generated from Chapter01 template; blockout/data-driven; Unity QA not verified |
| Chapter 01 encounters | 50 presence entries and 50 profile records across missions 01-01 to 01-03 | Repository integrated | Only two runtime model families: Sentry and Warden |
| Character expansion | 34 design entries (20 BLACKTIDE, 7 SURVIVORS, 7 INFECTED) | Authored | 1 candidate needs review; 33 models not generated |
| Red Bay world | Editor builders, 1 km terrain/world data and runtime systems exist | Source implemented / repository integrated | Builder execution, visual review, PlayMode and Android profiling not verified; see active Map Diversity PR #139 below |
| Environmental AI/rendering | Main contains weather, acoustic disturbance, presentation and sight-attenuation code | Source implemented | Unity semantic compile, runtime behavior and mobile cost not verified |
| Skin rendering | SkinSSS shader and deterministic microdetail-generation/binding path exist | Source implemented | Imported character materials and visual/device quality not signed off |
| Causal world memory | Echo Trace vertical slice writes a bounded event and player observation through save path | Source implemented | Full actor memory, trace degradation, competing hypotheses and regional effects remain incomplete |
| Audio | Audio manifest and installers/catalogues exist | Source implemented / partial asset integration | Payload availability, complete install, listening QA, mix and device QA not signed off |
| Asset staging | 29 source-package entries under `AssetStaging/SourceAssets` | Quarantined intake only | LFS objects return 404 on latest checkout; no promotion claim |
| Automated CI | Last successful static run 52058627177 on commit `60757dc52d55` | Historical static verification | Current main run 52195627283 failed at checkout before tests |
| Unity / Android | Unity gate skipped on last successful run | Not verified | Need license, generated settings/lock, Editor tests, Android IL2CPP and device QA |

## Current CI status

- Current main head: `15134df08dfc5cd297affd42e7a76525e047892a`.
- Latest main run: [52203677962 — failed](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52203677962).
- Failure occurred during Git LFS checkout: referenced LFS objects returned HTTP 404. No repository tests or Roslyn syntax validation ran on this head.
- Last successful static main run inspected: [52058627177](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52058627177), commit `60757dc52d55` (2026-12-27). Repository/static checks and Roslyn parsing passed; Unity/Android validation was skipped.
- Current `Packages/packages-lock.json` and `ProjectSettings/ProjectSettings.asset` are absent.

## Release-claim guardrails

Do not claim any of the following without fresh, commit-matched evidence:

- bug-free or fully playable;
- five finished playable chapters;
- fifteen bespoke finished levels;
- 34 integrated enemy characters;
- Android-ready or device-optimized;
- complete cinematic/audio/animation production;
- AAA complete or release-ready.

## Authoritative detail pages

- [Production readiness gates](PRODUCTION_READINESS_GATES.md)
- [Runtime architecture](ARCHITECTURE.md)
- [Enemy model and license audit](ENEMY_MODEL_AUDIT.md)
- [Main-branch reliability repair report](Reports/MAIN_BRANCH_RELIABILITY_REPAIR_2026-12-27.md)
- [Asset staging intake rules](../AssetStaging/README.md)

## Update rule

Refresh this page whenever the main commit, CI state, scene inventory, character inventory or major integration status changes. Record the exact commit and evidence source. Historical successful runs must never be presented as validation of a later commit.

## Active map work — Red Bay Map Diversity (2026-12-28)

**Status:** Source implementation on a feature branch; not merged and not Unity-verified.

- Feature branch: `world/red-bay-map-diversity-slice-2026-12-28`
- Pull request: [#139 — Red Bay: add optional flank routes and integrate Chapter 01 hero landmarks](https://github.com/mamarzas/DEAD-EARTH/pull/139) (draft).
- Latest branch commit at this status update: `b23807c56d29722797332b8eaca550c35abbefbe`.
- Adds optional forest/drainage Route C and utility/service Route D as Terrain-sampled, MeshCollider-backed path ribbons; reserves vegetation/detail clearances around both.
- Integrates the existing Holding Annex, River Cave Mouth and Echo Trace source prefabs into the 1 km world-builder path at canonical anchors; authors annex/cave NavMesh obstacle and walkable inputs.
- Canonical mission/objective IDs and all 13 Chapter 01 objective coordinates remain unchanged. Candidate route graphs 0101–0103 remain disabled and unverified.
- Live repository contract inspection passed 19/19 checks; JSON parsed and edited C# delimiter balance was checked. The dedicated LFS-independent Python/Roslyn workflow is included in the PR, but it is not available to validate the PR that introduces it until the workflow exists on the base branch.
- The existing Unity CI workflow for PR #139 could not reach its Python/Roslyn steps because checkout encountered unrelated repository Git LFS object 404 responses. This is a repository infrastructure blocker, not evidence that the branch passed or failed compilation.
- Mandatory remaining gates: Unity 6000.7.1f1 import/compile, generated prefab review, Terrain/NavMesh bake, Annex/cage/cave traversal, objective/save flow in Play Mode, visual review and Android profiling.
