# DEAD-EARTH

## Canonical Unity project

The canonical game project is the Unity project at the repository root:

- `Assets/`
- `Packages/`
- `ProjectSettings/`

The active Unity project is rooted here. The repository also contains a separate `AssetStaging/` quarantine for 29 externally sourced packages; it is not part of the Unity runtime and must never be overlaid onto `Assets/`. Destination LFS transfer was closed by forensic run #4 (29/29 objects hydrated and SHA-256 verified, 382 extracted files, zero extraction errors, 29 diagnostic geometry previews). This is transit/source-integrity evidence only: no external package is approved for Unity Runtime or redistribution. See [the seven-gate production report](Documentation/Reports/ASSET_PROMOTION_GATE_REPORT_2026-12-29.md) and [the per-package intake manifest](Documentation/Production/ASSET_INTAKE_29_SKETCHFAB_2026-12-27.json). Historical nested project snapshots remain out of scope. The root `Assets/Resources/Models/*.bytes` files are the canonical runtime model payloads.

The 2026-12-28 status file is a historical snapshot. The latest asset intake, production-gate and Red Bay coastal PBR work is recorded in [the 2026-12-29 gate report](Documentation/Reports/ASSET_PROMOTION_GATE_REPORT_2026-12-29.md); release claims remain limited to the exact CI and Editor/device evidence recorded there.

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

See [Documentation/ENEMY_MODEL_AUDIT.md](Documentation/ENEMY_MODEL_AUDIT.md) for the repository license review, verified character counts, approved source candidates and import gates. The current Chapter 01 data spans 3 mission datasets and contains 50 authored enemy-presence entries and 50 matching enemy profile records. Those entries still resolve to only 2 runtime model families (`Sentry` and `Warden`). Separately, the character-archetype catalogue contains 34 authored designs (20 BLACKTIDE, 7 SURVIVORS, 7 INFECTED): 1 entry is marked as an existing candidate needing review and 33 are marked model-not-generated. These are not 34 integrated character models. See the audit for exact counting rules and gates.

## BLACKTIDE adaptive intelligence

The existing offline enemy FSM, evidence memory and delayed squad coordination are extended on the current integration branch with BAI-01–04: per-agent probabilistic belief/search, direct-visual player-pattern memory, expected-information-gain tactical viewpoints and actor-local causal acoustic calibration. See the [Persian BAI-01–04 technical specification](Documentation/BLACKTIDE_ADAPTIVE_INTELLIGENCE_V2_FA.md), [BAI-01 equations and sensor contract](Documentation/BLACKTIDE_ADAPTIVE_INTELLIGENCE_V1_FA.md) and [enemy AI architecture/status](Documentation/BLACKTIDE_ENEMY_AI.md). The source code and EditMode test fixtures are included in this branch; Unity semantic compile, runtime behavior and Android/device acceptance remain unverified.

## Import workflow safety

Third-party source packages are quarantined under `AssetStaging/` or handled by explicitly reviewed manual intake workflows; neither route automatically imports assets into Unity. Archive extraction and wholesale project overlays remain prohibited. See [Documentation/WORKFLOW_SECURITY.md](Documentation/WORKFLOW_SECURITY.md) and [AssetStaging/README.md](AssetStaging/README.md) for the current policy.

## Campaign scope

The authored campaign catalogue contains 5 chapters and 15 missions, 6 meaningful choices, and 69 dialogue/caption beats (24 with existing voice clips and 45 caption-only lines). The repository currently contains 15 canonical mission scene assets registered and enabled in `ProjectSettings/EditorBuildSettings.asset`. Fourteen later scene files were generated from the Chapter 01 template by `CampaignMissionSceneBuilder`; their mission-specific route content is supplied by authored data layouts, not fourteen bespoke environment builds. The scene/data route is source-integrated, but Unity PlayMode acceptance and full mission-by-mission gameplay QA are not established by the presence of scene files. The environments remain greybox/blockout rather than fifteen finished bespoke art levels. A new [Campaign Director's Bible v2](Documentation/CAMPAIGN_DIRECTORS_BIBLE_V2_FA.md) expands all fifteen missions through the final endings. [The runtime execution map](Documentation/CAMPAIGN_RUNTIME_EXECUTION_V2_FA.md) explains the scene and data connections. The director scripts live in Assets/Resources/Campaign/DirectorScripts.json and the fourteen later layouts in Assets/Resources/Campaign/MissionLayouts.json. Final environment art, bespoke cinematics, character animation/voice production, Unity PlayMode review and Android device QA remain production gates. See [Documentation/ART_ASSET_INTEGRATION.md](Documentation/ART_ASSET_INTEGRATION.md) and the provenance record at [Documentation/Production/CAMPAIGN_ART_MANIFEST.json](Documentation/Production/CAMPAIGN_ART_MANIFEST.json); redistribution rights still need owner confirmation before release.

The Red Bay chapter now has a 1 km open-world authoring pipeline with a 1,025 x 1,025 heightmap, five terrain layers, 1,450 broadleaf tree instances, a Caspian coast, five landmark zones, a trail network and a pre-baked terrain NavMesh. Run **DEAD-EARTH > World > Assemble Red Bay Open World (1 km)** in Unity 6000.7.1f1. See [Documentation/RED_BAY_OPEN_WORLD.md](Documentation/RED_BAY_OPEN_WORLD.md) and [Documentation/RED_BAY_WORLD_PRODUCTION_SPEC.md](Documentation/RED_BAY_WORLD_PRODUCTION_SPEC.md). The world builder remains an Editor-time step; Unity PlayMode and Android performance validation are still required.


## Red Bay environmental realism and offline AI

The environmental framework source from `feature/red-bay-environment-ai-framework` has since been merged into `main` (PR #129). The current main branch contains the Red Bay environmental presentation stack and deterministic offline Environmental Utility AI. The AI selects local weather patterns from the active biome, world time, wetness and public CampaignDirector events. Its bounded acoustic memory separately drives local environmental-disturbance and wildlife-activity presentation; it also drives rain/fog/wetness/wind, biome particles, foliage response, color grading and fair atmospheric enemy sight attenuation. It does not use a remote model, network service, hidden mission state or a second campaign/save owner.

The repository now also includes a guarded Unity 6 URP bootstrapper: it creates/assigns the missing Universal Renderer and URP Pipeline assets when the project has no active pipeline, enables HDR/depth/SRP batching/main and soft shadows, and refuses to replace a different render pipeline. Run **DEAD-EARTH > Rendering > Create + Assign URP Project Pipeline** before world generation when prompted. The Editor world builder also installs a procedural RGBAHalf overcast sky cubemap, URP grading/ACES/motion profile, near-field throttled planar sea reflection, local light shafts, three depth-clipped 8-step raymarched fog volumes and biome-local particle emitters. Character import now has an opt-in URP SkinSSS path: deterministic shared pore-normal/tone/roughness/blemish maps, explicit skin-material variants, and actor climate binding through MaterialPropertyBlocks. The environmental AI also supplies biome temperature and surface wetness to actor physiology. Existing procedural PBR generation remains the material source of truth for seamless base/normal/mask/AO maps.

See [the Persian Environmental AI and Rendering Framework specification](Documentation/RED_BAY_ENVIRONMENTAL_AI_FRAMEWORK_FA.md). Run **DEAD-EARTH > World > Build + Install Red Bay into Chapter 01** in Unity 6000.7.1f1 to generate/install the assets and scene. Code-level and static contracts have been added; Unity compilation, scene generation, Play Mode, visual review and Android profiling remain required and are not claimed as completed.

The opening mission data in `Assets/Resources/Landing.json` describes 1,703 props, 13 objective targets and 17 enemy presences across 15 world sectors. The two later Chapter 01 mission layouts add 33 more enemy-presence entries; across missions 01-01 through 01-03 the current authored total is 50.

## Field console UI

The title/menu, settings and field inventory are being refined as a story-authentic Red Bay field console. The implementation extends the canonical `TitleConsole`, `FieldUI`, `MenuGlyph`, `MenuAtmosphere`, `InventoryIconAtlas` and `FieldInventoryPanel` owners; it preserves the existing `GameSettingsService`, inventory/save ownership, campaign progression and offline behavior. Three generated 16:9 Red Bay environment plates now route to the Home/System, Campaign/Armory and Echo Archive screens. A transparent twenty-symbol inventory atlas is wired to the existing inventory panel and action buttons. The six settings categories remain Audio, Graphics, Controls, Interface, Accessibility and Gameplay; graphics controls are limited to features currently implemented by the runtime. CI status is commit-specific. The last successful main-branch static run inspected in this audit was run 52058627177 on commit `60757dc52d55` (2026-12-27); its repository validators and Roslyn syntax job passed, while the Unity/Android job was skipped. The current main head `7048224f40ee` (2026-12-28) is not green: run 52195627283 failed during checkout because Git LFS objects referenced by the new intake pointers returned 404, before any repository tests or C# parsing ran. Do not reuse the older passing counts as evidence for the current head. See the [latest failed run](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52195627283), the [last successful static run](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52058627177), and the [2026-12-27 reliability report](Documentation/Reports/MAIN_BRANCH_RELIABILITY_REPAIR_2026-12-27.md). Unity EditMode/PlayMode, Android packaging and physical-device QA remain unverified. See [the art asset manifest](Documentation/Production/RED_BAY_UI_ART_ASSET_MANIFEST.md), [the field-console design contract](Documentation/Production/AAA_FIELD_CONSOLE_UI_V2_DESIGN.md), [the menu theme](Documentation/Production/DEAD_EARTH_MENU_THEME.md) and [the Figma source notes](Documentation/Production/FIGMA_UI_DESIGN.md).

## Current main-branch audit

The latest detailed integration-fit snapshot currently present in the repository is dated 2026-12-26; treat it as a historical snapshot, not as the live status of main:
[Documentation/Production/INTEGRATION_FIT_AUDIT_2026-12-26.md](Documentation/Production/INTEGRATION_FIT_AUDIT_2026-12-26.md). For current branch/CI/content status, use [Documentation/PROJECT_STATUS_2026-12-28.md](Documentation/PROJECT_STATUS_2026-12-28.md).
The [2026-12-20 main-branch audit](Documentation/MAIN_BRANCH_AUDIT_2026-12-20.md) remains a historical snapshot.
The current audit distinguishes source-level implementation, static CI evidence, Unity Editor validation and physical-device verification.

## World simulation direction

The unified event-history, evidence-inference and adaptive-world architecture is documented in [Documentation/CAUSAL_WORLD_MEMORY_DESIGN.md](Documentation/CAUSAL_WORLD_MEMORY_DESIGN.md), with implementation contracts in [Documentation/CAUSAL_WORLD_MEMORY_TECHNICAL_SPEC.md](Documentation/CAUSAL_WORLD_MEMORY_TECHNICAL_SPEC.md).

**Runtime status:** the first C# vertical slice is now implemented in [Documentation/WORLD_MEMORY_RUNTIME_V1.md](Documentation/WORLD_MEMORY_RUNTIME_V1.md). First-time Echo Trace discovery writes one bounded campaign event and one provenance-linked player observation through the existing save path. Save schema v4 migrates v1-v3 saves without inventing historical observations; `CampaignDirector` remains the only campaign progression owner. This is not yet a full causal simulation: actor perception/memory, physical trace degradation, hypotheses and regional effects remain design/reference work.

The Red Bay medical incident fixture is defined by [Documentation/DesignData/red_bay_medical_incident.json](Documentation/DesignData/red_bay_medical_incident.json) and [its JSON Schema](Documentation/Schemas/causal-world-memory-incident.schema.json). The fixture defines a causal event graph, seven traces, six player-observation gates, three competing hypotheses, material exposure profiles, bounded actor-memory cases and acceptance tests. A standalone Python reference model and 11 invariant tests live in [Tools/CausalWorldMemory](Tools/CausalWorldMemory/README.md); repository CI runs the fixture validator and reference-model suite independently of the Unity build.

## Verification boundary — 2026-12-28

- The last successful main-branch static run inspected here is 52058627177 on commit `60757dc52d55` (2026-12-27). It passed repository/static validation and Roslyn parsing; its Unity/Android job was skipped.
- The current main head is `7048224f40ee` (2026-12-28). Its latest run, 52195627283, failed in `actions/checkout` while hydrating Git LFS: referenced objects returned 404. No test or syntax gate ran on that head.
- `Packages/packages-lock.json` and Unity-generated `ProjectSettings/ProjectSettings.asset` are absent.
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

The 34-entry character expansion catalogue has a versioned production manifest and explicit asset-acceptance stages. The pipeline distinguishes design-only entries, external candidates, locally imported GLBs, Unity prefabs, technical approvals and Chapter 01 / Android runtime approvals. It does not count a design or an unreviewed external candidate as an integrated model.

- Production manifest: `Assets/Resources/CharacterArchetypes/ProductionManifestV1.json`
- Unity Editor audit: `Assets/Editor/EnemyCharacterProductionPipeline.cs`
- Static GLB and roster validator: `scripts/validate_enemy_character_pipeline.py`
- Persian production contract: `docs/production/ENEMY_CHARACTER_ASSET_PIPELINE_V1_FA.md`

The current model inventory remains unchanged until actual GLB files, valid Humanoid rigs, animation clips, four LODs, prefabs, provenance and runtime/device acceptance evidence are imported and audited.
