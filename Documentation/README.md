# Documentation Index

This directory contains the project-level engineering, product, production,
campaign, world, audio, gameplay and release documentation for DEAD-EARTH.

## Authority and status rules

- **Product and engineering contract:** [AAA_GAME_VISION_AND_QUALITY_BAR.md](AAA_GAME_VISION_AND_QUALITY_BAR.md).
- **Current implementation truth:** the source tree, Unity scenes/assets, automated validators and the latest CI run. A design document does not prove that a feature is integrated.
- **Release truth:** [PRODUCTION_READINESS_GATES.md](PRODUCTION_READINESS_GATES.md), [ANDROID_RELEASE_CHECKLIST.md](ANDROID_RELEASE_CHECKLIST.md), plus actual Unity/device evidence.
- **Historical snapshots:** files with dated audit names are point-in-time reports, not a live status source.
- **Ownership:** Product direction and quality-bar decisions belong to the project owner. Runtime implementation belongs to the code owners responsible for the corresponding subsystem. Art/audio provenance belongs to asset producers and the project owner. This index does not grant approval to change stable IDs, save schemas, approved characters, licensed assets or campaign canon.

## Product direction, architecture and quality

| Document | Primary responsibility | Document role |
|---|---|---|
| [AAA_GAME_VISION_AND_QUALITY_BAR.md](AAA_GAME_VISION_AND_QUALITY_BAR.md) | Project owner / engineering leads | Normative product and engineering contract |
| [PRODUCT_DIRECTION_2026.md](PRODUCT_DIRECTION_2026.md) | Product owner | Product direction |
| [PRODUCT_DIRECTION_LOCK.md](PRODUCT_DIRECTION_LOCK.md) | Product owner | Locked product constraints |
| [PRODUCT_EXPERIENCE.md](PRODUCT_EXPERIENCE.md) | Product / UX | Experience definition |
| [ARCHITECTURE.md](ARCHITECTURE.md) | Engineering | Architecture reference |
| [IMPLEMENTATION_PLAN.md](IMPLEMENTATION_PLAN.md) | Engineering | Implementation plan |
| [ROADMAP.md](ROADMAP.md) | Product / engineering | Roadmap |
| [DEAD_EARTH_MASTER_PLAN_FA.md](DEAD_EARTH_MASTER_PLAN_FA.md) | Product owner | Master plan (Persian) |
| [PRODUCTION_TECHNOLOGY_2026.md](PRODUCTION_TECHNOLOGY_2026.md) | Engineering | Technology reference |
| [PRODUCTION_READINESS_GATES.md](PRODUCTION_READINESS_GATES.md) | Engineering / QA | Release acceptance gates |
| [INTEGRATION_READINESS_2026-12.md](INTEGRATION_READINESS_2026-12.md) | Engineering / QA | Dated integration-readiness snapshot |
| [MAIN_BRANCH_AUDIT_2026-12-20.md](MAIN_BRANCH_AUDIT_2026-12-20.md) | Engineering / QA | Historical main-branch audit |
| [MODERNIZATION_CHANGELOG.md](MODERNIZATION_CHANGELOG.md) | Engineering | Change history |
| [SCREEN_FLOW.md](SCREEN_FLOW.md) | UX / UI | Screen-flow reference |
| [ANDROID.md](ANDROID.md) | Build / release | Android setup guide |
| [ANDROID_RELEASE_CHECKLIST.md](ANDROID_RELEASE_CHECKLIST.md) | Build / release / QA | Android release checklist |

## Campaign, narrative and mission content

| Document | Primary responsibility | Document role |
|---|---|---|
| [CAMPAIGN_STORY_BIBLE.md](CAMPAIGN_STORY_BIBLE.md) | Narrative | Campaign canon |
| [CAMPAIGN_MASTER_NARRATIVE_FA.md](CAMPAIGN_MASTER_NARRATIVE_FA.md) | Narrative | Master narrative (Persian) |
| [CAMPAIGN_MASTER_NARRATIVE_FA.md](CAMPAIGN_MASTER_NARRATIVE_FA.md) | Narrative | Narrative master reference |
| [CAMPAIGN_NARRATIVE_BLUEPRINT.md](CAMPAIGN_NARRATIVE_BLUEPRINT.md) | Narrative | Narrative blueprint |
| [CAMPAIGN_DIRECTORS_BIBLE_V2_FA.md](CAMPAIGN_DIRECTORS_BIBLE_V2_FA.md) | Narrative / direction | Campaign direction bible |
| [CAMPAIGN_DIRECTORS_CUT_FA.md](CAMPAIGN_DIRECTORS_CUT_FA.md) | Narrative / direction | Director's cut (Persian) |
| [CINEMATIC_CAMPAIGN_NARRATIVE.md](CINEMATIC_CAMPAIGN_NARRATIVE.md) | Narrative / cinematics | Cinematic narrative |
| [CAMPAIGN_RUNTIME_EXECUTION_V2_FA.md](CAMPAIGN_RUNTIME_EXECUTION_V2_FA.md) | Gameplay / narrative engineering | Runtime mission execution map |
| [CAMPAIGN_RUNTIME_INTEGRATION.md](CAMPAIGN_RUNTIME_INTEGRATION.md) | Gameplay engineering | Campaign integration contract |
| [MISSION_0101_PLAYER_DRIVEN_FLOW_FA.md](MISSION_0101_PLAYER_DRIVEN_FLOW_FA.md) | Gameplay / narrative | 01-01 player-flow contract |
| [CAMPAIGN_WORLD_SCALE_AND_SPATIAL_DESIGN_FA.md](CAMPAIGN_WORLD_SCALE_AND_SPATIAL_DESIGN_FA.md) | World design / tools | Spatial design |
| [AXIS_01_DYNAMIC_WORLD_EXECUTION_PLAN_FA.md](AXIS_01_DYNAMIC_WORLD_EXECUTION_PLAN_FA.md) | World systems / engineering | Execution plan |
| [AXIS_01_PHASE_1A_DATA_AUDIT_FA.md](AXIS_01_PHASE_1A_DATA_AUDIT_FA.md) | World systems / QA | Data-audit record |
| [SEVEN_PILLAR_DEVELOPMENT_ROADMAP_FA.md](SEVEN_PILLAR_DEVELOPMENT_ROADMAP_FA.md) | Product / engineering | Seven-pillar development roadmap |
| [ADR_001_ROUTE_GRAPH_CONTRACT_FA.md](ADR_001_ROUTE_GRAPH_CONTRACT_FA.md) | World systems / architecture | Architecture decision record |

## Gameplay, AI, characters and world simulation

| Document | Primary responsibility | Document role |
|---|---|---|
| [COMBAT_FOUNDATION.md](COMBAT_FOUNDATION.md) | Combat engineering / design | Combat foundation |
| [BLACKTIDE_ENEMY_AI.md](BLACKTIDE_ENEMY_AI.md) | AI / combat | Enemy AI design and implementation reference |
| [ANATOMY_AND_MOTION_SYSTEM.md](ANATOMY_AND_MOTION_SYSTEM.md) | Character engineering | Character embodiment system |
| [CAUSAL_WORLD_MEMORY_DESIGN.md](CAUSAL_WORLD_MEMORY_DESIGN.md) | World simulation / design | Simulation design |
| [CAUSAL_WORLD_MEMORY_TECHNICAL_SPEC.md](CAUSAL_WORLD_MEMORY_TECHNICAL_SPEC.md) | World simulation / engineering | Technical specification |
| [WORLD_MEMORY_RUNTIME_V1.md](WORLD_MEMORY_RUNTIME_V1.md) | World simulation / engineering | Runtime slice status |
| [WORLD_CONSEQUENCE_INTEGRATION_FA.md](WORLD_CONSEQUENCE_INTEGRATION_FA.md) | World simulation / gameplay | Integration contract |
| [MOBILE_CONTROLS_AND_HUD_SETUP.md](MOBILE_CONTROLS_AND_HUD_SETUP.md) | UX / mobile engineering | Mobile UI setup |
| [MOBILE_INPUT_AND_PERSISTENCE_QA.md](MOBILE_INPUT_AND_PERSISTENCE_QA.md) | QA / mobile engineering | Mobile input and persistence QA |
| [WEAPON_ARMORY_AND_PROGRESSION.md](WEAPON_ARMORY_AND_PROGRESSION.md) | Combat / progression | Weapon progression reference |

## World art, assets, audio and production

| Document | Primary responsibility | Document role |
|---|---|---|
| [ART_ASSETS_AND_MAPS.md](ART_ASSETS_AND_MAPS.md) | Art / world design | Asset and map overview |
| [ART_ASSET_INTEGRATION.md](ART_ASSET_INTEGRATION.md) | Art pipeline / engineering | Asset integration gates |
| [MAP_ASSETS.md](MAP_ASSETS.md) | World art / engineering | Map asset reference |
| [RED_BAY_CHAPTER01_MASTER_MAP_V2.md](RED_BAY_CHAPTER01_MASTER_MAP_V2.md) | World design / art | Chapter 01 master map |
| [RED_BAY_CHAPTER01_WORLD_DESIGN.md](RED_BAY_CHAPTER01_WORLD_DESIGN.md) | World design | Chapter 01 world design |
| [RED_BAY_OPEN_WORLD.md](RED_BAY_OPEN_WORLD.md) | World engineering / art | Open-world build reference |
| [RED_BAY_TERRAIN_FOUNDATION.md](RED_BAY_TERRAIN_FOUNDATION.md) | World engineering | Terrain foundation |
| [RED_BAY_WORLD_PRODUCTION_SPEC.md](RED_BAY_WORLD_PRODUCTION_SPEC.md) | World production | Production specification |
| [SHORE_LANDING_ART_PASS.md](SHORE_LANDING_ART_PASS.md) | Environment art | Shore-landing art pass |
| [AUDIO_AND_FIELD_LOOT_PRODUCTION_SPEC.md](AUDIO_AND_FIELD_LOOT_PRODUCTION_SPEC.md) | Audio / gameplay | Audio and loot production spec |
| [ENEMY_ASSET_CANDIDATES.md](ENEMY_ASSET_CANDIDATES.md) | Character art / licensing | Candidate asset intake |
| [ENEMY_ASSET_LIBRARY.md](ENEMY_ASSET_LIBRARY.md) | Character art / pipeline | Asset library |
| [ENEMY_MODEL_AUDIT.md](ENEMY_MODEL_AUDIT.md) | Character art / QA | Model audit |
| [UNITY_EDITOR_AI_BRIDGE.md](UNITY_EDITOR_AI_BRIDGE.md) | Tools / developer experience | Editor bridge setup |
| [WORKFLOW_SECURITY.md](WORKFLOW_SECURITY.md) | Tools / security | Import and workflow safety |

## Audits, research and planning snapshots

| Document | Primary responsibility | Document role |
|---|---|---|
| [AAA_SYSTEMS_GAP_AUDIT_2026-12-22.md](AAA_SYSTEMS_GAP_AUDIT_2026-12-22.md) | Engineering / QA | Historical gap audit |
| [DEEP_GAMEPLAY_SYSTEMS_IMPLEMENTATION_2026-12-23.md](DEEP_GAMEPLAY_SYSTEMS_IMPLEMENTATION_2026-12-23.md) | Gameplay engineering | Dated implementation snapshot |
| [GAMEPLAY_ASSET_GAP_AUDIT_2026-12-23.md](GAMEPLAY_ASSET_GAP_AUDIT_2026-12-23.md) | Art / gameplay / QA | Historical asset-gap audit |
| [INDIE_DEVELOPER_PATTERNS.md](INDIE_DEVELOPER_PATTERNS.md) | Research / production | Research notes |
| [QUALITY_AND_INNOVATION_AUDIT.md](QUALITY_AND_INNOVATION_AUDIT.md) | Product / engineering | Quality audit |
| [REALITY_IMPERFECTION_LAYER.md](REALITY_IMPERFECTION_LAYER.md) | Character / world art | Realism specification |
| [REPOSITORY_LAYOUT_AND_INTAKE_AUDIT_2026-12-25.md](REPOSITORY_LAYOUT_AND_INTAKE_AUDIT_2026-12-25.md) | Tools / engineering | Historical repository audit |
| [REPOSITORY_STRUCTURE_AUDIT_2026-12-22.md](REPOSITORY_STRUCTURE_AUDIT_2026-12-22.md) | Tools / engineering | Historical repository audit |
| [VERTICAL_SLICE_EXECUTION_PLAN.md](VERTICAL_SLICE_EXECUTION_PLAN.md) | Gameplay / production | Vertical-slice execution plan |
| [VERTICAL_SLICE_RUNTIME_COMPLETION.md](VERTICAL_SLICE_RUNTIME_COMPLETION.md) | Gameplay / QA | Vertical-slice completion record |

## Technical repair notes and subdirectories

| Resource | Responsibility | Role |
|---|---|---|
| [UNITY_RUNTIME_REPAIR_NOTES.md](UNITY_RUNTIME_REPAIR_NOTES.md) | Runtime engineering | Repair notes |
| [CHARACTERS/](CHARACTERS/) | Character engineering / QA | Character audits and references |
| [DesignData/](DesignData/) | Design / systems | Authored fixtures and sample data |
| [Production/](Production/) | Production leads | Production manifests, briefs, quality audits and delivery records |
| [Reports/](Reports/) | Engineering / QA | Generated and dated reports |
| [Schemas/](Schemas/) | Systems / tools | Versioned machine-readable contracts |
| [ThirdPartyLicenses/](ThirdPartyLicenses/) | Asset owners / legal review | Third-party licenses and attributions |

## Status vocabulary

Use these labels in future documents and updates: **Design-only**, **Source implemented**, **Scene-integrated**, **Unity-verified**, **Device-verified**, **Release-approved**. Advance a status only when the corresponding evidence exists. Dated audits remain historical even after later code changes; update or supersede them rather than silently treating them as current.
