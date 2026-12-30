# DEAD-EARTH: Next-Generation Quarantine Docks, Character Tiers, and Mobile Runtime Budget

**Date:** 2026-12-30  
**Target Unity:** 6000.7.1f1  
**Branch:** feat/quarantine-docks-encounter-mobile-2026-12-30  
**Change family:** P1 Encounter productionization, P2 character-content admission, Mobile runtime adaptation.

## Intent

Upgrade the existing Quarantine Docks Encounter Lab from a hard-coded smoke-test scene into a repeatable, data-driven tactical encounter. At the same time, increase the number of real, imported and runtime-resolvable character render tiers, and turn the mobile audit into a measurable runtime feedback loop. Preserve DEAD-EARTH's coastal-collapse setting, BLACKTIDE operational identity, canonical campaign progression, and the current character/combat architecture.

## Approaches considered

1. **Replace the current AI/navigation stack with a third-party behavior-tree and navigation framework.** Rejected. DEAD-EARTH already has profile-driven perception, squad intelligence, cover claims, acoustic investigation, NavMeshAgent integration and mission scaling. Replacing it would duplicate behavior and expand dependency risk without creating a demonstrated capability gap.
2. **Keep the Encounter scripted and add more hard-coded enemy positions and quality switches.** Rejected. This produces a visually larger test but no reusable design, no reliable asset admission evidence, and no controlled mobile measurement.
3. **Extend existing project-owned systems with versioned scenario data, profile-backed squad coordination, auditable LOD variants and a runtime adaptive-quality controller.** Selected. It preserves current systems and package lock, adds data/configuration boundaries, and makes each claimed improvement traceable to source, runtime and target-device evidence.

## Goals

### P1 — Encounter-ready world

- Keep Chapter02_QuarantineDocks_Blockout.unity visual-only and generate a distinct Encounter Lab copy.
- Move spawn, patrol, objective, profile, squad and reinforcement-wave data into a versioned Resource scenario file.
- Register every AI agent with a unique individual profile while grouping compatible agents under a shared squad and command group. Individual patrol-clear IDs remain unique.
- Use the existing EnemyCombatBrain and EnemySquadCoordinator for FOV/perception, suspicion, delayed intel, command relay, cover reservation and tactical role allocation.
- Add a detainee-release reinforcement wave and a sustained high-alert interdiction wave. The high-alert director requires phase 2 plus alert ≥66/100 for 3.00 continuous unscaled seconds; dropping below threshold resets the hold. Wave spawn is transactional: failed creation leaves the trigger unconsumed and removes partial actors; high-alert runtime failure is fail-closed rather than silently continuing with an incomplete perimeter. Keep the bounded alert-response meter and objective state machine:
  insertion → signal relay → detainee release → perimeter hold / reserve response → sustained high-alert interdiction (conditional) → extraction → complete.
- Validate NavMesh membership and complete paths for player, all wave spawn points, every patrol endpoint and every objective before enabling the encounter.
- Record deterministic scenario identity/seed in diagnostics. Do not introduce global random state or change the campaign save.

### P2 — Character model content

- Admit the six existing QEM Mobile character payloads from the existing runtime-asset-quality PR: Blaze, Crow, Cypher, Marlowe, Medix and Shadow.
- Reuse the repository's verified .bytes payload contract, stable .meta files, LFS storage and FieldModels Mobile-suffix resolver.
- Add a repeatable admission audit that distinguishes base character families, visual variants and mobile LOD tiers; verifies GLB v2 structure, rig-node identity, hierarchy, animation clip/channel parity and actual payload reduction.
- Report those six as six new mobile LOD assets, not six new unique character families. Do not count profiles, enemy spawns, gear presets or LODs as unique base meshes.
- Keep unlicensed/unimported Ajax/Scout candidates outside runtime_approved until the complete asset gates pass.

### Mobile — observable runtime adaptation

- Correct the Editor audit so Android texture estimates use Android's effective max texture dimension, explicit Android format, and actual mipmap policy.
- Add a runtime budget governor that samples Unity FrameTiming data where supported and Android thermal status on API 29+, with graceful unsupported states.
- Use rolling p50/p95/p99 metrics, thermal input, a stable degradation/recovery hysteresis and bounded quality steps.
- Apply only reversible runtime overrides to LOD bias, shadow distance and shadow mode; preserve the user-selected GraphicsPreset and target frame-rate preference.
- Save a compact telemetry report to persistent storage. Never infer GPU time, thermal state, texture residency or device performance when the platform does not provide the metric.

## Non-goals and anti-goals

- Do not change main campaign mission 02-02, its canonical objective IDs, story dialogue, lore, or Build Settings.
- Do not write to AdventureSaveSystem from the Encounter Lab.
- Do not add a package solely to replace existing navigation/AI systems.
- Do not describe six LOD variants as six new base character families.
- Do not claim Android performance passed before a named-device Development/IL2CPP run.
- Do not make a static triangle or texture estimate stand in for runtime CPU/GPU/thermal evidence.
- Do not force quality changes after the governor is disabled; restore captured baseline values.

## Technical constraints

- Unity 6000.7.1f1, URP, Android; keep Packages/manifest.json unchanged.
- Keep the existing GLB-derived .bytes parser and the native glTFast imported-character path.
- Preserve LFS pointers and stable .meta identities for all admitted payloads.
- Keep campaign Actor persistence default-on; use the existing explicit sandbox opt-out only for the test player/enemies.
- All profile IDs and patrol IDs are distinct. Squad ID and command-group ID are intentionally shared where the scenario defines shared tactics.
- Use finite-value guards, capacity limits, pooled/preallocated timing buffers, and no per-frame LINQ/allocations in mobile hot paths.

## Acceptance criteria

| ID | Criterion | Evidence |
|---|---|---|
| QD-01 | Scenario Resource is versioned, parses, and contains three triggerable waves: on_start, detainee_released and high_alert | Python schema/contract test |
| QD-02 | Every spawned hostile resolves a real profile, shared squad and command group | Runtime source contract + EditMode tests |
| QD-03 | All scenario spawns, patrol endpoints, objectives and critical routes are NavMesh-valid | Unity EditMode/PlayMode tests after Unity execution |
| QD-04 | Wave transition, objective ordering, alert bounds and completion are deterministic | Pure policy tests + PlayMode |
| QD-05 | High-alert wave requires phase 2 and a continuous 3.00-second threshold hold; threshold drop resets it | Alert director EditMode tests + PlayMode
| QD-06 | Failed reinforcement spawn leaves no partial actors and does not consume the trigger | Transactional spawn source review + PlayMode failure injection |
| ALT-01 | Alert samples stay in [0,100], thresholds/holds remain bounded, and corrupt timing state fails closed | .NET 8 linked-source harness + NUnit EditMode |
| ALT-02 | Continuous hold qualifies at exactly 3.00 s; 2.99 s does not; a threshold drop resets it | 100 Hz .NET 8 production-source sweep + NUnit EditMode |
| CHAR-01 | Six LOD payloads and sidecars are present and runtime-resolvable | LFS-hydrated GLB audit + meta checks |
| CHAR-02 | Every admitted Mobile pair preserves rig/hierarchy and animation clip/channel contracts | GLB pair audit |
| CHAR-03 | Base-family and LOD-variant counts are reported separately | Character admission report |
| MOB-01 | Android effective texture dimensions, format and mip policy are represented | Editor report contract tests |
| MOB-02 | Unsupported FrameTiming/thermal sources are reported as unavailable, not zero | Runtime policy tests |
| MOB-03 | Runtime quality changes have hysteresis and restore baseline settings | EditMode/PlayMode tests |
| MOB-04 | Named Android device captures CPU/GPU p95/p99 and thermal state | Device validation artifact; blocked until actual device run |
| SAFE-01 | No campaign, save, Build Settings or dependency manifest changes | Static regression tests and diff review |

## Architecture

- QuarantineDocksEncounterLab: runtime bootstrap, scenario consumption, wave/phase orchestration, objective interactions, and tactical HUD.
- QuarantineDocksEncounterScenario: serializable scenario schema and validation helpers; Resource JSON is the source of truth for coordinates, profiles and high-alert trigger parameters.
- QuarantineDocksAlertDirector: allocation-free phase/threshold/hold gate; marks deployment only after wave spawn commits.
- Tools/QuarantineDocksPolicyTests: .NET 8 executable contract harness that links the production C# source directly (not a reimplementation), including a 100 Hz timing-boundary sweep; invoked by Unity CI.
- EnemyCharacterProfile / EnemySquadCoordinator: source of truth for per-agent identity, shared squad/command channel, role allocation, radio intel and cover claims.
- MobileRuntimeBudgetGovernor: runtime FrameTiming/thermal sampling, hysteresis, reversible QualitySettings overrides and compact telemetry.
- QuarantineDocksMobileBudgetAudit: static Editor report of render/texture complexity and Android import policy.
- audit_character_runtime_admission.py: LFS-hydrated payload/rig/animation/LOD admission audit. It does not import models or grant licenses.

## Rollback

The source implementation is merged into canonical `main` through PR #167, with reliability and telemetry follow-ups in PRs #171 and #172. Rollback must use a reviewed revert PR against the specific merged change set; do not delete the historical feature branch or staging/source repositories as a substitute. The original visual-only blockout and canonical campaign scene catalog remain unchanged. No save-schema migration or dependency lock change is introduced.
