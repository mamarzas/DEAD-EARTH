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
