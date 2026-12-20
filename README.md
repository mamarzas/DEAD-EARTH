# DEAD-EARTH

## Development branch: The Quiet Landing

This branch includes a playable offline field edition of Chapter 01 and a separate Unity implementation using the original campaign runtime. These are **different executables and save slots**. The field edition is tested in Chromium. The Unity scene and Android hardware gates are still open. This is not a full campaign or a Unity release build.

- Archive: open `Play/DEAD-EARTH.html` in a recent WebGL 2 browser, or use `Play/DEAD-EARTH-field.apk` for the experimental Android WebView host. No server or login is needed for the HTML.
- On the title screen, choose **New Game**, or select the **AJAX** insignia to inspect the original models, poses and reference sheets. The globe toggles Persian or English. H shows controls.
- Development: [Build and packaging](Documentation/FIELD_BUILD.md), [project record and limitations](Documentation/FIELD_PRODUCTION.md), [asset inventory](Documentation/ASSET_INVENTORY.csv), [test results](Documentation/Validation.txt), [modernization changelog](Documentation/MODERNIZATION_CHANGELOG.md), [indie developer patterns](Documentation/INDIE_DEVELOPER_PATTERNS.md).
- Native scenes: `Assets/Scenes/MainMenu.unity` and `Assets/Scenes/Chapter01.unity`. Load MainMenu after the URP preparation step. The scene entry points construct the play area at runtime.

The original production direction follows. Historical roadmap statements refer to the upstream baseline, not test results for this branch.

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
