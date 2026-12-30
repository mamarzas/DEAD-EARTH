# Quarantine Docks Next-Generation Upgrade Implementation Plan

> **Execution:** The implementation was merged into canonical `main` through PR #167. PR #171 repaired the Editor-tool inventory contract and PR #172 fixed GPU-only mobile timing decisions; both follow-up PRs are also merged. Source merge is not a production-readiness claim while Unity and named-device gates remain open.

**Goal:** Deliver a data-driven tactical Quarantine Docks encounter, six verified mobile character LOD payloads, and an evidence-aware adaptive mobile runtime budget.

**Architecture:** Extend the project's existing FieldActor, EnemyCharacterProfile, EnemyCombatBrain, EnemySquadCoordinator, FieldModels, and GameSettingsService. Add a Resource scenario, a bounded mobile governor, Python GLB admission/measurement tools, and a dependency-free .NET 8 harness that links the production AlertDirector source; no new Unity package.

**Tech Stack:** Unity 6000.7.1f1 / C# / URP / Unity NavMesh / FrameTimingManager / Android PowerManager API 29+ / .NET 8 linked-source policy harness / Python 3.12 / Git LFS.

**Spec:** docs/superpowers/specs/2026-12-30-quarantine-docks-nextgen-design.md

## Global Constraints

- Canonical working branch is `main`; the original implementation branch was `feat/quarantine-docks-encounter-mobile-2026-12-30`.
- Preserve Chapter02_QuarantineDocks_Blockout.unity, campaign scene catalog, Build Settings, Lore and save format.
- Unity version is 6000.7.1f1; keep Packages/manifest.json unchanged.
- Existing runtime AI and custom .bytes/glTFast pipelines remain authoritative.
- Use stable .meta GUIDs; keep raw model binary content in Git LFS.
- Never count a role/profile/spawn/LOD as a unique base mesh family.
- Do not claim Unity runtime, Android build or device performance without actual execution evidence.

## Review Focus

- Malformed or missing scenario Resource: fail closed with one actionable diagnostic; never spawn partial encounters.
- Duplicate profile/patrol IDs or a missing profile: reject before runtime spawning.
- Disconnected/NavMesh-off-mesh spawn, patrol or objective: reject before spawning actors.
- Alert meter NaN/infinity/out-of-range samples, corrupted hold timestamp, clock rewind, and wave retrigger/re-entrancy: fail closed, reset invalid holds and guarantee each wave fires at most once.
- Unsupported timing/thermal APIs, zero/duplicate timing samples and thermal-service exceptions: report unavailable without applying unsupported decisions.
- Missing or corrupt LFS model payload/sidecar, hierarchy mismatch or animation channel drift: fail character admission and do not count it.

---

### Task 1: RED — Add scenario, mobile-governor and character-admission contracts

**Files:**
- Create: scripts/tests/test_quarantine_docks_nextgen_contracts.py
- Test: current production source and Resource data

**Interfaces:** Tests define the schema keys and acceptance rules for Tasks 2–5.

- [x] Add failing tests for schema version, two wave triggers, unique hostiles/profiles, shared squad/command group, bilingual profile callouts, valid map bounds and route positions.
- [x] Add failing tests that require the runtime Lab to pass a non-null EnemyCharacterProfile into FieldActor.Enemy and to trigger reinforcement exactly once.
- [x] Add failing tests for Mobile LOD source/variant pairs, .meta GUIDs, LFS hydration, 18 clips / 216 animation channels, and base-family vs tier accounting.
- [x] Add failing tests for Android source dimensions/maxTextureSize/mipmap fields, FrameTiming/thermal availability markers, hysteresis constants and baseline restoration.
- [x] Run the focused tests and confirm they fail because the new contracts/resources are absent.

### Task 2: GREEN — Scenario schema, tactical profiles and encounter orchestration

**Files:**
- Create: Assets/Scripts/Encounters/QuarantineDocksEncounterScenario.cs
- Create: Assets/Scripts/Encounters/QuarantineDocksEncounterScenario.cs.meta
- Create: Assets/Resources/Encounters.meta and Assets/Resources/Encounters/QuarantineDocksEncounterLab.json.meta
- Create: Assets/Resources/Encounters/QuarantineDocksEncounterLab.json
- Modify: Assets/Scripts/Encounters/QuarantineDocksEncounterLab.cs
- Modify: scripts/tests/test_quarantine_docks_nextgen_contracts.py

**Interfaces:**
- QuarantineDocksEncounterScenario.Load() returns a validated scenario or throws a bounded, actionable error.
- Scenario includes player/objective points, profiles, and ordered waves with trigger IDs.
- Every hostile entry has a unique patrol ID, model, profile ID, spawn and patrol endpoint.
- The Lab uses the existing profile to register the AI into the intended shared squad and command group.

- [x] Define the scenario Resource parser and schema validation; reject duplicate IDs, missing profiles and unsupported schema versions.
- [x] Keep all positions in world metres and validate each point plus every patrol route on the activated NavMesh before spawning.
- [x] Replace hard-coded spawn arrays with a scenario-driven initial wave.
- [x] Add the detainee-release reinforcement wave, exactly-once trigger guard, and phase progression through perimeter hold and extraction.
- [x] Track callouts from the shared coordinator into a finite, decaying alert value and surface the state in the bilingual HUD.
- [x] Add EditMode tests for invalid scenarios, profile-to-squad mapping, one-shot wave dispatch, objective ordering and alert clamping.
- [x] Add pure AlertDirector tests for phase gating, uninterrupted hold, threshold reset, invalid samples, clock rewind and exactly-once deployment.
- [x] Add a high-alert interdiction wave with two unique, bilingual, profile-backed BLACKTIDE actors and existing shared squad/command identities.
- [x] Make wave spawn transactional: validate all entries first, then commit actor membership and wave ID only after all actors initialize.

### Task 3: GREEN — Admit the six real Mobile character tiers

**Files:**
- Create: six Mobile .bytes payloads and matching .meta sidecars for Blaze, Crow, Cypher, Marlowe, Medix and Shadow.
- Create: Documentation/Production/CharacterMobileTierAdmission.json
- Create: Documentation/Production/CHARACTER_MOBILE_TIER_ADMISSION_2026-12-30.md
- Create: scripts/audit_character_runtime_admission.py
- Create: scripts/tests/test_character_runtime_admission.py

**Interfaces:** Audit output distinguishes baseFamilyCount, fullDetailPayloadCount, mobileTierCount, and runtimeResolvableTierCount.

- [x] Reuse the exact .bytes LFS pointer blob and .meta blob from PR #140 for each of the six generated variants; do not download/re-encode or hand-create the binary.
- [x] Validate each full/mobile pair: GLB v2 header/chunk bounds, unique node hierarchy, child topology, animation clip/channel parity, vertex count and byte reduction.
- [x] Confirm FieldModels resolves the Mobile suffix and safely falls back to full-detail only when a tier is not bundled.
- [x] Add a manifest of the six measured pairs; state clearly that six additional LOD assets do not equal six unique model families.
- [x] Run the admission audit and its unit tests in CI after the LFS hydration step.

### Task 4: GREEN — Mobile telemetry and reversible adaptive governor

**Files:**
- Create: Assets/Scripts/Performance/MobileRuntimeBudgetGovernor.cs
- Create: Assets/Scripts/Performance.meta and matching .meta sidecar
- Modify: Assets/Scripts/UI/FieldUI.cs (GameRoot bootstrap only)
- Modify: Assets/Editor/QuarantineDocksMobileBudgetAudit.cs
- Modify: scripts/audit_quarantine_docks_mobile.py
- Modify: relevant Python contract tests

**Interfaces:**
- Governor public properties expose availability, current tier, target frame budget, sampled CPU/GPU p95 and thermal status.
- Governor does not mutate GameSettingsData; it applies runtime-only overrides and restores captured baseline on disable.
- Runtime report writes under Application.persistentDataPath/DEAD-EARTH/mobile-runtime-budget.json.

- [x] Implement preallocated FrameTiming arrays and a bounded rolling sample ring; reject duplicate/invalid samples.
- [x] Poll Android API 29+ PowerManager.getCurrentThermalStatus() behind platform/API guards; catch unsupported/service exceptions.
- [x] Apply one bounded downgrade after sustained p95 CPU/GPU budget breach or thermal warning; allow emergency two-step downgrade only at critical thermal status.
- [x] Restore one tier only after 30 seconds under the recovery threshold and safe thermal state; never exceed user-selected baseline.
- [x] Restore original QualitySettings on disable; do not persist adaptive overrides to user settings.
- [x] Capture device/model/OS/GPU/CPU/memory, target FPS, p50/p95/p99, sample count, source availability, thermal state and tier in an atomic low-frequency JSON report.
- [x] Update static audit with source texture size, Android max texture size, effective dimensions, explicit format and mipmap policy; never estimate automatic/unknown formats.
- [x] Add EditMode tests for percentile arithmetic, invalid samples, one-step hysteresis, emergency degradation, recovery hold and baseline restoration.

### Task 5: Integration tests, docs and branch verification

**Files:**
- Modify: Documentation/Production/CHARACTER_INTEGRATION_GAP_2026-12-30.md
- Create: Documentation/Production/QUARANTINE_DOCKS_ENCOUNTER_PRODUCTION_2026-12-30.md
- Modify: scripts/tests/test_quarantine_docks_encounter_lab_contracts.py
- Modify: scripts/tests/test_runtime_reliability_contracts.py only if an intentional Editor/Runtime file count contract changes.

- [x] Update source inventory with base families vs LOD tiers and evidence state.
- [x] Add a scenario→NavMesh→profile→wave→objective acceptance matrix.
- [x] Verify no changes to mission catalog, Build Settings, manifest/lockfiles or story save schema.
- [x] Run focused Python test files through CI, then the complete repository static test gate and Roslyn syntax gate.
- [x] Inspect workflow artifacts/logs; merge the source implementation with Unity Editor, PlayMode and target Android evidence explicitly retained as open production gates.
- [x] Record all unrun device/Unity gates as Blocked/Not Run, not Passed.

## Completion gates

- Static source/contract tests pass.
- LFS-hydrated model pair audit passes for all six variants.
- Roslyn syntax passes.
- Unity 6000.7.1f1 semantic compilation, Editor/EditMode and PlayMode encounter validation pass.
- Android Development/IL2CPP test on named target devices validates 30 FPS target policy, CPU/GPU p95/p99, thermal response, texture memory and sustained scene behavior.


## Execution ledger — 2026-12-30

- [x] Versioned three-wave Resource scenario, bilingual per-agent profiles and shared tactical-network validation.
- [x] NavMesh preflight for objective legs, every wave spawn and each patrol route.
- [x] Six original LFS-backed Mobile tiers adopted without re-encoding payloads or changing source GUIDs.
- [x] FieldModels selects Mobile payloads on a mobile Performance preset and when the runtime governor requests a Mobile tier for subsequent spawns. Missing tiers fall back to full detail.
- [x] Runtime governor has bounded timing buffers, CPU/GPU p50/p95/p99, Android API 29+ thermal status, hysteresis, reversible tier changes and telemetry.
- [x] Mobile telemetry now evaluates CPU, GPU and thermal availability independently; valid GPU-only samples can trigger pressure decisions and GPU-only p95 can qualify recovery when CPU timing is unavailable. Every available timing source must be under the recovery threshold.
- [x] CI runs the binary character-pair admission audit after LFS hydration.
- [ ] Unity 6000.7.1f1 semantic compilation, Editor/EditMode/PlayMode, generated NavMesh/scene inspection and actual AI/interaction/high-alert-wave playback.
- [ ] Named-device Android Development/IL2CPP profiling on low-tier and target-tier hardware, including a 10-minute sustained encounter loop.

**Merge status:** PR #167 and follow-up PRs #171/#172 are merged into `main`. This is source/repository integration only; Unity semantic compile, EditMode/PlayMode, NavMesh bake/playback and named-device Android validation remain open.


## Execution ledger — high-alert tactical director

- [x] RED: CI discovered two failing Python contracts on commit 1fd03fba2bf581a0327f8286190b6a3e5b5daf85: scenario schemaVersion 1 vs 2 and six profiles vs eight.
- [x] GREEN implementation authored: schema v2 / scenario v3, alert threshold 66.0, continuous hold 3.00 s, two additional profile-backed flanking actors, and the third high_alert wave.
- [x] Transactional spawn path preflights every profile and NavMesh point; commits wave membership only after all actors initialize; destroys partial actors and leaves the trigger unconsumed on exception.
- [x] Python repository test gate passed on final implementation commit d5bdb7fb4df11014ce5a4b2183339abc5ce67c4f: 273 tests passed; the Route Graph suite also passed 14 tests.
- [x] Repository static validation passed, including character LOD admission, mission/world contracts, GUID integrity and repository readiness report.
- [x] Final Unity CI run #2288 passed on commit 051217ac7a8f922fa3e6d5d4374d08be1503db2a: 273 repository Python tests, 14 Route Graph tests, C# syntax across 184 files, and 333 assertions executed against the production AlertDirector C# source in the standalone .NET 8 harness.
- [x] Character LOD admission passed after LFS hydration for all six full/Mobile pairs; the six are render tiers of existing identities, not six new base families.
- [x] Repository readiness/static invariants passed; CI keeps all generated project artifacts untouched.
- [ ] Unity semantic compilation, Unity NUnit EditMode/PlayMode, generated NavMesh and in-game encounter playback remain blocked/not run; static readiness says no because Unity-generated packages lock and ProjectSettings files are absent.
- [ ] Named-device Android IL2CPP build and sustained performance/thermal capture remain not run.


## Execution ledger — mobile telemetry correction (PR #172)

- [x] RED reproduced on commit `ff210447070b3c34e538835dc55d03d81cf8285c`: the linked-source CI harness failed when a GPU-only timing sample was the sole available frame metric.
- [x] GREEN implementation on commit `b5f9ea5df3726ad8fc649f03ab7fe73b670df09b`: CPU-only, GPU-only, combined, thermal-only, unavailable and invalid-data cases covered by a platform-independent C# policy linked directly into the .NET 8 CI harness.
- [x] Mobile policy harness passed 14 assertions; repository suite passed 310 Python tests; Roslyn parsed 192 C# files; encounter AlertDirector harness passed 333 assertions.
- [x] PR #172 merged to `main` as `05d1475184319be973fe634ac9f41e2c1b338d4e`; main push CI run #52655856001 passed the repository and Roslyn jobs.
- [ ] Unity NUnit EditMode/PlayMode and named-device Android profiling remain not run.
