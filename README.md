# DEAD-EARTH

## Development branch: The Quiet Landing

This branch includes a playable offline field edition of Chapter 01 and a separate Unity implementation using the original campaign runtime. These are **different executables and save slots**. The field edition is tested in Chromium. The Unity scene and Android hardware gates are still open. This is not a full campaign or a Unity release build.



## Current product direction
Play as Ajax, an operative stranded on a hostile island. Fight, investigate and survive while questioning radio guidance, rebuilding squad trust and uncovering the truth behind Dr. Eldraski's research. Echo Trace reconstructs authored signal memories and turns evidence into tactical and narrative insight.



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


