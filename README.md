# DEAD-EARTH

Offline single-player third-person Android game foundation built for Unity 6 LTS.

## Current development branch

`feature/modern-combat-foundation`

This branch layers a modular combat prototype over the existing exploration, story and progression foundation. The main branch remains unchanged; review and merge this branch only after importing it into the target Unity project and running the validation checklist.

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

## Combat prototype

See [Combat foundation](Documentation/COMBAT_FOUNDATION.md) for setup, controls, assumptions and known integration work.

## Project status

This repository contains C# runtime foundations and production documentation, not a finished playable build. Unity scenes, prefabs, ScriptableObject assets, UI wiring, animations, VFX, audio, localization, NavMesh baking, Android configuration, builds and physical-device QA still need to be created and validated in Unity Editor.

## Validation boundary

Changes in this branch have been reviewed at source level only. They have not been compiled or run in Unity Editor, and no Android device/build test has been performed. Do not treat the prototype as production-ready until those checks pass.

See:
- [Quality and innovation audit](Documentation/QUALITY_AND_INNOVATION_AUDIT.md)
- [Product experience](Documentation/PRODUCT_EXPERIENCE.md)
- [Screen flow](Documentation/SCREEN_FLOW.md)
- [Implementation plan](Documentation/IMPLEMENTATION_PLAN.md)
- [Android checklist](Documentation/ANDROID_RELEASE_CHECKLIST.md)
- [Android notes](Documentation/ANDROID.md)
