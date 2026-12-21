# DEAD-EARTH — Causal World Memory Design

**Status:** proposed design / implementation contract  
**Scope:** a unified world-simulation and investigation layer for Red Bay  
**Design principle:** the world records consequences, not explanations.

> The world doesn't tell the player what happened. It leaves enough evidence for the player to infer what might have happened.

This document proposes a coherent system, not a claim that the runtime already implements it. The current Echo Trace flow is a persistent discovery-and-replay interaction. The design below extends that foundation without pretending that evidence reconstruction, causal simulation, adaptive ecology, or subjective memory already exist.

## 1. Product goal

Make DEAD-EARTH feel like a place with a past and a future. Player actions, enemy observations, environmental changes, and human history should form one causal chain. The player investigates the traces of that chain while surviving its next consequences.

The system has three responsibilities:

1. **World Memory** records meaningful events and the persistent traces they leave.
2. **Causal Inference** connects observations into competing explanations with explicit uncertainty.
3. **Adaptive World** lets actors and local environments respond to information they could plausibly have observed.

These are not three independent minigames. They are three views of the same event history.

## 2. The unified loop

`Action → Event → World change → Evidence → Inference → Adaptation → New event`

Example:

1. Ajax enters an abandoned Red Bay facility and makes noise.
2. Nearby Blacktide actors receive a sensory stimulus according to distance, obstruction, and ambient noise.
3. An actor investigates; its movement changes local objects and leaves fresh traces.
4. Ajax triggers a fire while escaping. Heat, smoke, visibility, and traversable routes change locally.
5. Other actors react only to the signals they can perceive. Some relocate; others investigate.
6. Rain later cools the fire, alters surface traces, and moves light debris through drainage.
7. When Ajax returns, the location contains a persistent record of the incident: altered props, damaged routes, residue, and actor traces.
8. The player compares those traces with older evidence and may revise an earlier explanation.

The key is causal continuity. A fire should not be a one-off visual effect; it should become a cause that produces several readable, bounded consequences.

## 3. Core domain model

The design should use stable identifiers and explicit provenance. Avoid storing a prewritten answer as if it were an observed fact.

### 3.1 World Event

A World Event is a compact record of something that happened.

| Field | Meaning |
|---|---|
| `eventId` | Stable unique identifier |
| `eventType` | Movement, impact, discovery, ignition, weather change, attack, migration, etc. |
| `time` | World-time interval, not a real-world timestamp |
| `location` | Spatial region and optional local position |
| `instigator` | Actor, environmental process, or unknown |
| `targets` | Affected actors, objects, or regions |
| `causes` | Known parent event IDs |
| `confidence` | Confidence in the event record, not in its interpretation |
| `persistenceClass` | Transient, session, or campaign-persistent |
| `provenance` | Direct observation, sensor inference, authored history, or player hypothesis |

An event record describes what the simulation knows. It must not silently convert a guess into canon.

### 3.2 World Trace

A World Trace is a surviving consequence that can be inspected later: displaced furniture, a damaged lock, a residue patch, a broken light, a blood trail, disturbed dust, or an audio remnant.

Each trace stores:
- the event or events that may have produced it;
- its age and degradation;
- environmental exposure;
- visibility and discoverability conditions;
- whether it can be altered or destroyed;
- the evidence channels through which it can be interpreted.

A trace can have multiple plausible causes. A broken door alone does not prove an attack.

### 3.3 Evidence Observation

An Evidence Observation is what Ajax or the player actually detects. It is separate from the underlying trace.

For example, a trace may exist behind a blocked cabinet, but it is not an observation until the player exposes and examines it. This distinction prevents the investigation layer from granting knowledge the character has not earned.

### 3.4 Hypothesis

A Hypothesis is a player-facing explanation assembled from observations.

It contains:
- a question or incident under investigation;
- supporting observations;
- contradicting observations;
- alternative hypotheses;
- confidence band (low / medium / high), not false precision;
- unresolved contradictions;
- optional links to authored narrative evidence.

The system should preserve uncertainty. It should not force one canonical answer when the evidence is genuinely ambiguous.

## 4. Six disciplines, one simulation

### 4.1 Forensic archaeology

Use scene reconstruction and Bayesian-style updating to help the player compare explanations. The system can rank consistency, but must expose the observations that changed the ranking. Do not present invented percentages as scientific certainty.

### 4.2 Subjective memory

Ajax's memories are a separate, subjective evidence channel. A sound, smell, object, or place may trigger a fragment, but the fragment is not automatically an objective recording of the past.

Memory fragments should be:
- cue-driven and discoverable;
- incomplete by design;
- capable of being recontextualized by later evidence;
- clearly distinguished from direct environmental observations.

This creates narrative tension without treating memory as an infallible quest marker.

### 4.3 Adaptive predator intelligence

Actors maintain local, bounded memories of stimuli they personally perceived or received through a plausible communication chain.

They may learn recurring player patterns, but:
- they cannot read player intent;
- they cannot react to events outside their perception;
- stale information decays;
- group knowledge spreads with delay and imperfect fidelity;
- different actor types may interpret the same signal differently.

The goal is believable adaptation, not omniscience or an unbeatable enemy.

### 4.4 Environmental causality

Weather and local conditions modify traces and actor perception. Rain can wash away some surface evidence, expose buried debris, change sound propagation, and make routes harder to traverse. Wind can move smoke and loose material. Temperature can affect fire duration and actor comfort.

Keep the first implementation local and legible. Do not simulate the entire planet to make one alley feel alive.

### 4.5 Civilizational memory

Red Bay's pre-collapse infrastructure should be represented as a network of dependencies: medical services, transport, power, water, commerce, shelters, and communication.

A failure in one node can produce downstream effects. A closed hospital may redirect patients, increase pressure on a nearby clinic, and change which buildings become shelters. These relationships create environmental storytelling with a coherent social history.

### 4.6 Behavioral contagion and ecology

Actor groups can spread alerts, avoidance patterns, and resource-seeking behavior through observable signals. Local populations can shift between patrol, feeding, hiding, migration, and investigation.

This is not a full ecosystem simulator. Model only the behaviors that create readable player-facing consequences.

## 5. System boundaries and ownership

| Module | Owns | Must not own |
|---|---|---|
| World Event Ledger | Event IDs, causal links, persistence policy | Narrative conclusions |
| Trace Registry | Trace state, degradation, discoverability | Player journal presentation |
| Evidence Interpreter | Observation-to-hypothesis relationships | Hidden world truth |
| Actor Memory | Per-actor observed stimuli and decay | Global event history |
| Environmental Response | Local weather/heat/water/smoke effects | Campaign progression |
| Subjective Memory | Ajax memory cues and fragments | Objective forensic records |
| Campaign Director | Mission, choice, and authored evidence progression | General simulation state |
| Save System | Versioned serialization and recovery | Runtime simulation decisions |

Existing campaign progression remains authoritative for authored mission objectives and choices. The new investigation layer must not introduce a second mission owner. Echo Trace remains a narrative collectible and audio interaction; it can later publish an Evidence Observation when the player actually examines/reconstructs it, rather than treating mere visibility as proof.

## 6. Persistence and performance policy

A persistent world does not mean saving every frame or every particle.

Use three persistence classes:

- **Transient:** short-lived sensory stimuli, particles, momentary audio, and temporary perception candidates.
- **Session:** local actor memories, temporary traces, and short-lived environmental state.
- **Campaign-persistent:** meaningful destruction, discovered evidence, major actor migrations, authored incident outcomes, and player-confirmed hypotheses.

Persistence rules:
1. Save state transitions, not continuous animation values.
2. Use stable IDs and versioned data contracts.
3. Bound event history by region and importance.
4. Summarize old low-value events into durable regional facts.
5. Preserve critical evidence and player discoveries across compaction.
6. Never silently discard a trace that is required for a mission or authored conclusion.
7. If a save is partially invalid, recover safely and report which optional simulation history was reset.

The simulation should use local relevance windows. Only actors and environmental processes near active or recently changed regions need high-frequency updates. Distant regions can advance through coarse summaries when revisited.

## 7. First vertical slice: Red Bay incident reconstruction

Build one compact, testable scenario before expanding the whole world. A proposed abandoned medical facility is a suitable candidate if it fits the authored Red Bay map and campaign continuity.

### Authored incident

A group attempted to move patients during a facility emergency. The attempt failed, and the final outcome is intentionally not fully documented.

### Player-facing observations

- a trolley displaced from its normal route;
- a jammed service door;
- a damaged emergency light;
- mixed-age footprints in dust;
- a water-damaged paper record;
- one Echo Trace audio fragment;
- fresh traces left by a currently active threat.

### Competing explanations

- the staff moved patients toward a protected lower level;
- patients attempted to escape without staff coordination;
- a later intruder altered the scene after the original emergency.

The player should be able to support or weaken each explanation. No single observation should solve the incident.

### Dynamic return visit

After the first visit, the player causes or witnesses a local event (for example, a power interruption or a fire in an adjacent space). On returning, the player sees a small number of persistent consequences and at least one changed actor behavior. Weather may alter selected traces, but must not erase all useful evidence.

### Acceptance criteria

- The same meaningful event cannot be recorded twice because of duplicate triggers.
- Every persistent trace has a stable ID and explicit provenance.
- An observation is recorded only after the player can actually perceive or inspect it.
- At least two hypotheses can coexist and show supporting and contradicting observations.
- An actor reacts only to stimuli within its perception or delayed group-information rules.
- Returning to the region shows the saved consequences of the player's earlier action.
- Environmental change modifies a documented subset of traces and perception channels.
- The player can complete the incident without finding every optional trace.
- A missing optional trace does not softlock the campaign.
- Save/load preserves discoveries and major consequences without serializing transient effects.

## 8. Delivery sequence

### Phase 0 — Contracts and instrumentation
Define event, trace, observation, hypothesis, actor-memory, and persistence schemas. Add diagnostics that show why an event or reaction occurred. No broad content expansion yet.

### Phase 1 — Evidence loop
Connect the existing Echo Trace discovery flow to explicit observations. Add trace provenance, degradation metadata, and a small hypothesis board for one authored incident.

### Phase 2 — Local causal consequences
Persist a small set of meaningful world changes and environmental trace degradation. Add return-visit validation.

### Phase 3 — Bounded actor memory
Give one Blacktide archetype perception-bounded memory, delayed local information sharing, and behavior changes that can be explained by observed stimuli.

### Phase 4 — Subjective memory and civilizational context
Add cue-driven Ajax memory fragments and a small Red Bay infrastructure dependency graph. Keep subjective memories visibly distinct from forensic observations.

### Phase 5 — Regional ecology
Expand only after the vertical slice is stable. Add local behavioral contagion and migration rules where they create meaningful choices.

## 9. Non-goals and guardrails

- Not a global, high-fidelity physics or weather simulator.
- Not a medical or neurological simulator.
- Not an omniscient enemy AI.
- Not a procedural plot generator that overwrites authored campaign canon.
- Not a requirement to simulate every NPC continuously.
- Not a system that punishes players for failing to inspect optional evidence.
- Not a claim that every mystery has one objectively provable answer.

## 10. Definition of success

DEAD-EARTH succeeds when players can describe a chain of events they inferred from the world, explain why an enemy changed its behavior, and recognize the consequences of an earlier action when they return to a place.

The strongest moment is not a cutscene explaining the past. It is the player seeing a changed room, remembering what they did, noticing what the weather erased, hearing a familiar sound, and realizing that their first explanation was incomplete.

**The world is the story. The evidence is the interface. Consequences are the memory.**
