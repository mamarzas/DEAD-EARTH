# DEAD-EARTH

## Canonical Unity project

The canonical game project is the Unity project at the repository root:

- `Assets/`
- `Packages/`
- `ProjectSettings/`

The current branch contains one canonical Unity project at the repository root. Historical duplicate project trees, extracted archive copies, and unreviewed bulk-intake staging have been removed from the current tree; do not recreate or merge them. The root `Assets/Resources/Models/*.bytes` files are canonical runtime model payloads consumed by the Unity runtime.

## Recent repair baseline

The core repair was merged to `main` in: https://github.com/mamarzas/DEAD-EARTH/pull/34

The merged baseline contains:
- Restored 43 Unity model payloads byte-for-byte from matching exporter GLBs, preserving existing Unity metadata/GUIDs.
- A single versioned settings service with legacy PlayerPrefs migration.
- Repaired checkpoint recovery, jump-hold/variable-height movement, air control, ceiling-safe crouch, enemy search behavior and stable mission-objective IDs.
- Runtime world prop sector streaming with bounded model pooling, asynchronous NavMesh construction and URP shadow/depth passes for the field surface.
- Expanded mobile settings/accessibility, touch press feedback and UI fallback behavior.
- Static repository validation and corrected CI readiness gates.

## Chapter 01 map content

The Red Bay station sector now includes a modular industrial outpost assembled from CC0
ModKit FBX assets. The runtime layout, mesh collision and NavMesh obstacle setup are
documented in [Documentation/MAP_ASSETS.md](Documentation/MAP_ASSETS.md). The surrounding
world continues to use streamed prop sectors; Unity Editor and Android device validation
remain required before making performance or visual-quality claims.

## Enemy model inventory

See [Documentation/ENEMY_MODEL_AUDIT.md](Documentation/ENEMY_MODEL_AUDIT.md) for the repository license review, verified character counts, approved source candidates and import gates. Chapter 01 currently has 17 authored patrol-presence entries but only 2 distinct runtime enemy model families (`Sentry` and `Warden`). Patrol count is not a count of unique enemy characters. Source candidates are not counted until they are actually imported and validated.

## Import workflow safety

Only the curated CC0 enemy-source intake workflow remains manual-only. Archive extraction and wholesale project-import workflows have been retired. See [Documentation/WORKFLOW_SECURITY.md](Documentation/WORKFLOW_SECURITY.md) for the current policy.

## Campaign scope

The authored campaign catalog contains 5 chapters and 15 missions, 6 meaningful choices, and 69 dialogue/caption beats (24 with existing voice clips and 45 caption-only lines). Each mission now has its own Build Settings scene: the established Chapter 01 opening plus 14 separately addressable mission scenes. The later fourteen scenes load a mission-specific route layout with ordered objective markers, landmark props, patrol paths and a distinct atmosphere profile; the opening mission retains its established Landing.json data and PlayMode contract. The scenes share the Red Bay runtime world foundation and are authored greybox/blockout levels, not fifteen finished bespoke art environments. A new [Campaign Director's Bible v2](Documentation/CAMPAIGN_DIRECTORS_BIBLE_V2_FA.md) expands all fifteen missions through the final endings. [The runtime execution map](Documentation/CAMPAIGN_RUNTIME_EXECUTION_V2_FA.md) explains the scene and data connections. The director scripts live in Assets/Resources/Campaign/DirectorScripts.json and the fourteen later layouts in Assets/Resources/Campaign/MissionLayouts.json. Final environment art, bespoke cinematics, character animation/voice production, Unity PlayMode review and Android device QA remain production gates. See [Documentation/ART_ASSET_INTEGRATION.md](Documentation/ART_ASSET_INTEGRATION.md) and the provenance record at [Documentation/Production/CAMPAIGN_ART_MANIFEST.json](Documentation/Production/CAMPAIGN_ART_MANIFEST.json); redistribution rights still need owner confirmation before release.

The Red Bay chapter now has a 1 km open-world authoring pipeline with a 1,025 x 1,025 heightmap, five terrain layers, 1,450 broadleaf tree instances, a Caspian coast, five landmark zones, a trail network and a pre-baked terrain NavMesh. Run **DEAD-EARTH > World > Assemble Red Bay Open World (1 km)** in Unity 6000.7.1f1. See [Documentation/RED_BAY_OPEN_WORLD.md](Documentation/RED_BAY_OPEN_WORLD.md) and [Documentation/RED_BAY_WORLD_PRODUCTION_SPEC.md](Documentation/RED_BAY_WORLD_PRODUCTION_SPEC.md). The world builder remains an Editor-time step; Unity PlayMode and Android performance validation are still required.


## Red Bay environmental realism and offline AI

The feature branch `feature/red-bay-environment-ai-framework` adds an integrated Red Bay environmental presentation stack and a deterministic offline Environmental Utility AI. The AI selects local weather patterns from the active biome, world time, wetness and public CampaignDirector events. Its bounded acoustic memory separately drives local environmental-disturbance and wildlife-activity presentation; it also drives rain/fog/wetness/wind, biome particles, foliage response, color grading and fair atmospheric enemy sight attenuation. It does not use a remote model, network service, hidden mission state or a second campaign/save owner.

The repository now also includes a guarded Unity 6 URP bootstrapper: it creates/assigns the missing Universal Renderer and URP Pipeline assets when the project has no active pipeline, enables HDR/depth/SRP batching/main and soft shadows, and refuses to replace a different render pipeline. Run **DEAD-EARTH > Rendering > Create + Assign URP Project Pipeline** before world generation when prompted. The Editor world builder also installs a procedural RGBAHalf overcast sky cubemap, URP grading/ACES/motion profile, near-field throttled planar sea reflection, local light shafts, three depth-clipped 8-step raymarched fog volumes and biome-local particle emitters. Character import now has an opt-in URP SkinSSS path: deterministic shared pore-normal/tone/roughness/blemish maps, explicit skin-material variants, and actor climate binding through MaterialPropertyBlocks. The environmental AI also supplies biome temperature and surface wetness to actor physiology. Existing procedural PBR generation remains the material source of truth for seamless base/normal/mask/AO maps.

See [the Persian Environmental AI and Rendering Framework specification](Documentation/RED_BAY_ENVIRONMENTAL_AI_FRAMEWORK_FA.md). Run **DEAD-EARTH > World > Build + Install Red Bay into Chapter 01** in Unity 6000.7.1f1 to generate/install the assets and scene. Code-level and static contracts have been added; Unity compilation, scene generation, Play Mode, visual review and Android profiling remain required and are not claimed as completed.

Chapter 01 runtime data is generated from `Assets/Resources/Landing.json` and currently describes 1,703 props, 13 objective targets, 17 patrol presences and 15 world sectors.

## Field console UI

The title/menu, settings and field inventory are being refined as a story-authentic Red Bay field console. The implementation extends the canonical `TitleConsole`, `FieldUI`, `MenuGlyph`, `MenuAtmosphere`, `InventoryIconAtlas` and `FieldInventoryPanel` owners; it preserves the existing `GameSettingsService`, inventory/save ownership, campaign progression and offline behavior. Three generated 16:9 Red Bay environment plates now route to the Home/System, Campaign/Armory and Echo Archive screens. A transparent twenty-symbol inventory atlas is wired to the existing inventory panel and action buttons. The six settings categories remain Audio, Graphics, Controls, Interface, Accessibility and Gameplay; graphics controls are limited to features currently implemented by the runtime. GitHub Actions currently passes 190 `scripts/tests`, 6 Route Graph tests, 13 Causal World Memory reference tests, the repository/static readiness validators, and Roslyn syntax parsing for 158 C# files (main verification snapshot `6b12c14`). Unity EditMode/PlayMode and Android packaging remain skipped because `UNITY_LICENSE` is not configured; see the [successful GitHub Actions run](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52047145115) and [2026-12-27 main-branch reliability report](Documentation/Reports/MAIN_BRANCH_RELIABILITY_REPAIR_2026-12-27.md) for implemented fixes and the remaining Unity/device verification boundary. See [the art asset manifest](Documentation/Production/RED_BAY_UI_ART_ASSET_MANIFEST.md), [the field-console design contract](Documentation/Production/AAA_FIELD_CONSOLE_UI_V2_DESIGN.md), [the menu theme](Documentation/Production/DEAD_EARTH_MENU_THEME.md) and [the Figma source notes](Documentation/Production/FIGMA_UI_DESIGN.md).

## Current main-branch audit

The current integration-fit baseline and prioritized remaining work are tracked in
[Documentation/Production/INTEGRATION_FIT_AUDIT_2026-12-26.md](Documentation/Production/INTEGRATION_FIT_AUDIT_2026-12-26.md).
The [2026-12-20 main-branch audit](Documentation/MAIN_BRANCH_AUDIT_2026-12-20.md) remains a historical snapshot.
The current audit distinguishes source-level implementation, static CI evidence, Unity Editor validation and physical-device verification.

## World simulation direction

The unified event-history, evidence-inference and adaptive-world architecture is documented in [Documentation/CAUSAL_WORLD_MEMORY_DESIGN.md](Documentation/CAUSAL_WORLD_MEMORY_DESIGN.md), with implementation contracts in [Documentation/CAUSAL_WORLD_MEMORY_TECHNICAL_SPEC.md](Documentation/CAUSAL_WORLD_MEMORY_TECHNICAL_SPEC.md).

**Runtime status:** the first C# vertical slice is now implemented in [Documentation/WORLD_MEMORY_RUNTIME_V1.md](Documentation/WORLD_MEMORY_RUNTIME_V1.md). First-time Echo Trace discovery writes one bounded campaign event and one provenance-linked player observation through the existing save path. Save schema v4 migrates v1-v3 saves without inventing historical observations; `CampaignDirector` remains the only campaign progression owner. This is not yet a full causal simulation: actor perception/memory, physical trace degradation, hypotheses and regional effects remain design/reference work.

The Red Bay medical incident fixture is defined by [Documentation/DesignData/red_bay_medical_incident.json](Documentation/DesignData/red_bay_medical_incident.json) and [its JSON Schema](Documentation/Schemas/causal-world-memory-incident.schema.json). The fixture defines a causal event graph, seven traces, six player-observation gates, three competing hypotheses, material exposure profiles, bounded actor-memory cases and acceptance tests. A standalone Python reference model and 11 invariant tests live in [Tools/CausalWorldMemory](Tools/CausalWorldMemory/README.md); repository CI runs the fixture validator and reference-model suite independently of the Unity build.

## Verification boundary — 2026-12-27

- The latest main-branch GitHub Actions run on 2026-12-27 passed 190 repository Python tests, 6 Route Graph tests, 13 Causal World Memory tests, static readiness validators and Roslyn parsing of 158 C# files.
- Unity EditMode/PlayMode tests and Android packaging were skipped because the GitHub runner has no `UNITY_LICENSE` secret. `Packages/packages-lock.json` and Unity-generated `ProjectSettings/ProjectSettings.asset` are still absent.
- Unity Editor compilation/import, PlayMode execution, Android IL2CPP build, physical-device behavior, visual QA and performance profiling are **not verified**.

Do not describe the game as bug-free, fully playable, Android-ready or 10/10 until those gates and the remaining campaign/content work are completed.


## Seven-pillar development roadmap

The seven development domains and their implementation dependencies are defined in
[the Persian seven-pillar roadmap](Documentation/SEVEN_PILLAR_DEVELOPMENT_ROADMAP_FA.md).
The first pillar is decomposed into auditable execution phases in
[the Dynamic World & Player Freedom execution plan](Documentation/AXIS_01_DYNAMIC_WORLD_EXECUTION_PLAN_FA.md), with the completed source-level data audit in [Phase 1A](Documentation/AXIS_01_PHASE_1A_DATA_AUDIT_FA.md).
These documents distinguish authored/design scope, source implementation, scene integration,
Unity verification and Android device verification. The Phase 1A data audit and Phase 1B Route Graph contract/fixtures are recorded. See the [Route Graph ADR](Documentation/ADR_001_ROUTE_GRAPH_CONTRACT_FA.md), [schema](Assets/Resources/RouteGraphs/route-graph-v1.schema.json), and [validation commands](Tools/validate_route_graphs.py). All candidate edges remain disabled until Unity scene geometry and NavMesh validation; no runtime Route Graph adapter is claimed yet.


## Enemy character asset production pipeline

The 34-character expansion now has a versioned production manifest and explicit asset-acceptance stages. The pipeline distinguishes design-only entries, external candidates, locally imported GLBs, Unity prefabs, technical approvals and Chapter 01 / Android runtime approvals. It does not count a design or an unreviewed external candidate as an integrated model.

- Production manifest: `Assets/Resources/CharacterArchetypes/ProductionManifestV1.json`
- Unity Editor audit: `Assets/Editor/EnemyCharacterProductionPipeline.cs`
- Static GLB and roster validator: `scripts/validate_enemy_character_pipeline.py`
- Persian production contract: `docs/production/ENEMY_CHARACTER_ASSET_PIPELINE_V1_FA.md`

The current model inventory remains unchanged until actual GLB files, valid Humanoid rigs, animation clips, four LODs, prefabs, provenance and runtime/device acceptance evidence are imported and audited.

## Browser build (Unity WebGL)

The browser edition is a platform build of this canonical Unity project, not the retired FieldPlayer exporter mirror or a parallel game implementation. Source-level WebGL build tooling, a custom DEAD-EARTH launch template, browser keyboard/touch support, IndexedDB save synchronization, a local Brotli-aware preview server and hosting headers are maintained on the feature/webgl-runtime-parity branch.

The WebGL export uses the complete enabled Build Settings scene catalogue. It carries the same runtime systems, authored assets, mission IDs and save schema; it does not convert greybox missions into finished content. Only Chapter 01 missions 01-01 through 01-03 are connected to the active playable campaign flow. A compiled Web player and browser QA are not yet available.

See [Web/README.md](Web/README.md) for the build/preview workflow and [Documentation/WEB_RELEASE_AND_PARITY.md](Documentation/WEB_RELEASE_AND_PARITY.md) for source mapping, browser constraints and release gates.
