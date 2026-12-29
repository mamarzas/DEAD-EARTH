# BLACKTIDE Adaptive Enemy Intelligence V2 — Implementation Plan

> **For agentic workers:** Follow the repository's existing Unity workflow and validate each task independently. This plan records the implemented branch work and its required verification gates.

**Goal:** Extend the existing offline BLACKTIDE enemy intelligence with direct-observation player-pattern memory, expected-information-gain tactical scoring and local causal cue calibration.

**Architecture:** Add three bounded plain-C# models and integrate them into the existing `EnemyCombatBrain`, `EnemyBeliefState` and `EnemyTacticalUtility`. Preserve the current FSM, evidence provenance, delayed squad communication, NavMesh feasibility and direct-LOS attack authorization.

**Tech Stack:** Unity 6000.7.1f1, C#, Unity Test Framework 1.8.0, URP 17.7, existing Android offline runtime.

**Spec:** `Documentation/BLACKTIDE_ADAPTIVE_INTELLIGENCE_V2_FA.md`

## Global Constraints

- No runtime network, LLM, neural package or new third-party dependency.
- No direct hidden-player Transform use outside direct visual/attack gates.
- No direct enemy query of `WorldMemoryLedger` or `WorldConsequenceRuntime`.
- All per-agent buffers, evidence, searches and scores remain bounded.
- Direct LOS remains mandatory for firing; NavMesh complete path remains mandatory for movement.
- No save-schema, campaign, mission/objective ID or story-canon change.

## Review Focus

- Non-finite or out-of-order visual samples must not poison pattern memory.
- Long visual gaps must break a movement segment rather than infer a turn.
- Cue misses must not be learned from a timeout, early exit or unreachable point.
- Information gain must not turn an infeasible cover/flank into a legal action.
- Repeated reports/cues from one source must not become multiple independent witnesses.

---

### Task 1: Direct-visual player-pattern model

**Files:**
- Create: `Assets/Scripts/Combat/EnemyPlayerPatternMemory.cs`
- Create: `Assets/Tests/EditMode/EnemyPlayerPatternMemoryTests.cs`
- Modify: `Assets/Scripts/Combat/EnemyBeliefState.cs`
- Modify: `Assets/Tests/EditMode/EnemyBeliefStateTests.cs`
- Modify: `Assets/Scripts/Combat/EnemyCombatBrain.cs`

- [x] Add bounded signed-turn evidence, 90 s half-life and Beta(2,2) prior.
- [x] Train only from direct visual position samples inside the existing perception branch.
- [x] Apply an optional preferred direction to search angle only; preserve radius/covariance and NavMesh gates.
- [x] Add EditMode behavior tests.

### Task 2: Expected information gain

**Files:**
- Create: `Assets/Scripts/Combat/EnemyInformationUtility.cs`
- Modify: `Assets/Scripts/Combat/EnemyTacticalUtility.cs`
- Modify: `Assets/Scripts/Combat/EnemyCombatBrain.cs`
- Create: `Assets/Tests/EditMode/EnemyInformationUtilityTests.cs`
- Modify: `Assets/Tests/EditMode/EnemyTacticalUtilityTests.cs`

- [x] Implement `ΔH = q × ln(1 + P/R)` in nats with bounded inputs and output.
- [x] Evaluate existing cover-peek, flank and advance candidates from the last-known belief only.
- [x] Apply a bounded 0.18 × EIG tactical bonus without changing option feasibility.
- [x] Add tests for monotonicity, occlusion, finite inputs and feasibility.

### Task 3: Local causal cue calibration

**Files:**
- Create: `Assets/Scripts/Combat/EnemyCausalMemory.cs`
- Create: `Assets/Tests/EditMode/EnemyCausalMemoryTests.cs`
- Modify: `Assets/Scripts/Combat/EnemyCombatBrain.cs`

- [x] Add bounded six-cue pending buffer and five independent acoustic-kind models.
- [x] Corroborate only against a later direct visual observation in the cue region.
- [x] Add weak negative evidence only after every configured search point was reached.
- [x] Reset target-specific evidence and avoid global ledger access/save changes.
- [x] Add tests for corroboration, miss windows, spatial mismatch and coalescing.

### Task 4: CI and documentation

**Files:**
- Modify: `.github/workflows/unity-ci.yml`
- Create: `Documentation/BLACKTIDE_ADAPTIVE_INTELLIGENCE_V2_FA.md`
- Modify: `Documentation/BLACKTIDE_ENEMY_AI.md`
- Modify: `README.md`

- [x] Keep the Roslyn syntax-only job independent of unavailable LFS binary payloads.
- [x] Document math, ownership, information boundaries and validation status.
- [x] Run Roslyn syntax CI: 180 C# files parsed; Python static suites passed (13 CausalWorldMemory + 238 repository + 6 Route Graph tests).
- [x] Run repository data audits; the final readiness gate exposed existing blockers (QuietLanding stable objective IDs, missing package lock and Editor-generated project settings).
- [ ] Resolve those repository readiness blockers through the owning campaign/Unity Editor workflows.
- [ ] Run Unity semantic compilation, the 48 BAI EditMode tests, PlayMode/NavMesh encounter validation and Android IL2CPP/device profiling.

