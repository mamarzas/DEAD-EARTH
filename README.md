# DEAD-EARTH

Offline single-player third-person Android game foundation built for Unity 6 LTS.

## Current development direction

The next milestone is a premium 10–15 minute playable chapter built around the signature **Echo Trace** mechanic, a hybrid adaptive/diegetic combat HUD, touch-native controls, cinematic coastal-island atmosphere, offline save/resume, accessibility and measured Android performance.

See [Product Direction 2026](Documentation/PRODUCT_DIRECTION_2026.md) for the product thesis, visual direction, vertical-slice scope and quality gates.

## Campaign narrative

The five-chapter cinematic campaign, director-style mission flow, character arcs, unlock progression, branching endings, gameplay inspirations and implementation mapping are documented in [Cinematic Campaign Narrative](Documentation/CINEMATIC_CAMPAIGN_NARRATIVE.md).

## Existing combat foundation

The source-level combat and mobile-control foundation was merged through [PR #5](https://github.com/mamarzas/DEAD-EARTH/pull/5). It remains a source-level foundation pending Unity validation.

See [Combat foundation](Documentation/COMBAT_FOUNDATION.md) for setup, controls, assumptions and known integration work.

## Runtime foundations

- Third-person explorer movement and orbit camera.
- Touch virtual-stick and right-side camera-drag input fallback, plus UI-callable input actions.
- Contextual interaction interface and probe.
- Local JSON save foundation with backup/rollback behavior.
- App flow state/controller and chapter navigation.
- Data-driven quest/objective model and journal progress.
- Branching, data-driven dialogue nodes and runner.
- Persistent Echo Trace discovery interactions for environmental storytelling.
- Data-driven inventory service with bounded, atomic stack additions.
- Data-driven weapon definitions and hitscan weapon controller.
- Health/damage contracts with damage/heal/death events.
- Basic enemy NavMesh patrol, field-of-view/line-of-sight detection, investigation and attack loop.
- Reusable object pool foundation and offline settings model.

## Project status

This repository contains C# runtime foundations and production documentation, not a finished playable build. Unity scenes, prefabs, ScriptableObject assets, UI wiring, animations, VFX, audio, localization, NavMesh baking, Android configuration, builds and physical-device QA still need to be created and validated in Unity Editor.

## Validation boundary

Changes have been reviewed at source level only. They have not been compiled or run in Unity Editor, and no Android device/build test has been performed. Do not treat the prototype as production-ready until those checks pass.

## Production documentation

- [Cinematic Campaign Narrative](Documentation/CINEMATIC_CAMPAIGN_NARRATIVE.md)
- [Product Direction 2026](Documentation/PRODUCT_DIRECTION_2026.md)
- [Quality and innovation audit](Documentation/QUALITY_AND_INNOVATION_AUDIT.md)
- [Product experience](Documentation/PRODUCT_EXPERIENCE.md)
- [Screen flow](Documentation/SCREEN_FLOW.md)
- [Implementation plan](Documentation/IMPLEMENTATION_PLAN.md)
- [Android checklist](Documentation/ANDROID_RELEASE_CHECKLIST.md)
- [Android notes](Documentation/ANDROID.md)
