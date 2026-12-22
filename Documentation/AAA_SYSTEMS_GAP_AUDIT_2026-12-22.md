# AAA systems gap audit — December 22, 2026

**Scope:** source and documentation review of the canonical repository root.  
**Purpose:** prioritize engineering work against the product contract in `AAA_GAME_VISION_AND_QUALITY_BAR.md`.  
**Important:** this is a source-level assessment, not a claim that the full game has passed production acceptance.

## Executive finding

The repository has meaningful foundations across movement, combat, enemy perception, character embodiment, campaign data, streaming and evidence design. The largest quality gap is not a lack of code. It is the distance between isolated foundations and a complete, polished, measurable player experience.

The project should optimize for a coherent Chapter 01 vertical slice before expanding the five-chapter catalog.

## Findings by system

| System | Current source evidence | Quality gap | Priority |
|---|---|---|---|
| Campaign | Five chapters / fifteen missions authored; only 01-01 to 01-03 connected to the active campaign flow | Four chapters remain preview/design content; chapter transitions, encounter pacing, authored spaces and mission acceptance are incomplete | P0 |
| Enemy AI decision policy | Explicit perception/state lifecycle, tactical utility scoring, cover/flank/advance/retreat actions | Scores are hand-authored and lack calibrated behavior profiles, robust action commitment, tactical intent traces and richer coordinated tactics | P0 |
| Enemy roster | Ten spawn entries, two runtime model families (Sentry and Warden) | Spawn count is not archetype breadth; missing production-ready role-specific models, animation, audio, loadouts and encounter validation | P1 |
| Squad intelligence | Scene-local delayed messages and role assignment exist | Needs explicit message provenance, uncertainty growth, hop limits, loop prevention, queue caps and delivery diagnostics as the design matures | P1 |
| Combat | Weapon definitions, hitscan, ammo/reload, recoil, spread bloom, telegraphs and enemy damage exist | Missing suppressive fire, projectile options, armor/penetration model, authored cover-slot data, animation-bound reload/hit reactions, weapon switching UX and full inventory-ammo loop | P1 |
| Ajax embodiment | Procedural locomotion, action poses, grip, look, impact response and physiology-inspired feedback exist | Contact-aware hand/foot IK, per-action animation coverage, facial micro-expression controls and measured rig-specific pose QA remain absent | P1 |
| Physiology/injury | Bounded stress, fatigue, balance, temperature/load estimates and localized injury channels are represented | Inputs and outputs need consistent ownership, tuning curves, injury-specific gameplay acceptance and clear separation between gameplay abstraction and biological claims | P1 |
| Inventory/survival loop | Inventory service and save DTO integration exist | Complete player-facing loot, equipment, consumable, weight feedback and reload/re-entry acceptance remain gaps | P1 |
| Causal world memory | Design contract, technical spec, incident fixture, schema, Python reference model and invariant tests exist | This is still a design/reference implementation, not a runtime world simulation; begin with one small evidence-to-persistence vertical slice | P1 |
| Red Bay world | One-kilometre authoring pipeline, terrain data, landmarks, tree population and streamed prop data are described | Authoring data must become a readable, navigable and mission-integrated space with measured streaming and encounter performance | P1 |
| Mobile UX/performance | Touch fallbacks, accessibility settings and sector streaming foundations exist | Needs device-class budgets, sustained frame-time profiling, memory/thermal tests, safe-area and multitouch acceptance | P0 |
| Persistence | Versioned settings and campaign save/recovery foundations exist | Cross-system save invariants, interrupted writes, optional simulation payload isolation and migration coverage must be tested end to end | P0 |

## Source-level implementation completed in this pass

### Tactical decision stability
The tactical selector previously chose the highest instantaneous hand-authored score. Small changes in health, distance or stimulus could repeatedly flip the selected action at the decision cadence.

This pass:
- adds an action-switch margin (hysteresis) while preserving the original stateless API;
- never retains an action whose prerequisite is no longer available;
- requires a minimum confidence threshold for a flank based only on non-visual intel;
- rejects non-finite numeric inputs and clamps profile biases;
- wires the existing enemy brain to pass its current action;
- adds regression cases for hysteresis, expired feasibility, low-confidence flank denial and non-finite inputs.

Additional hardening in the same pass:
- corrects and regression-tests the heavy-role scoring tradeoff so heavy units are not accidentally rewarded for cover/flank actions;
- requires a reachable retreat destination before retreat can win the utility selector;
- reduces advance utility while the actor is under fire;
- caps squad intel storage at 96 messages globally and 8 pending reports per recipient;
- coalesces repeated pending reports from the same observer to the same recipient, retaining the newest evidence rather than growing the queue;
- adds source-level regression coverage for queue coalescing and high-volume group publication.

This is still a focused tactical foundation, not a complete tactical AI rewrite. It does not add suppressive fire, squad bounding, role loadouts, authored cover slots, tactical animation, or a full provenance-aware world-memory runtime.

## Required next work

### P0 — Make the vertical slice dependable
1. Write acceptance scenarios for the full 01-01 → 01-02 → 01-03 campaign loop, including death, checkpoint recovery, interrupted save, pause/resume and mission debrief.
2. Verify that every objective, item, choice, weapon and discovered trace has one authoritative state owner and survives reload.
3. Build a mobile interaction matrix for simultaneous move/look/aim/fire, pointer cancellation, safe areas, left-handed layout and relaunch.
4. Establish representative low/mid/high Android device budgets for frame time, memory, load time, storage and thermal behavior.

### P0 — Upgrade enemy combat from scoring to authored tactics
1. Split tactical intent selection from action execution and record a compact decision explanation (chosen action, feasible candidates, score factors, evidence confidence).
2. Add authored cover slots with exposure, approach cost, concealment, occupancy and peek direction.
3. Add suppression and squad bounding only after the player has clear audio/visual counterplay and performance budgets.
4. Add archetype profiles for Sentry, Warden and future enemies; keep difficulty fair and perception-bounded.
5. Add deterministic scenario tests for loss of line of sight, stale intel, cover invalidation, blocked paths, target relocation and squad member death.

### P1 — Complete Ajax's embodied interaction loop
1. Add contact-aware hand placement for supported weapon grips and interaction points.
2. Add foot planting/step timing and slope-aware gait correction where the rig supports it.
3. Connect localized injuries to explicit action capability and recovery rules without globally disabling unrelated actions.
4. Add a visual review matrix for idle, locomotion, crouch, aim, reload, pickup, injury and death; preserve the approved character appearance.

### P1 — Deliver one causal-world vertical slice
1. Keep the event ledger, actor knowledge, player observations and hypotheses separate.
2. Implement one Red Bay incident with two persistent trace changes and one material exposure channel.
3. Persist only the minimal campaign consequence payload with a nullable, versioned schema.
4. Ensure an actor investigation can be explained entirely by its own observations or valid squad reports.
5. Keep hypothesis confidence qualitative until likelihood ratios are calibrated against authored test fixtures.

### P1 — Finish the survival loop
1. Connect pickups, inventory UI, equipment mass, consumables, ammo and save state.
2. Add explicit item affordances, feedback and failure states.
3. Ensure inventory changes are atomic with mission/save transitions.

### P2 — Expand content only after quality gates
1. Create distinct enemy archetypes with verified license provenance, rigs, animation coverage, LODs, colliders and audio identity.
2. Complete Chapters 02-05 as integrated playable content, not dossier panels alone.
3. Expand world simulation only when it produces a readable, persistent player consequence.

## Quality gate for every new system

A system must provide:
- an authored player-facing use case;
- explicit data ownership and lifecycle;
- deterministic or seeded behavior;
- bounded CPU/memory/allocation cost;
- failure-safe behavior;
- regression tests for invariants and edge cases;
- save migration rules where applicable;
- clear debug visibility without leaking hidden information to the player;
- documentation that does not overstate implementation or verification.

## Non-goals

- Do not add complexity merely to imitate a larger game.
- Do not make enemies omniscient or grant hidden accuracy bonuses.
- Do not simulate every civilian or prop continuously.
- Do not replace stable systems with a second competing campaign, inventory or save authority.
- Do not sacrifice Ajax's approved identity or asset fidelity for convenience.
