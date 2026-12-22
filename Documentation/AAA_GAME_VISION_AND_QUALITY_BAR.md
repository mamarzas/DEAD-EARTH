# DEAD-EARTH — Game vision and AAA quality contract

**Status:** project-wide product and engineering direction  
**Applies to:** all gameplay, AI, character, world, narrative, audio, UI, content and tooling work  
**Product target:** premium-feeling, offline, single-player, third-person survival experience for Android

## 1. Product promise

DEAD-EARTH is a grounded survival thriller set in a hostile, reactive world. The player is not simply clearing rooms or collecting objectives. They are surviving, interpreting incomplete information, making consequential choices and learning how people and places respond to what happened.

The experience must combine:
- deliberate, readable third-person movement and combat;
- enemies that perceive, communicate, investigate and adapt only from information they could actually acquire;
- a physically legible world with persistent traces and believable cause-and-effect;
- authored characters with recognizable identity, nuanced body language and emotionally credible reactions;
- narrative choices whose consequences are visible in later play;
- an offline-first campaign with robust local persistence;
- mobile controls and performance designed as first-class requirements, not a late port.

The target is not complexity for its own sake. Every advanced system must create a visible, understandable and worthwhile player-facing consequence.

## 2. Identity and non-negotiable continuity

- Ajax is the central authored protagonist. Preserve his established identity and approved appearance: face, tattoos, black heart mark, clothing, equipment, textures, geometry, proportions and silhouette.
- Never replace, simplify, downgrade or delete an approved character/model payload to make an implementation easier. Build compatible systems around the approved asset and keep fallback paths explicit.
- Preserve stable mission, objective, evidence, actor and save identifiers. Content revisions must be versioned and migration-safe.
- The canonical project is the repository-root project. Nested historical/import copies are reference material, not merge targets.
- Keep the separate FieldPlayer web application separate from the game runtime. Its GLB mirror may be used only as a documented source for recovering model payloads.

## 3. What “AAA quality” means here

AAA is an acceptance standard, not a marketing adjective. A system is not production-ready merely because a class exists or a feature appears in a document.

### Player feel
- Inputs are responsive, buffered where appropriate, cancellable and consistent across supported control methods.
- Movement has coherent acceleration, deceleration, turning, slope handling, landing, crouch clearance and recovery behavior.
- Weapon handling has distinct authored identities, readable recoil, stable aim, reload interruption rules, hit feedback and sound/visual fallback behavior.
- Animation transitions are continuous, layered intentionally and do not fight authored clips or equipment constraints.

### AI and combat
- Perception uses range, field of view, occlusion, stimulus quality and uncertainty.
- Actors never use hidden world state or the player's live transform unless direct perception or a valid report justifies it.
- Memory has provenance, confidence, uncertainty, decay and expiry.
- Squad communication is delayed, bounded, attributable and resistant to loops/duplicate delivery.
- Tactical choices are feasible, role-aware, stable under small input changes and explainable from observed evidence.
- Combat has readable telegraphs, counterplay, recovery windows and difficulty tuning that changes behavior fairly rather than granting omniscience or arbitrary accuracy.

### World and narrative
- Important world changes have explicit causes, stable IDs and persistence rules.
- Evidence quality and uncertainty are communicated honestly; correlated clues must not create fake certainty.
- Mission progression has one authoritative owner. Choices, objectives, inventory and discovered evidence survive save/load coherently.
- Environmental storytelling supports multiple interpretations where intended and never silently rewrites authored truth.
- Content is authored with pacing, safe/unsafe spaces, traversal readability, combat rhythm and narrative payoff in mind.

### Character embodiment
- Body response is localized and proportional: an injured arm should affect that arm's actions, not arbitrarily cripple every action.
- Procedural animation is additive, bounded, deterministic where possible and safely disabled when rig bindings are incomplete.
- Weapon grip, hand placement, foot contact, look direction, secondary motion and transitions must respect the actual rig and equipment.
- Physiology-inspired values are gameplay abstractions, not clinical simulation claims.

### Mobile engineering
- Offline operation is complete: no critical campaign path depends on a network request.
- Memory, CPU, GPU, draw calls, overdraw, allocations, load time and save size have explicit budgets and instrumentation.
- Streaming and pooling are bounded and recover cleanly when actors or sectors unload.
- UI supports safe areas, landscape use, touch cancellation, simultaneous movement/look/aim/fire, accessibility and readable feedback.
- Quality settings scale intentionally without changing gameplay truth or save compatibility.

## 4. Engineering rules

1. **Ship vertical slices, not disconnected systems.** A feature must connect data, runtime behavior, feedback, persistence and regression coverage.
2. **Prefer domain models over giant MonoBehaviours.** Keep perception, decision policy, action execution, presentation and persistence separable.
3. **Make time explicit.** Use delta-time or simulation ticks consistently; do not make behavior depend accidentally on frame rate.
4. **Bound every loop and queue.** Cap searches, candidate counts, memory, message queues, history, retries and allocations.
5. **Use deterministic seams.** Extract pure decision and simulation logic from engine-facing adapters so it can be tested independently.
6. **Fail safely.** Missing optional assets, rigs, audio, targets or save fragments must degrade gracefully without corrupting campaign state.
7. **Preserve provenance.** AI knowledge, evidence, content sources, asset licenses and generated outputs must be traceable.
8. **Avoid fake sophistication.** Do not add random noise, hidden difficulty cheats, arbitrary score multipliers or unobservable simulation merely to make code look advanced.
9. **Measure before claiming.** Performance, visual quality, stability and device readiness require recorded evidence on representative hardware.
10. **Document the boundary.** Clearly distinguish implemented, partially integrated, designed-only and verified behavior.

## 5. Definition of done

A production feature is done only when all applicable items are satisfied:
- a player-facing behavior is reachable in the authored campaign;
- edge cases and failure states are specified;
- stable IDs and save migration are handled where persistence is involved;
- automated tests cover invariants, boundaries, determinism and regressions;
- content/asset dependencies and license provenance are recorded;
- performance costs are bounded and instrumentable;
- accessibility and mobile interaction paths are covered;
- logs/telemetry are useful without leaking secrets or requiring connectivity;
- documentation accurately states what is implemented and what remains unverified;
- the integrated experience has been reviewed for pacing, clarity, feel and visual consistency.

## 6. Current campaign truth

The authored catalog contains five chapters and fifteen missions, but only Chapter 01 missions 01-01 through 01-03 are currently connected to playable campaign flow. Chapters 02-05 are previews/design content, not playable chapters. Never describe the complete five-chapter campaign as implemented until each chapter has integrated gameplay, authored spaces, objectives, encounters, narrative, persistence and acceptance coverage.

The first release-quality milestone is a complete, polished Chapter 01 vertical slice. Expand breadth only after that slice demonstrates the intended quality bar.

## 7. Priority order

1. Reliability and completeness of the Chapter 01 playable loop.
2. Enemy perception, memory, squad communication and tactical decision quality.
3. Ajax movement, embodiment, injury feedback and weapon interaction.
4. Inventory, pickups, consumables, equipment load and save consistency.
5. Red Bay world interaction, evidence persistence and causal consequences.
6. Distinct enemy archetypes with licensed, rigged, animated and optimized assets.
7. Campaign expansion chapter by chapter.
8. Visual/audio polish and performance optimization backed by measurement.

A smaller number of deeply integrated, memorable systems is preferable to a large collection of shallow prototypes.
