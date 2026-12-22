# Causal World Memory — Technical Architecture Specification

**Document class:** implementation-level systems specification  
**Revision:** 1.0  
**Target region:** Red Bay, Chapter 01  
**Status:** technical contract; runtime v1 implements bounded campaign events and provenance-linked Echo Trace player observations. Actor memory, trace degradation, hypotheses and regional simulation remain unimplemented.  
**Related design:** [CAUSAL_WORLD_MEMORY_DESIGN.md](CAUSAL_WORLD_MEMORY_DESIGN.md)  
**Reference scenario:** [red_bay_medical_incident.json](DesignData/red_bay_medical_incident.json)

## 0. Executive decision

Implement a **bounded, append-only causal event ledger with derived regional state**, not a universal simulation and not a giant save-game snapshot.

The authoritative record is a compact sequence of meaningful events. World traces, actor memories, player observations, and investigation hypotheses are projections derived from that record, each with a distinct epistemic status.

This separation solves the central design problem: the simulation may know that a door was forced, an enemy may know only that it heard an impact, and Ajax may know only that the door is damaged. These are three different facts. Conflating them creates omniscient enemies, magically informed protagonists, and investigations that are merely disguised answer keys.

### Non-negotiable invariants

1. **Truth is not knowledge.** A world event does not automatically become an actor memory or player observation.
2. **Perception is provenance-bound.** Every knowledge update names the sensor, source, confidence, and time at which it was acquired.
3. **Causality is explicit.** Derived events reference their parent event IDs; cycles are rejected.
4. **Investigation is uncertain.** Hypotheses can coexist, contradict one another, and remain unresolved.
5. **Simulation is bounded.** Only meaningful state transitions enter the persistent ledger.
6. **Campaign ownership stays singular.** Authored mission progression remains owned by the existing campaign authority.
7. **Replay is deterministic.** Given the same ordered event stream, content revision, and simulation ruleset, regional projections must reproduce the same result.

## 1. Repository integration map

The current repository already has several adjacent systems. The new architecture must extend them rather than create competing authorities.

| Existing subsystem | Verified responsibility | Integration contract |
|---|---|---|
| `EnemyCombatBrain` | Visual awareness, suspicion, investigation, last-known-position confidence, combat decisions | Preserve as the active tactical state machine. Feed it perception observations and bounded memory; do not replace it with a second enemy brain. |
| `EnemySquadCoordinator` | Delayed patrol-group information exchange | Extend the information payload with source/time/uncertainty. Never broadcast the global event ledger to every actor. |
| `PerceptionNoiseBus` / `CombatNoiseBus` | Existing sensory stimulus routes | Treat emissions as transient stimuli. A receiver creates an actor observation only after applying its own hearing, obstruction, range, and masking rules. |
| `EchoTraceInteractable` | Persistent trace discovery, audio playback, first-discovery event | Keep discovery and replay behavior. Publish a player observation only when the interaction genuinely reveals the fragment; do not infer the whole incident from the collectible. |
| `CampaignDirector` | Authoritative authored missions, choices, evidence IDs, endings | Remains the only campaign progression owner. Investigation hypotheses may contribute evidence through an explicit adapter, never by directly mutating mission state. |
| `AdventureSaveSystem` | Versioned JSON save, validation, backup recovery; current schema version is 3 | Add an optional simulation payload through a deliberate schema migration. Do not overload campaign arrays with world simulation state. |
| `LandingIsland` / `Landing.json` | Region data, collision/navigation source and streamed visible prop sectors | Use stable authored region/trace IDs independent of runtime object instances or sector load order. |

### Explicit non-goals

- Do not create another quest, mission, or campaign progression service.
- Do not use the player's journal as the authoritative evidence database.
- Do not let an enemy query the world ledger to discover events it did not perceive.
- Do not persist particles, individual footsteps, every frame of movement, or every ambient sound.
- Do not retrofit every existing prop as a forensic trace in the first release.

## 2. Epistemic model: five distinct records

### 2.1 WorldEvent — what happened

An immutable record of a meaningful state transition.

Required fields:

| Field | Type | Constraint |
|---|---|---|
| `eventId` | string | Globally unique, stable, never reused |
| `schemaVersion` | integer | Positive |
| `regionId` | string | Authored region key |
| `tick` | integer | Monotonic simulation tick within the campaign |
| `sequence` | integer | Strictly increasing tie-breaker within a tick |
| `eventType` | enum/string | Versioned vocabulary |
| `sourceId` | string/null | Actor, object, weather process, or unknown |
| `targetIds` | string[] | Affected entities |
| `position` | vector3/null | Quantized region-local coordinates |
| `parentEventIds` | string[] | Causal parents; must already exist |
| `payload` | object | Type-specific, bounded and versioned |
| `persistence` | enum | transient / session / campaign |
| `rulesetRevision` | string | Simulation/content revision |

A WorldEvent is a simulation fact, not a narrative interpretation. It may still be uncertain whether an event was caused by a human, an animal, or structural failure; that uncertainty belongs in the source field and later hypotheses.

### 2.2 WorldTrace — what remains

A persistent, inspectable consequence of one or more events.

Required attributes:
- stable `traceId`, region and spatial anchor;
- material/trace class;
- creation event IDs;
- current condition and degradation parameters;
- visibility and access conditions;
- discoverability channels (visual, acoustic, olfactory, tactile, document);
- whether the trace is mission-critical, optional, or decorative;
- alteration/destruction history.

A trace is not itself proof of a cause. A displaced trolley may be compatible with evacuation, panic, or later looting.

### 2.3 ActorObservation — what an actor knows

An observation is generated by a receiver, never copied directly from the event.

Required attributes:
- observer ID;
- stimulus/event reference;
- acquisition tick;
- sensor channel;
- estimated location and uncertainty radius;
- confidence;
- source quality;
- expiry/decay profile;
- optional communicated-by actor ID.

The receiver's sensory model decides whether the stimulus is detectable. A blocked line of sight, rain masking sound, distance, actor damage, and species-specific sensitivity must influence acquisition.

### 2.4 PlayerObservation — what Ajax has discovered

This is a separate record from an ActorObservation. It is created only after the player has an actionable opportunity to perceive or inspect the trace.

Store:
- observation ID and trace ID;
- acquisition tick;
- interaction depth (noticed / examined / reconstructed);
- channels used;
- raw observation facts;
- uncertainty and missing data;
- whether an authored Echo Trace fragment was played.

Do not store the designer's hidden explanation as the observation text.

### 2.5 Hypothesis — what the player thinks happened

A hypothesis is an editable inference over PlayerObservations.

It stores:
- hypothesis ID and incident ID;
- a versioned causal claim;
- supporting and contradicting observation IDs;
- prior and posterior confidence bands;
- unresolved assumptions;
- alternative hypothesis IDs;
- last revision tick;
- whether the player explicitly pinned or submitted it.

The player's chosen explanation must never rewrite WorldEvents. A mistaken theory remains a mistaken theory, not a new world fact.

## 3. Causal event graph

The event ledger forms a directed acyclic graph (DAG).

### 3.1 Edge semantics

An edge A → B means event B would not have occurred in the same form without event A. Mere temporal order is not sufficient.

Example:
- `player.noise` → `blacktide.heard_stimulus`
- `blacktide.heard_stimulus` → `blacktide.investigated_location`
- `player.ignited_fuel` → `facility.fire_started`
- `facility.fire_started` → `smoke.plume_changed`
- `smoke.plume_changed` → `blacktide.visual_detection_degraded`

Do not connect events merely because they happened near one another.

### 3.2 Deterministic ordering

Sort by (campaign tick, sequence, event ID). When multiple systems propose events during the same tick, assign sequence numbers through one ledger writer. Parent IDs must resolve before commit.

Reject:
- missing parent IDs;
- self-parenting;
- causal cycles;
- duplicate event IDs with different payload hashes;
- events from a future tick;
- non-finite spatial values.

### 3.3 Idempotency

Each event producer supplies a stable idempotency key, for example:
`region.redbay-clinic.generator.power-loss.incident-01`.

The ledger guarantees one committed event per idempotency key. A repeated trigger returns the existing event reference and does not apply the world mutation twice.

## 4. Inference model

The investigation layer should use likelihood ratios and explicit evidence dependencies, not arbitrary additive "clue points".

For a hypothesis H and observation E:

`PosteriorOdds(H | E) = PriorOdds(H) × LikelihoodRatio(E | H)`

where:

`LikelihoodRatio(E | H) = P(E | H) / P(E | not-H)`

For multiple observations, naive multiplication is valid only when observations are conditionally independent given H. In a physical scene, clues often share a cause. A broken lock and splintered door are correlated and must not count as two fully independent confirmations.

### 4.1 Practical implementation

1. Group observations by causal evidence family (door damage, movement traces, documents, audio, biological residue).
2. Within a family, compute a capped family likelihood contribution.
3. Combine family contributions in log-odds space.
4. Apply an evidence reliability coefficient based on trace condition and observation quality.
5. Clamp the final result to authored confidence bands.
6. Preserve contradictions instead of averaging them away.

A safe scoring form for one evidence family is:

`familyLogLR = clamp(sum(weight_i × logLR_i), -cap, +cap)`

The incident author supplies calibrated likelihood ratios for each hypothesis/evidence-family pairing. Do not invent a probability from a clue count.

### 4.2 Confidence presentation

Use three player-facing states:
- **Weakly supported:** evidence is compatible but non-specific.
- **Supported:** multiple reasonably independent families favor the claim.
- **Strongly supported:** independent evidence families align and important contradictions have been addressed.

Use **Unresolved** when the evidence cannot discriminate between alternatives. Avoid showing percentages such as 87.3% unless the underlying model is empirically calibrated and the UI explains what the number means.

### 4.3 Evidence quality

Evidence reliability should be a product of interpretable factors, not a hidden difficulty multiplier:

`reliability = materialIntegrity × exposureSurvival × observationQuality × provenanceQuality`

Each factor is normalized to [0,1]. The product is conservative: one badly compromised stage lowers confidence. The UI should explain the compromised factor (for example, "rain-distorted surface trace") rather than simply showing a lower score.

## 5. Trace degradation model

Use material-specific exposure, not one universal timer.

For a trace with normalized integrity I:

`I(t) = I0 × exp(-k_material × exposureDose)`

`exposureDose = Σ(channelIntensity × channelDuration × susceptibility)`

Candidate channels:
- rainfall / flowing water;
- wind abrasion;
- heat;
- sunlight / UV;
- foot traffic;
- scavenger disturbance;
- deliberate human alteration.

The coefficient table is content data and should be tuned by trace class. Example: paper is highly vulnerable to water; a deep tool mark in metal is not. Rain should not erase a protected interior footprint at the same rate as a shallow outdoor dust print.

Important: degradation changes the **trace**, not the historical event. The event that a footprint was made remains in the ledger even after the physical trace is no longer discoverable.

## 6. Bounded actor memory

### 6.1 Memory record

An actor memory is a compact estimate, not a copied event:

`Memory = (source, estimatedPosition, covariance, confidence, channel, acquiredTick, lastUpdatedTick, expiryTick)`

For location uncertainty, use a scalar radius for the first slice. A full covariance matrix is unnecessary until behavior actually uses directional uncertainty.

### 6.2 Confidence decay

A simple exponential decay is suitable:

`confidence(t) = confidence0 × exp(-lambda × elapsed)`

Use different lambda values by information type:
- fresh visual contact: slow decay;
- distant sound bearing: faster decay;
- second-hand squad report: faster decay and larger location uncertainty;
- scent/residue: material- and weather-dependent persistence.

A new observation fuses with existing memory only if it is plausibly about the same source. Otherwise keep separate memory entries; do not average two unrelated noises into one phantom target.

### 6.3 Communication protocol

A squad report contains:
- reporter ID;
- observed stimulus class;
- estimated position and uncertainty;
- confidence;
- acquired tick;
- report tick;
- maximum hop count;
- provenance chain.

Each relay:
- adds delay;
- reduces confidence;
- increases uncertainty;
- decrements hop count;
- cannot increase source fidelity.

A receiving actor decides whether the report is credible and actionable. The squad coordinator must not grant every member perfect target coordinates.

### 6.4 Player-pattern adaptation

Adaptation must be causal and bounded. Track a small set of repeated, observable behaviors (for example: repeated use of the same exit class after a chase). Do not learn hidden player intentions or infer actions from telemetry the enemy could not observe.

Require at least N observations across distinct encounters before changing a policy. Apply hysteresis so one unusual action does not flip the enemy's strategy. The countermeasure should be local and reversible, not a global permanent hard-counter.

## 7. Regional social and ecological model

Represent Red Bay as a small dependency graph, not a full agent-based city simulator.

### 7.1 Infrastructure graph

Nodes represent services or places: hospital, clinic, water pump, substation, shelter, transit hub, radio relay, market.

Edges represent dependencies or flows:
- electrical supply;
- potable water;
- patient transfer;
- food supply;
- communication;
- shelter capacity.

Each edge has direction, capacity band, and failure mode. A node failure propagates only along explicit edges. A closed hospital should not magically affect an unrelated neighborhood with no dependency path.

### 7.2 Population response

For the first slice, use regional aggregate state:
- active threat pressure;
- shelter occupancy band;
- resource scarcity band;
- alert level;
- migration direction;
- last major event tick.

Do not simulate every civilian continuously. Individual named survivors remain authored characters and are not replaced by aggregate population logic.

## 8. Persistence architecture

### 8.1 Three persistence tiers

| Tier | Examples | Storage policy |
|---|---|---|
| Transient | sound pulses, particles, short perception candidates | memory only; never saved |
| Session | local actor memories, temporary search areas, short-lived smoke | compact checkpoint snapshot if useful; otherwise recompute |
| Campaign | discovered observations, major trace state, meaningful destruction, regional summaries, submitted hypotheses | versioned save payload |

### 8.2 Event compaction

The ledger is not an infinite history. Compact by region and age:

- Keep all campaign-persistent events that explain a still-relevant trace, choice, or mission consequence.
- Fold low-value old events into a regional summary with source event IDs and summary revision.
- Never compact away an undiscovered mission-critical trace's provenance.
- Keep player observations and hypothesis revisions independently of transient world event retention.
- Retain a deterministic replay seed and ruleset revision for any region represented by a summary.

### 8.3 Save compatibility

The existing save format is schema version 3. The first implementation should add a nullable `worldMemory` payload and increment the schema only when actual serialized fields are introduced.

Migration rules:
1. A v3 save loads with an empty world-memory state.
2. Campaign progress, discovered Echo Trace IDs, inventory, checkpoints, and choices remain unchanged.
3. Unknown future world-memory schema versions are preserved or safely ignored without corrupting the rest of the save.
4. Corrupt optional world-memory data must not invalidate a valid campaign save.
5. A new campaign clears world-memory campaign state, but not static authored incident definitions.
6. Backup recovery must treat the world-memory payload as optional and validate it independently.

### 8.4 Storage budget

Initial target per active region:
- ≤ 128 persistent event records after compaction;
- ≤ 48 live trace records;
- ≤ 32 player observations;
- ≤ 8 hypothesis records per incident;
- ≤ 8 memory records per active actor;
- ≤ 4 KB regional summary payload.

These are initial budgets, not measured claims. Instrument serialized byte size and load/compaction time before increasing them.

## 9. Scheduling and performance envelope

The system is event-driven. Avoid polling every trace or actor every frame.

| Work | Trigger / cadence | Initial budget |
|---|---|---|
| Event validation and commit | On meaningful state transition | O(number of parents), bounded |
| Trace degradation | Region weather/exposure update | Batch update; no per-frame loop |
| Player evidence query | On inspect/reconstruct interaction | ≤ 24 nearby candidates |
| Hypothesis update | When a new observation is committed | ≤ 8 hypotheses × ≤ 32 observations |
| Actor memory decay | Existing perception/decision cadence | Update only active actor memories |
| Squad message delivery | Existing delayed intel cadence | bounded queue; max 1 relay hop in slice |
| Regional aggregate update | Major event or region re-entry | event-driven |

The first vertical slice should have no more than one active incident, one adaptive enemy archetype, and one weather exposure channel at a time. This isolates causality before increasing system interactions.

## 10. Red Bay medical incident: reference implementation contract

The accompanying JSON fixture defines:
- one incident and its unresolved historical truth;
- a directed event graph;
- seven discoverable traces;
- player observation gates;
- three competing hypotheses;
- likelihood ratios grouped by evidence family;
- material-specific degradation;
- one Blacktide perception and communication case;
- acceptance tests.

The fixture is intentionally not a complete story solution. The player's evidence should support a conclusion without forcing it.

### 10.1 Required player path

1. Notice the displaced trolley and damaged service door.
2. Inspect at least one of the two, creating PlayerObservations.
3. Find the water-damaged transfer sheet or hear the Echo Trace.
4. Compare at least two explanations.
5. Leave the facility and cause or witness one local persistent event.
6. Return after a weather exposure change.
7. Observe that one outdoor trace degraded while protected indoor evidence survived.
8. Encounter an actor whose search behavior is consistent with the stimulus it actually perceived, not the hidden incident history.

### 10.2 Failure cases to test

- Duplicate trigger fires twice in one frame.
- Region unloads between event creation and persistence commit.
- Parent event is missing after save recovery.
- Trace is altered before inspection.
- Two clues share one causal source and would otherwise double-count.
- Actor receives a report after its expiry.
- Squad relay loops back to the original reporter.
- Weather exposure changes during a save boundary.
- Player inspects a trace while a scene transition begins.
- Optional evidence is destroyed before the player reaches it.
- Old save has no world-memory payload.
- New content revision removes a trace ID referenced by an old save.

## 11. Verification strategy

### Domain invariants

- Event IDs and idempotency keys are unique.
- Causal graph is acyclic.
- Parent events precede child events.
- Actor knowledge has valid observer/source provenance.
- Player observations require an actual discovery action.
- Hypotheses reference existing observations.
- Evidence family caps prevent correlated-clue inflation.
- Trace integrity stays within [0,1].
- Confidence decay is monotonic absent a new observation.
- Communication never increases confidence or decreases uncertainty.
- Campaign state is unchanged by loading a v3 save without world memory.

### Deterministic scenario tests

Run the same incident event sequence twice with the same ruleset revision and seed. Compare:
- final trace integrity;
- regional aggregate state;
- actor memory estimates;
- observation IDs;
- hypothesis confidence bands;
- serialized campaign-persistent payload.

All outputs must match. A content or ruleset revision change must be explicit and versioned.

### Acceptance gates

**Gate A — epistemic correctness**
- No enemy reacts to hidden WorldEvents.
- No player hypothesis is promoted to world truth.
- Every displayed clue has trace and observation provenance.

**Gate B — causal correctness**
- Every derived event has valid parents.
- Repeated producers are idempotent.
- Weather changes trace integrity according to material profile.

**Gate C — persistence correctness**
- Old saves remain loadable.
- Major consequences survive region unload/re-entry.
- Optional simulation corruption cannot destroy campaign progress.

**Gate D — player comprehension**
- A player can explain why an actor investigated a location.
- At least two incident hypotheses remain viable after the first two clues.
- The player can finish the incident without optional evidence.
- The game communicates uncertainty without presenting a fake scientific certainty.

## 12. Delivery plan and exit criteria

### Milestone 1 — Contract validation
Finalize event vocabulary, JSON schema, incident fixture, ID rules, and deterministic test vectors. No broad content authoring.

**Exit:** fixture validates; causal graph and evidence dependencies are internally consistent.

### Milestone 2 — Evidence projection
Create PlayerObservations from a subset of existing Echo Trace and inspect interactions. Keep CampaignDirector as the authored progression authority.

**Exit:** observation provenance survives save/load and does not auto-complete a mission.

### Milestone 3 — Persistent regional consequences
Persist two or three high-value trace changes and one material degradation channel.

**Exit:** return visit reproduces the same state and no duplicate event is applied.

### Milestone 4 — Perception-bounded actor memory
Extend the current stimulus and delayed squad-intel concepts with provenance, uncertainty, decay, and hop limits.

**Exit:** an actor's investigation destination can be explained entirely by observations it acquired or valid reports it received.

### Milestone 5 — Hypothesis inference
Add evidence-family likelihood ratios and contradiction-aware presentation.

**Exit:** correlated clues do not inflate confidence; unresolved cases remain unresolved.

### Milestone 6 — Regional network effects
Add one small infrastructure dependency chain and one aggregate population response.

**Exit:** a node failure propagates only through authored dependency edges and creates a readable player consequence.

## 13. Final design rule

**The event ledger knows what happened. Actors know what they perceived. Ajax knows what he discovered. The player believes what the evidence supports.**

Those four layers must never collapse into one.
