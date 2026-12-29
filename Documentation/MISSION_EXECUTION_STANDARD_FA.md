# DEAD-EARTH — Mission Execution Standard

**Status:** mandatory project-wide execution contract  
**Applies to:** all human and AI-assisted engineering, world-building, content, art, audio, narrative, QA and production missions  
**Primary objective:** every accepted mission must move the shipped game forward through a concrete, integrated player-facing result.

## 1. The governing rule: build, complete, integrate

A mission is not successful because an audit was written, a problem was listed, a plan was proposed, or code was added without a reachable player-facing effect. The primary output must be one or more of:

- a new authored and integrated playable space, route, encounter, interaction, asset or campaign beat;
- a previously incomplete system brought through its missing implementation and integration stages;
- a real defect repaired with regression coverage and verified behavior;
- an existing map, scene or gameplay loop materially improved and connected to its runtime owners.

Inspection, analysis, documentation and tests are mandatory supporting activities. They are not substitutes for implementation except when a hard external blocker makes safe implementation impossible. In that case, complete all safe preparatory work and record the precise blocker and the next executable step.

## 2. Deep reasoning and production planning

Use the highest reasoning and planning effort available for substantial missions. Before implementation, form an explicit model of:

1. **Product intent:** player-facing problem/opportunity, campaign position, expected emotional and gameplay effect.
2. **Canon and continuity:** approved lore, timeline, character motivations, mission objectives, existing choices and immutable facts.
3. **Architecture:** authoritative runtime owners, data contracts, scene/build pipeline, save/load, event flow, asset loading and existing extension points.
4. **Dependencies:** packages, tools, importers, assets, licenses, GUIDs, references, CI and external services.
5. **Spatial/physical constraints:** world scale in meters, coordinate spaces, traversal feasibility, gravity/height, collision, sight lines, acoustics, lighting and interaction reach.
6. **Platform budgets:** Android CPU/GPU/memory/storage/bandwidth, draw calls, overdraw, allocations, load time, streaming and thermal constraints.
7. **Risk and compatibility:** stable IDs, save migration, offline behavior, deterministic behavior, failure modes, rollback and adjacent systems.

Use mathematics and measurable engineering where it improves decisions: distances and slopes, route costs, visibility/occlusion, encounter timing, audio attenuation, memory/CPU budgets, complexity bounds and performance measurements. State assumptions and units. Do not invent precision when source data or runtime measurements are unavailable.

Convert the goal into ordered implementation stages. Each stage must name its output, dependencies, acceptance criteria, tests, risk controls and evidence required to advance. Prefer a complete vertical slice with a narrow scope over a broad collection of disconnected prototypes.

## 3. Map and world production — highest content priority

Map work is a production task, not a passive review. For every map mission:

- inspect the canonical scene, generator/builder, authored layout/profile data, world-scale conversion, sector streaming and current runtime consumers;
- evaluate macro layout, playable footprint, insertion/extraction, primary and alternate routes, loops, shortcuts, vertical traversal, landmarks and navigation readability;
- evaluate micro layout: cover spacing, hard/soft cover, choke points, flank paths, sight-line lengths, occlusion, patrol anchors, spawn safety, encounter arenas, objective interaction space and recovery areas;
- validate traversal geometry: colliders, slopes, stairs/ladders, NavMesh connectivity/links, fall prevention, blocked-state behavior and safe fallbacks;
- add meaningful environment storytelling and set dressing that supports the established lore without silently changing canon;
- connect objectives, interactables, enemy perception/patrols, world consequences, audio zones, lighting and mission progression to their existing authoritative systems;
- preserve streaming boundaries and keep per-sector activation, pooling, memory and rendering costs bounded;
- when a gap is confirmed, implement a bounded improvement in the same mission where safe; do not end with a map critique alone.

A visual landmark is not a traversable route. A scene file is not proof of a playable level. A generated blockout is not a finished mission. Keep these states distinct.

## 4. System completion and content expansion

For systems, identify the actual missing player-visible behavior and complete its end-to-end chain: authored data → runtime ownership → input/AI trigger → world state/consequence → feedback (visual, animation, UI, audio) → persistence where needed → regression tests.

For assets, verify source, license, dimensions, scale, pivots, orientation, materials, texture memory, LOD/collision needs, import settings and runtime loading path. Never add an isolated asset that has no documented integration consumer. Preserve approved character identity and existing asset GUIDs.

For audio, specify and implement event ownership, start/stop conditions, duration, frequency/spectral role, dynamics, layering, spatialization, attenuation, reverb, transitions, fallback and Unity mixer/runtime integration. A sound file without event wiring and mix validation is not complete.

For VFX, define spatial extent and six-direction behavior, scale, intensity, velocity, timing, lighting response, occlusion, environmental interaction, pooling and mobile cost. A particle prefab alone is not a complete effect.

## 5. Execution workflow

1. **Select:** choose one high-value, implementable task based on player impact, dependencies, risk and production priority.
2. **Inspect:** verify the live repository/branch, relevant source, assets, tools, packages, tests and docs. Do not trust stale status snapshots.
3. **Reason and plan:** map ownership/dependencies, define scope, stages, measurable acceptance criteria and failure handling.
4. **Implement:** make real changes on a focused branch; preserve stable IDs/GUIDs and existing behavior.
5. **Integrate:** wire content and systems into canonical scenes, runtime services, campaign flow, save/load, build pipeline and feedback systems as applicable.
6. **Validate:** run actual available validators/tests/CI and Unity/device gates where available. Record exact commands/results and commit SHA. Never report unrun gates as passed.
7. **Review:** inspect the diff for regressions, duplicated owners, unused assets, unbounded work, broken references, canon drift and mobile cost.
8. **Deliver:** open a focused PR; update project status/knowledge base with evidence, limitations and the next concrete task. Never push directly to `main` or merge without the project's required review/approval.

## 6. Definition of done

A mission may be called complete only when:

- the intended player-facing result exists in canonical project content/source;
- runtime/build/content integration is present, not merely described;
- stable identifiers, GUIDs, save compatibility, licensing and offline constraints are preserved;
- relevant regression and boundary tests have been added and executed where possible;
- available CI/static checks pass on the exact candidate commit;
- Unity import/compile/PlayMode/build/device checks are reported separately and are not implied by source-level checks;
- performance and resource costs are bounded or explicitly measured as pending;
- project status and handoff records match the actual evidence;
- any remaining blocker is precise, owned and actionable.

## 7. Mission proposal / Agent handoff contract

An external Agent or scheduled prompt may propose a mission, but it is not an authority on project truth and does not authorize unsafe changes. Treat every proposal as a candidate. Reconcile it with the latest canonical repository, lore and architecture; accept, refine or reject it; then execute accepted work using this standard. The proposal should request a concrete addition/completion/improvement, not just an audit. The repository and approved project decisions remain authoritative.

## 8. Current map-first execution guidance

The repository's existing world roadmap and map documentation remain authoritative for scope and architecture. In particular, do not bypass the documented Route Graph/scene traversal separation, coordinate-space rules, 24 m sector streaming, canonical campaign IDs, or the Chapter 01 quality milestone. A map mission should target a small, testable spatial/gameplay vertical slice and should not promote Chapter 02 blockout or other design-only content to playable status without actual scene/runtime integration and acceptance evidence.


## 9. Full production execution framework

This section expands the discipline gates required for substantial content and feature missions. It does not override existing project architecture, canon, platform targets or the authoritative world roadmap.

### 9.1 World and map production gates

Treat a map as a connected spatial/gameplay product, not a collection of meshes. Plan and validate:

- **Macro composition:** playable boundary, district/sector topology, entry and extraction, primary/secondary loops, dead ends, shortcuts, vertical layers, landmarks, pacing curve and readable navigation hierarchy.
- **Micro composition:** cover type and spacing, combat envelopes, choke points, flank/recovery routes, objective interaction clearance, traversal affordances, spawn/extraction safety, enemy staging and player regroup areas.
- **Interiors and exteriors:** entrances/exits, thresholds, door states, room connectivity, occlusion, floor/ceiling clearance, stair/ladders, roof access, underground links and transition/loading behavior.
- **Traversal correctness:** collision volumes, slope/step limits from project controller constraints, NavMesh connectivity and links, jump/fall handling, stuck recovery, one-way drops and reachable objective checks. Validate route connectivity as a graph; every required objective must be reachable from valid insertion states, and extraction must be reachable after required state transitions.
- **AI compatibility:** nav coverage, patrol anchors, perception/sound propagation, line-of-sight breaks, cover usability, crowd bottlenecks, spawn exclusion volumes and deterministic fallback behavior.
- **World coherence:** environmental storytelling, material/weather continuity, damage/degradation logic, faction traces and prop placement must reinforce approved lore without adding unauthorized canon.
- **Runtime integration:** canonical scene/build registration, sector streaming, address/resource resolution, objective/event bindings, save state, lighting probes, audio zones and mission progression must use existing authoritative owners.
- **Performance:** measure or estimate only with explicit provenance. Track sector resident memory, mesh/texture budgets, draw calls, overdraw, shadow casters, physics contacts, AI agents, loading/streaming spikes and thermal risk against the project's actual Android baseline. Do not invent universal numeric budgets.

A map deliverable must state its maturity honestly: concept, blockout, art pass, traversal-integrated, gameplay-integrated, QA-validated or release-ready. Advancing a maturity state requires evidence for its gates.

### 9.2 AI, encounter and gameplay gates

Every encounter addition must define player intent, enemy roles, approach/readability, escalation, counterplay, fail/recovery states and exit conditions. Verify that AI perception is limited to valid sensory inputs/reports, navigation is feasible, tactical decisions are role-aware and stable, and spawn logic cannot create unavoidable damage or immediate detection. Test edge cases: unreachable targets, lost line of sight, blocked routes, despawn/stream boundaries, simultaneous triggers, death/reload and save restoration. Keep authored enemy appearances distinct from unique model families and runtime archetypes.

### 9.3 Character, animation and interaction gates

Character work must preserve approved identity, proportions, equipment and visual canon. Validate rig hierarchy, bind pose, retargeting, root-motion ownership, locomotion transitions, hit reactions, weapon/hand alignment, interaction reach, foot contact and animation-event safety. Human rendering must use physically plausible skin response and natural microvariation where appropriate; pores, SSS, roughness variation and imperfections must remain consistent with lighting and platform budgets rather than being post-process decoration. Gameplay interactions require explicit state ownership, interruption rules, input feedback, animation synchronization and failure recovery.

### 9.4 Environment art, materials and asset gates

For each imported/generated asset record source and rights, intended use, dimensions, real-world scale, coordinate orientation, pivot, topology, UVs, texture formats/resolutions, shader compatibility, material instances, collision policy, LODs, occlusion behavior, import settings and runtime loading path. Validate visual quality under project lighting and at target camera distances. Preserve Unity GUIDs and metadata. Generated or third-party assets remain quarantined until provenance, license and technical checks pass. No asset is considered integrated until a real scene/prefab/runtime consumer references it and automated reference checks pass.

### 9.5 Audio production gates

Define the event owner and trigger/stop lifecycle; duration and transition behavior; frequency-spectrum role; loudness/dynamic range; layer relationships; 2D/3D spatialization; distance attenuation; occlusion/obstruction; reverb zones; mixer routing/ducking; concurrency/voice limits; pooling; fallback; and offline resource resolution. Check loop seams, clipping, masking, phase issues where relevant, and transitions across streaming boundaries. Validate event IDs and manifest-to-resource resolution. A source file or authored cue without runtime event wiring is not complete.

### 9.6 VFX, lighting and weather gates

Specify effect origin, local/world space, six-direction extent, scale, velocity, intensity, duration, timing, particle bounds, collision response, environmental interaction, lighting/emission response, transparency/overdraw, pooling and shutdown conditions. Validate visibility and readability in day/night and relevant weather states, camera exposure, shadow behavior, fog/volumetrics and mobile GPU cost. VFX must communicate gameplay state and must not obscure critical threats or objectives. Lighting and weather changes must respect baked/realtime ownership and streaming.

### 9.7 UI, accessibility and feedback gates

Every new mechanic or objective needs legible state feedback through the project's existing UI architecture. Check safe areas, aspect ratios, touch targets, text scaling/localization, contrast, color-independent cues, subtitle/audio settings, pause/resume, low-performance behavior and error/recovery messaging. Do not introduce a parallel HUD or input owner.

### 9.8 Narrative and environmental storytelling gates

Narrative additions must be checked against the campaign bible, chronology, character knowledge, faction motivations, mission objectives, choices and endings. Preserve mystery and information provenance; do not grant characters knowledge they could not possess. Environmental clues must have a deliberate discovery path, spatial placement and optionality policy. Any canon-changing beat requires explicit approval; otherwise write compatible non-canonical or ambient detail and label it accordingly.

### 9.9 Production planning and dependency control

Select work using a transparent priority model: player impact, critical-path value, risk reduction, dependency readiness, effort and validation feasibility. Break large work into independently reviewable vertical slices. Each task records an owner, parent/child dependencies, touched systems/assets, acceptance tests, rollback boundary and evidence. Before parallelizing, identify shared files, scene ownership, stable IDs, asset GUIDs and integration bottlenecks; serialize conflicting edits. Agents may propose and specialize, but the canonical repository and approved decisions remain the sole source of truth.

### 9.10 Quantitative acceptance and evidence

Use measurable criteria where the project exposes reliable data: route graph reachability, traversal time ranges, sightline distributions, cover availability, spawn-to-player minimum distance, NavMesh coverage, audio attenuation curves, resident memory, draw calls, frame-time percentiles and load/stream latency. Define units, sample conditions, hardware, scene state and measurement method. If the project lacks a baseline, first establish one; do not fabricate target numbers. Separate static/source validation, automated tests/CI, Unity import/compile, EditMode, PlayMode, Android build and physical-device profiling. Record exact commit and results for each gate.

### 9.11 Definition of production-ready content

A content item is production-ready only when its approved purpose and ownership are clear; provenance and compatibility are verified; it is integrated into the canonical pipeline and a real player-facing flow; all relevant edge cases have acceptance tests; measurable performance fits the verified platform budget; and evidence is recorded. A visually convincing render, isolated prefab, data file, generator output or design document alone does not satisfy this definition.
