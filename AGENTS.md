# Repository instructions for AI coding agents

Read `Documentation/AAA_GAME_VISION_AND_QUALITY_BAR.md` before proposing or implementing gameplay changes. It is the product and engineering contract.

## Repository boundaries
- Work from the repository root and the current `main` baseline unless explicitly told to use another branch.
- The repository-root Unity project is the only active game project. Do not recreate or commit nested `DEAD-EARTH/`, `IMPORT_EXTRACTED/`, or `SourceIntake/` snapshots/staging trees.
- The retired standalone FieldPlayer/exporter mirror is not a build dependency. The root `Assets/Resources/Models/*.bytes` payloads are self-contained canonical runtime content.
- Preserve all existing stable GUIDs, asset metadata, save identifiers, mission/objective IDs and user-approved asset payloads.
- Root `Assets/Resources/Models/*.bytes` payloads and their Unity `.meta` GUIDs are canonical runtime content. Validate them in place.
- Weapon models referenced by `WeaponDefinition` are runtime dependencies. Do not remove a weapon visual without updating its definition, preserving the intended armory variety, and adding a resource-resolution regression test.
- Ajax identity and approved visual details are immutable constraints. Never replace, simplify, downgrade or delete the approved Ajax model, tattoos, black heart mark, clothing, equipment, textures, geometry or proportions as a shortcut.

## Required workflow
1. Inspect the current implementation, call sites, data contracts, tests and relevant documentation before editing.
2. Identify the player-visible failure or missing behavior. Do not equate code volume with quality.
3. Prefer a focused vertical slice over broad speculative rewrites.
4. Keep domain logic independently testable; isolate engine-facing adapters.
5. Add regression tests for new behavior and edge cases. Tests must assert observable invariants, not implementation details.
6. Update documentation so it distinguishes implemented, partially integrated, design-only and verified states.
7. Review the final diff for unrelated edits, duplicate systems, unbounded work, hidden omniscience, identifier changes and save incompatibility.

## Quality constraints
- AI must act only on information available through its own perception or valid, delayed, provenance-bearing reports.
- Decision systems must be deterministic for identical inputs unless randomness is explicitly seeded and tested.
- Tactical choices must be feasible, role-aware and stable; use hysteresis or commitment windows to prevent decision thrashing.
- Clamp and validate external numeric inputs; reject NaN/infinity before they poison state.
- Bound queues, searches, retries, history and per-frame work.
- Persist only authored, meaningful campaign consequences; transient simulation should be reconstructible or safely disposable.
- Maintain one authoritative campaign progression service.
- Preserve backwards compatibility for existing saves and stable content IDs.
- Offline campaign progression must not depend on remote services.
- Mobile CPU, memory, GPU, allocation and storage costs must be considered in every runtime feature.
- Do not claim production-ready, bug-free, fully playable or AAA merely because source code or a document exists.

## Delivery report
For each change, report:
- exact files changed and why;
- behavior improved from the player's perspective;
- tests added and which were actually executed;
- known integration dependencies and remaining gaps;
- any unverified claims.

Do not silently remove existing behavior to make tests pass. Do not claim a test passed unless its execution result is available.


## Mission execution standard — work must ship

Read `Documentation/MISSION_EXECUTION_STANDARD_FA.md` before selecting or executing a substantial mission. This is an execution contract, not a reporting template.

- A mission's primary deliverable is a real player-facing improvement: new content, a completed behavior, an integrated environment/map improvement, or a repaired and completed vertical slice. Audits and reports are supporting QA, never the default final output.
- Give the highest available reasoning/planning effort to substantial work. Before editing, build a dependency and impact model across canon/lore, architecture, assets, runtime ownership, save compatibility, platform constraints, and existing tests. Resolve contradictions against repository evidence; never invent canon.
- Prioritize maps and playable spaces: inspect actual scene builders, authored layout/profile data, sector streaming, collision, NavMesh, routes, cover, encounter pacing, objective bindings, lighting/audio atmosphere, and Android budgets. When a map is incomplete, choose a bounded implementable slice and add to it rather than stopping at a critique.
- Plan work as ordered implementation stages with explicit acceptance criteria, risk controls, and rollback boundaries. Prefer one complete vertical slice over broad disconnected additions.
- Integrate every new asset/system into canonical runtime and content pipelines. Preserve GUIDs, stable IDs, save compatibility, asset provenance/licensing, offline behavior, and mobile performance constraints.
- Validate at the strongest level actually available: deterministic/static tests, repository validators, CI, Unity import/compile/EditMode/PlayMode, build, and device profiling as applicable. Clearly identify unavailable gates; never substitute a source inspection for an executed test.
- Update the shared project status/knowledge base with exact commit, changed paths, player-facing effect, test evidence, unverified boundaries, and next concrete implementation step.
- Do not close a mission as complete if it only produced analysis, a design brief, a TODO list, or an unexecuted generator. Do not merge directly to `main`; use a focused branch and PR.

## Production execution framework — mandatory extensions

The mission standard also requires discipline-specific production gates, not just generic implementation:
- **World/map production:** deliver traversable, navigable and encounter-ready spaces. Evaluate macro/micro layout, interiors/exteriors, verticality, landmarks, alternate routes, cover, sightlines, spawn safety, objective space, AI navigation/perception, lighting, audio zones, streaming and measured mobile cost. Distinguish visual dressing, blockout, integrated playable space and validated release-ready content.
- **Content lifecycle:** every model, material, texture, animation, audio cue and VFX must have provenance/licensing, technical validation, an identified runtime consumer, import configuration, integration and cleanup/rollback plan. No orphan assets.
- **Gameplay vertical slice:** authored content must connect through trigger/input/AI, authoritative state, feedback, consequences, persistence where applicable, and regression coverage.
- **Discipline gates:** apply the detailed world, AI, animation, audio, VFX, lighting, environment-art, UI/accessibility and narrative gates in the mission execution framework. Use quantitative targets only when supported by project budgets or measured baselines; label assumptions.
- **Production control:** prioritize by player impact, critical-path dependencies, risk and effort; track ownership, blockers, dependencies, duplicate-work conflicts and acceptance evidence. Agent proposals are not execution authority.
- **Release evidence:** report source-level, automated CI, Unity Editor, PlayMode, Android build and device profiling as separate gates. Never imply one proves another.
