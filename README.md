# DEAD-EARTH

Offline, single-player, third-person cinematic tactical action / survival shooter for Android, built with Unity.

## Current product direction
Play as Ajax, an operative stranded on a hostile island. Fight, investigate and survive while questioning radio guidance, rebuilding squad trust and uncovering the truth behind Dr. Eldraski's research. Echo Trace reconstructs authored signal memories and turns evidence into tactical and narrative insight.

## Production baseline
- Unity 6.7.0f1 LTS editor pin.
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

This repository now includes a Unity 6.7.0f1 version pin, Package Manager manifest shell, and GitHub Actions validation workflow. It is not yet a playable game build: scenes, prefabs, serialized assets, UI wiring, dialogue/audio presentation, test assemblies, Unity license configuration and Android device validation remain outstanding.

Documentation does not prove a feature is implemented. Do not claim bug-free status, Unity compilation, PlayMode success, Android packaging or sustained 30 FPS without recorded validation.

## First playable slice
Storm insertion and crash → shore survival tutorial → first patrol encounter → Echo Trace radio investigation → survivor/squad choice → forest escape and checkpoint.
