# DEAD-EARTH — Product Direction 2026

The canonical product and scope decision lives in [PRODUCT_DIRECTION_LOCK.md](PRODUCT_DIRECTION_LOCK.md). DEAD-EARTH is an offline, single-player, third-person cinematic tactical action / survival shooter for Android, with Echo Trace as its signature investigation mechanic.

## Product identity
Play as Ajax, survive the island operation, work with (and question) Cypher's radio guidance, reunite with Shadow, Medix and Blaze, and find Dr. Eldraski. Combat, exploration, stealth, squad trust and reconstructed signal evidence are complementary parts of one experience.

## Approved vertical slice
Chapter 01 — The Quiet Landing (15–20 minutes): storm insertion and crash → shore survival tutorial → one readable patrol encounter → Echo Trace investigation → one survivor / squad trust choice → forest escape and checkpoint.

## MVP boundaries
- Ajax as the only playable character.
- One polished mission area, one primary firearm and optional sidearm only if fully supported.
- At most two enemy archetypes.
- Core movement/camera, touch aim/fire/reload, health/ammo, interaction, objective, subtitles, checkpoint and save/load.
- One authored Echo Trace sequence and one consequential choice.
- Full five-chapter campaign, advanced squad commands, heavy enemies, thermal optics, extensive arsenal, bosses and branching endings remain future milestones.

## Quality bar
Combat must be readable and fair on touch screens. AI detection and attacks need clear telegraphs; mandatory encounters need cover and alternate routes; no enemy spawn behind the player. Echo Trace must be deterministic, cancellable and replayable. Persian RTL and English localization require actual UI testing.

## Validation status
This file defines design intent, not implementation status. Unity compile, automated tests, Android build and physical-device profiling must be recorded only after they have actually run. See [VERTICAL_SLICE_EXECUTION_PLAN.md](VERTICAL_SLICE_EXECUTION_PLAN.md).
