# DEAD-EARTH — Runtime Architecture

**Canonical root:** the Unity project at repository root. Nested Unity project copies are archival references only.

## Runtime modules

- **App:** `GameFlowController` is the single owner of scene transitions, pause and game phase.
- **Settings:** `GameSettingsService` is the single versioned runtime/persistence owner. `GameSettings` is a compatibility facade; legacy PlayerPrefs data is migrated once. `FieldUI.Settings` exposes icon-led Audio, Graphics, Controls, Interface, Accessibility and Gameplay tabs with live sliders, state cards, immediate application and confirmed reset. Schema 4 stores UI opacity, high contrast, touch feedback and subtitle presentation preferences.
- **Input:** `MobileInputService` unifies touch UI and desktop fallback input. `FieldPad` owns pointer IDs and release cleanup; touch actions can be held/released. The Chapter 01 runtime HUD is editable in-game: controls can be dragged, resized, assigned individual opacity, reset and saved in three local profiles without leaving the safe area.
- **Player:** `ThirdPersonExplorer` uses camera-relative CharacterController motion, acceleration/deceleration, air control, buffered jump, coyote time, variable jump height and ceiling-safe crouch clearance.
- **Camera:** `OrbitCamera` handles orbit, aim sensitivity, obstruction and optional reduced-motion-aware shake.
- **Combat:** `WeaponController` owns ammo, reload, shot cadence, muzzle/tracer/recoil binding, damage and one perception stimulus per shot.
- **AI:** `EnemyCombatBrain` uses Patrol, Suspicious, Investigate, Search, Engage and Dead states; evidence-based perception; attenuated local sensory clues; patrol-group delayed intel; and utility-scored NavMesh cover, flank, advance and retreat choices.
- **Story:** `CampaignContent` contains the authored 5-chapter/15-mission catalog, choices and 27 dialogue beats, including 3 new caption-only Chapter 01 character/foreshadowing beats. `CampaignDirector` owns idempotent progress and consequences.
- **Project render-pipeline setup:** `DeadEarthUrpProjectBootstrapper` creates and assigns the missing URP 17 UniversalRenderer and Pipeline assets, enables HDR/depth/SRP Batcher/main and soft shadows, and guards Red Bay world generation against a missing or incompatible active pipeline. It preserves any non-URP pipeline rather than silently replacing it.
- **Environmental AI/rendering:** `RedBayEnvironmentalDirector` applies deterministic biome/time/campaign-signal utility scoring to local weather profiles and keeps a bounded acoustic-disturbance memory; it feeds `RedBayWeatherController`, `RealityImperfectionController`, biome particles, URP grading, three depth-clipped local raymarched fog volumes and fair atmospheric sight attenuation in `EnemyCombatBrain`. Actor climate probes receive biome temperature/wetness. The presentation path also includes throttled planar reflections, foliage transmission and light shafts. It is offline and presentation-only with respect to campaign progression.
- **Character skin rendering:** `DeadEarth/Character/SkinSSS` is a mobile single-scattering URP skin shader. `CharacterSkinSurfaceAssetBuilder` creates shared tileable pore/roughness/redness/blemish microdetail and derived material variants only for explicitly named skin/flesh/epidermis slots; `CharacterSkinEnvironmentBinder` propagates live wetness/temperature using MaterialPropertyBlocks. Source GLBs and non-skin materials remain unchanged. See `Documentation/RED_BAY_ENVIRONMENTAL_AI_FRAMEWORK_FA.md`.
- **Chapter 01 world:** `LandingIsland` reads `Landing.json`, creates collision/navmesh sources, builds NavMesh asynchronously, and streams visual props by 24m sectors using bounded per-model pooling.
- **Models/rendering:** `FieldModels` parses the repository's GLB-derived `.bytes` TextAssets and caches templates/meshes. The vertex-colour field shader provides explicit SRP-Batcher-compatible URP shadow-caster and depth-only passes. Existing `.meta` GUIDs remain authoritative.
- **Actor embodiment:** `ActorAnatomyRig` resolves semantic human/infected/quadruped bone slots from Humanoid avatars or Generic hierarchy names; `ActorEmbodiment` adds motion-derived gait, posture, interaction, finger, landing and non-graphic impact offsets over existing clips. `FieldActor` and `InteractionProbe` wire the player/enemy movement and loot-interaction events. This is a procedural pose layer, not a medical simulator or a full skin-weight/IK/ragdoll pipeline; see `Documentation/ANATOMY_AND_MOTION_SYSTEM.md`. Narrative cues (`Listen`, `Inspect`, `Search`, `Signal`, `Escort`, `Reflect`) connect radio captions, Echo Trace / mission interactions, Blacktide awareness and the Eldraski escort to readable body language through the optional `IActorEmbodimentCue` contract. Successful interactions can supply a temporary object-focus transform; a separate smoothed tension/confidence channel communicates story pressure without replacing locomotion.
- **Audio/UI:** `FieldAudio` reacts to settings changes and separates subtitle body text from speaker labels; `FieldUI` and `FieldPad` generate responsive UI at runtime. `MenuGlyph` draws the settings category icons as original vector geometry.
- **Save:** `AdventureSaveSystem` stores versioned JSON with validation and backup recovery. Checkpoint and resume positions are distinct.

## Scene/content reality

The current tree contains `MainMenu.unity` plus all 15 canonical mission scene files. `ProjectSettings/EditorBuildSettings.asset` registers all 15 mission scenes as enabled. `CampaignMissionSceneCatalog` maps every authored mission ID to its scene; `CampaignDirector.BeginMission` resolves the mission and requests scene transitions through the single `GameFlowController` owner.

Do not infer fifteen bespoke or production-finished levels from those files. `CampaignMissionSceneBuilder` generates the fourteen non-opening scenes by copying the Chapter 01 template scene and changing its scene label. Mission-specific props, objectives, patrols and atmosphere are supplied by authored layout data. The current content is a greybox/blockout campaign implementation; final art, cinematic staging, animation/voice completeness and mission-by-mission Unity PlayMode/device acceptance remain open. Chapters 02-05 have authored campaign and route data, but their existence as release-quality playable content is not verified.

Chapter 01 has 50 authored enemy-presence entries across missions 01-01, 01-02 and 01-03, with 50 corresponding profile records. They still resolve to two runtime model families (`Sentry` and `Warden`); profile count and patrol-presence count are not unique character-model counts.

`LandingIsland` creates the full collision and navigation source set but instantiates visible prop models only for the current sector and its nearby neighbors. Enemy NavMesh agents are not spawned until asynchronous navigation has completed and been activated.

## Input and project settings

Gameplay still uses the legacy `UnityEngine.Input` API and `StandaloneInputModule`; do not assume Input System action maps are wired. The root repository currently lacks the generated `ProjectSettings/ProjectSettings.asset` and `Packages/packages-lock.json`. These must be generated by the pinned Unity Editor and committed before CI can claim a reproducible Unity build.

## Safe change rules

1. Keep one persistent systems root and one owner for app state/time scale/scene transitions.
2. Do not merge either nested Unity project wholesale.
3. Preserve existing Unity `.meta` files and GUIDs when restoring assets.
4. Use stable objective/choice/evidence IDs; never encode mission semantics as target-array indexes.
5. Keep world model instantiation bounded; do not reintroduce eager creation of every prop.
6. Treat source-level checks as static evidence only. Unity compile, tests, Android build and device profiling require actual Editor/runner/device logs.


## Assembly boundaries and authoritative ownership

The executable ownership map is maintained at [`Documentation/Architecture/OWNERSHIP_CONTRACT.json`](Architecture/OWNERSHIP_CONTRACT.json). It records the runtime, Editor, EditMode and PlayMode assembly dependency constraints plus the canonical source declaration/path for each high-level system owner. GitHub Actions enforces it with `python scripts/audit_architecture_contract.py`, while the related regression suite lives in `scripts/tests/test_architecture_contract.py`.

The dependency direction is intentionally one-way:

```text
Unity packages / engine APIs
          ↑
DeadEarth.Runtime  ←  DeadEarth.Editor (Editor-only tooling)
       ↑   ↑
       │   └──────── DeadEarth.EditTests (Editor-only)
       └──────────── DeadEarth.PlayTests (runtime-facing)
```

Runtime must not reference Editor or test assemblies. Editor tooling may reference Runtime and its rendering-tool dependencies, but test assemblies may not become production dependencies. EditMode tests can inspect Editor tooling; PlayMode tests remain runtime-facing. Both test assemblies are excluded from normal auto-reference discovery.

This is a modular-monolith policy: keep the current deterministic C# runtime and focused MonoBehaviours, extract pure domain math behind testable seams, and retain ScriptableObjects for authored definitions. Do not introduce a second campaign, save, scene-flow, movement, audio or input owner. DOTS/Entities is an opt-in performance tool for a measured high-volume workload, not a wholesale replacement for actor, mission or save ownership.
