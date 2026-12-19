# DEAD-EARTH

Offline, single-player, third-person cinematic tactical action / survival shooter for Android, built with Unity (pin exact Editor/package versions in the complete project).

## Current product direction
Play as Ajax, an operative stranded on a hostile island. Fight, investigate and survive while questioning radio guidance, rebuilding squad trust and uncovering the truth behind Dr. Eldraski's research. Echo Trace reconstructs authored signal memories and turns evidence into tactical and narrative insight.

## Canonical design documents
- [Product Direction Lock](Documentation/PRODUCT_DIRECTION_LOCK.md)
- [Product Direction 2026](Documentation/PRODUCT_DIRECTION_2026.md)
- [Campaign Narrative & Cinematic Gameplay Blueprint](Documentation/CAMPAIGN_NARRATIVE_BLUEPRINT.md)
- [Complete Campaign Story Bible](Documentation/CAMPAIGN_STORY_BIBLE.md)
- [Campaign Runtime Integration](Documentation/CAMPAIGN_RUNTIME_INTEGRATION.md)
- [Vertical Slice Execution & Quality Plan](Documentation/VERTICAL_SLICE_EXECUTION_PLAN.md)
- [Product Experience](Documentation/PRODUCT_EXPERIENCE.md)
- [Runtime Architecture](Documentation/ARCHITECTURE.md)
- [Quality & Innovation Audit](Documentation/QUALITY_AND_INNOVATION_AUDIT.md)

## Implemented campaign runtime foundations
- Authored 5-chapter / 15-mission catalog with stable objective IDs and radio cue keys.
- CampaignDirector for idempotent objective progress, choices, evidence scoring, squad trust and three deterministic ending routes.
- World interaction components for mission objectives and story choices, plus persistent radio-beat triggers.
- Save schema v2 with v1 migration compatibility for campaign state.

These are runtime code modules and authored content contracts; scene objects, UI, dialogue/audio presentation and level geometry still need Unity-side integration.

## Planned gameplay foundations
Third-person movement/camera, mobile input, contextual interaction, combat/health/weapon foundations (subject to source audit), local save, app flow, quest journal, branching dialogue, inventory, Echo Trace and mission progression.

## Scope and implementation truth
The approved MVP is one 15–20 minute coastal-to-forest mission with Ajax, a tightly bounded weapon/enemy set, one Echo Trace sequence, one meaningful trust choice and checkpoint/save/load. Full campaign, advanced squad systems and large arsenal are later milestones.

This repository's Unity completeness and implementation state must be verified from actual project files and test logs. Documentation does not prove a feature is implemented. Do not claim bug-free status, Unity compilation, PlayMode success, Android packaging or sustained 30 FPS without recorded validation.

## First playable slice
Storm insertion and crash → shore survival tutorial → first patrol encounter → Echo Trace radio investigation → survivor/squad choice → forest escape and checkpoint.
