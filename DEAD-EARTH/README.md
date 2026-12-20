# DEAD-EARTH

## Red Bay refit / 0.2.0

Extract the whole directory. `DEAD-EARTH/` is the Unity project root. `FieldPlayer/` is a separate Vite, React, Three.js and Android WebView project. This is a developer handoff, not a Unity release. The two builds use different controllers, application IDs, runtime code, save locations and build tools. They share authored content through a build-time exporter only.

- **Play now:** open `Play/DEAD-EARTH.html` from the extracted ZIP in an up-to-date WebGL 2 browser. No server is needed. Use **New Game**, the globe for Persian or English, and H for controls. Select AJAX to inspect operators, poses and reference sheets. The menu's online entry is an unavailable-state page. There is no matchmaking or server.
- **Android test artifact:** `Play/DEAD-EARTH-field.apk` contains the offline Field edition, not a Unity player. It is signed for development and has not been installed or run on hardware here. Do not ship it.
- **Develop the Field player:** packaged resources are included. From `FieldPlayer/`, run `npm ci` then `npm run dev`. In a Git-only checkout run `python3 scripts/export_player.py` first at the Unity root. The hosted Game files link is intentionally hidden where no release files are installed.
- **Develop native Unity:** use `6000.7.1f1` with Android support. Read the preparation steps below before opening MainMenu. The two .unity scenes are serialized roots for runtime construction, not prebuilt terrain levels. Editor import, shader compilation, EditMode, PlayMode, signed bundle and physical Android tests are outstanding.
- **Scope:** Chapter 01 remains three playable Field missions with 13 objectives. The later 12 missions are catalog data. No new playable heroes, chapters, maps, orientation policies or required online services were introduced.

### Project records

- [Build either edition, test or reproduce the ZIP](Documentation/FIELD_BUILD.md)
- [Investigation, priorities and import audit](Documentation/Audit/INVESTIGATION.md) and [42 branch and PR trees](Documentation/Audit/REVIEW_HEADS.csv)
- [Technical report, resolved issues and limitations](Documentation/REFIT.md) and [changed files](Documentation/Audit/CHANGED_FILES.csv)
- [Baseline asset comparison](Documentation/Audit/BASELINE_ASSETS.csv), [gap assessment](Documentation/Audit/ASSET_GAPS.md) and [current asset inventory](Documentation/ASSET_INVENTORY.csv)
- [Separate online architecture and deferred work](Documentation/ONLINE.md)
- [Test record](Documentation/Validation.txt), [run logs](Documentation/QA) and [browser captures](Documentation/QA/Captures)

The new reports above take precedence over historical claims in older planning material. `Documentation/History/0.1` keeps the previous release record. `Recovery/Original.zip` preserves the normalized baseline before the asset refit. Extract it **outside** this Unity project for comparison, never into `Assets/`. `Recovery/CompanionEvidence.zip` preserves the original companion artwork and captures. `SHA256SUMS.txt` covers the outer archive contents.

## Original project direction

Offline, single-player, third-person cinematic tactical action / survival shooter for Android, built with Unity.

## Current product direction
Play as Ajax, an operative stranded on a hostile island. Fight, investigate and survive while questioning radio guidance, rebuilding squad trust and uncovering the truth behind Dr. Eldraski's research. Echo Trace reconstructs authored signal memories and turns evidence into tactical and narrative insight.

## Production baseline
- Unity 6.7.1f1 LTS editor pin.
- URP mobile rendering target; install the exact compatible package through Package Manager and commit its lock file.
- Device-agnostic input architecture: touch first, with keyboard/gamepad using the same action maps.
- Modular C# runtime and data-authored campaign with stable IDs.
- GitHub Actions repository audit plus gated GameCI Unity tests / Android build.

Read Documentation/PRODUCTION_TECHNOLOGY_2026.md before adding packages or changing the engine baseline.

## Canonical design documents
- Product Direction Lock
- Product Direction 2026
- Campaign Narrative & Cinematic Gameplay Blueprint
- Complete Campaign Story Bible
- Campaign Runtime Integration
- Vertical Slice Execution & Quality Plan
- Product Experience
- Runtime Architecture
- Production Technology & Delivery Plan
- Quality & Innovation Audit

## Implemented campaign runtime foundations
- Authored 5-chapter / 15-mission catalog with stable objective IDs and radio cue keys.
- CampaignDirector for idempotent objective progress, choices, evidence scoring, squad trust and three deterministic ending routes.
- World interaction components for mission objectives and story choices, plus persistent radio-beat and mission-scoped dialogue triggers.
- Save schema v2 with v1 migration compatibility for campaign state.

## Scope and implementation truth
The approved MVP is one 15–20 minute coastal-to-forest mission with Ajax, a tightly bounded weapon/enemy set, one Echo Trace sequence, one meaningful trust choice and checkpoint/save/load. Full campaign, advanced squad systems and large arsenal are later milestones.

At the upstream baseline the repository included the Unity version pin, an empty Package Manager manifest and GitHub Actions validation. The development branch has since added project content and an alternate playable build. See the branch record above for the current verification boundary.

Documentation does not prove a feature is implemented. Do not claim bug-free status, Unity compilation, PlayMode success, Android packaging or sustained 30 FPS without recorded validation.

## First playable slice
Storm insertion and crash → shore survival tutorial → first patrol encounter → Echo Trace radio investigation → survivor/squad choice → forest escape and checkpoint.
