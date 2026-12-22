# DEAD-EARTH

## Canonical Unity project

The canonical game project is the Unity project at the repository root:

- `Assets/`
- `Packages/`
- `ProjectSettings/`

The nested `DEAD-EARTH/` and `IMPORT_EXTRACTED/DEAD-EARTH/` directories are historical/import copies, not alternate roots to merge wholesale. `FieldPlayer/` is a separate web application and contains the exporter-produced GLB mirror used to recover Unity model payloads; it is not the Unity game runtime.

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

See [Documentation/ENEMY_MODEL_AUDIT.md](Documentation/ENEMY_MODEL_AUDIT.md) for the repository license review, verified character counts, source-intake status and import gates. Chapter 01 currently has 10 enemy spawn entries but only 2 distinct runtime enemy model families (`Sentry` and `Warden`). Source candidates are not counted until they are actually imported and validated.

## Import workflow safety

Archive and third-party asset import workflows are manual-only. See [Documentation/WORKFLOW_SECURITY.md](Documentation/WORKFLOW_SECURITY.md) for the execution policy and remaining archive-hardening requirements.

## Campaign scope

The authored campaign catalog contains 5 chapters and 15 missions, 6 meaningful choices, and 27 authored dialogue beats (24 with existing voice clips plus 3 new caption-only character beats). The currently wired Unity gameplay scene covers Chapter 01 missions 01-01 through 01-03. Chapters 02-05 do not yet have playable Unity scenes/content. Completing the campaign catalog is not the same as implementing every mission. The Unity Campaign Dossier now presents all five chapter key-art panels while explicitly marking Chapters 02–05 as previews, not playable content. The Echo Archive also uses the Echo Trace device concept image. See [Documentation/ART_ASSET_INTEGRATION.md](Documentation/ART_ASSET_INTEGRATION.md) and the provenance record at [Documentation/Production/CAMPAIGN_ART_MANIFEST.json](Documentation/Production/CAMPAIGN_ART_MANIFEST.json); redistribution rights still need owner confirmation before release.

The Red Bay chapter now has a 1 km open-world authoring pipeline with a 1,025 x 1,025 heightmap, five terrain layers, 1,450 broadleaf tree instances, a Caspian coast, five landmark zones, a trail network and a pre-baked terrain NavMesh. Run **DEAD-EARTH > World > Assemble Red Bay Open World (1 km)** in Unity 6000.7.1f1. See [Documentation/RED_BAY_OPEN_WORLD.md](Documentation/RED_BAY_OPEN_WORLD.md) and [Documentation/RED_BAY_VISTA.md](Documentation/RED_BAY_VISTA.md). The world builder remains an Editor-time step; Unity PlayMode and Android performance validation are still required.

Chapter 01 runtime data is generated from `Assets/Resources/Landing.json` and currently describes 1,703 props, 13 objective targets, 10 enemies and 15 world sectors.

## Current main-branch audit

The current main baseline and prioritized remaining work are tracked in
[Documentation/MAIN_BRANCH_AUDIT_2026-12-20.md](Documentation/MAIN_BRANCH_AUDIT_2026-12-20.md).
That audit distinguishes source-level implementation from Unity Editor, Android and
physical-device verification.

## World simulation direction

The unified event-history, evidence-inference and adaptive-world architecture is documented in [Documentation/CAUSAL_WORLD_MEMORY_DESIGN.md](Documentation/CAUSAL_WORLD_MEMORY_DESIGN.md), with implementation contracts in [Documentation/CAUSAL_WORLD_MEMORY_TECHNICAL_SPEC.md](Documentation/CAUSAL_WORLD_MEMORY_TECHNICAL_SPEC.md).

**Runtime status:** the first C# vertical slice is now implemented in [Documentation/WORLD_MEMORY_RUNTIME_V1.md](Documentation/WORLD_MEMORY_RUNTIME_V1.md). First-time Echo Trace discovery writes one bounded campaign event and one provenance-linked player observation through the existing save path. Save schema v4 migrates v1-v3 saves without inventing historical observations; `CampaignDirector` remains the only campaign progression owner. This is not yet a full causal simulation: actor perception/memory, physical trace degradation, hypotheses and regional effects remain design/reference work.

The Red Bay medical incident fixture is defined by [Documentation/DesignData/red_bay_medical_incident.json](Documentation/DesignData/red_bay_medical_incident.json) and [its JSON Schema](Documentation/Schemas/causal-world-memory-incident.schema.json). The fixture defines a causal event graph, seven traces, six player-observation gates, three competing hypotheses, material exposure profiles, bounded actor-memory cases and acceptance tests. A standalone Python reference model and 11 invariant tests live in [Tools/CausalWorldMemory](Tools/CausalWorldMemory/README.md); repository CI runs the fixture validator and reference-model suite independently of the Unity build.

## Verification boundary — 2026-12-20

- GitHub Actions repository invariant/readiness validation passes on the repair branch.
- Unity EditMode/PlayMode tests and Android packaging were skipped because the GitHub runner has no `UNITY_LICENSE` secret. The static readiness audit also reports that `Packages/packages-lock.json` and Unity-generated `ProjectSettings/ProjectSettings.asset` are absent. When a valid Unity license is configured, CI will attempt to open/import the project and run tests/build even if those generated files are not yet checked in; their generation/import outcome must then be reviewed.
- Unity Editor compilation/import, PlayMode execution, Android IL2CPP build, physical-device behavior, visual QA and performance profiling are **not verified**.

Do not describe the game as bug-free, fully playable, Android-ready or 10/10 until those gates and the remaining campaign/content work are completed.
