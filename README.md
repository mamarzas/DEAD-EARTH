# DEAD-EARTH

A single-player offline third-person cinematic exploration and survival-adventure prototype for Android.

## Current direction
The game focuses on exploration, environmental puzzles, helping survivors, repairing locations, collecting records, narrative choices and chapter-based storytelling. It intentionally does not implement weapon, shooting or armed-combat mechanics.

## Current branch
`feature/exploration-adventure-foundation`

## Implemented code foundation
- Third-person explorer movement and orbit camera.
- Contextual interaction interface/probe.
- Local JSON save foundation.
- App flow state/controller and first-launch boot sequence.
- Offline local settings model.
- Data-driven quest/objective model and journal progress.
- Data-driven dialogue sequence/player.
- Non-combat inventory model.
- Inspector-wirable menu actions.

## Important status
This repository contains runtime scripts and production documentation, not a finished playable game. Unity scenes, prefabs, art, animation, audio, localization assets, Android configuration, builds and physical-device QA still need to be created and validated in Unity Editor.

See:
- [Product experience](Documentation/PRODUCT_EXPERIENCE.md)
- [Screen flow](Documentation/SCREEN_FLOW.md)
- [Implementation plan](Documentation/IMPLEMENTATION_PLAN.md)
- [Android checklist](Documentation/ANDROID_RELEASE_CHECKLIST.md)
- [Android notes](Documentation/ANDROID.md)
