# DEAD-EARTH

Offline, single-player, third-person cinematic exploration/adventure for Android, built with Unity 6 (pin exact Editor/package versions in the complete project).

## Current product direction
The approved target is **story-led exploration and environmental puzzles, not a shooter**. Players explore a storm-isolated island, reconstruct authored memories with Echo Trace, investigate evidence, help survivors and make consequential choices. No firearms, ammunition, player/enemy combat, combat HUD or multiplayer are in the approved vertical slice.

Read:
- [Product Direction Lock](Documentation/PRODUCT_DIRECTION_LOCK.md)
- [Vertical Slice Execution & Quality Plan](Documentation/VERTICAL_SLICE_EXECUTION_PLAN.md)
- [Product Experience](Documentation/PRODUCT_EXPERIENCE.md)
- [Runtime Architecture](Documentation/ARCHITECTURE.md)
- [Quality & Innovation Audit](Documentation/QUALITY_AND_INNOVATION_AUDIT.md)

## Runtime foundations visible in source
Third-person movement/camera; mobile input; contextual interaction; local JSON save; app flow; quest journal; branching dialogue; inventory; Echo Trace discovery; utility pool; local settings.

## Scope correction
A combat prototype was merged into main by PR #5 before the current exploration-first direction was locked. Combat files remain pending a full-project reference audit. They are not approved gameplay scope and must not be wired into the exploration slice. Do not remove them until scene/prefab serialized references are checked in the complete Unity project.

## Project completeness and validation
The current Git tree does **not** contain a complete Unity project: Packages/manifest.json, ProjectSettings/ProjectVersion.txt, authored scenes/prefabs, test assemblies and build pipeline are absent. Unity compilation, PlayMode validation, Android packaging and physical-device profiling have not been completed. Do not describe this repository as a bug-free playable game.

## Vertical slice
Chapter 01 — The Quiet Coast (15–20 min): arrival → evidence discovery → first Echo Trace → environmental power-routing puzzle → survivor choice → weather-driven route choice → relay activation → chapter save and mystery hook.

## Validation boundary
Source/design changes require Unity Editor compile, EditMode/PlayMode tests, Android build and real-device QA before release claims.
