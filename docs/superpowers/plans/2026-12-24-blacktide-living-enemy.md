# Implementation plan — BLACKTIDE living enemy system

**Branch:** feature/blacktide-living-enemy-system  
**Base:** world/red-bay-open-world-rebuild  
**Target:** Chapter 01 missions 01-01, 01-02 and 01-03.

## Implemented in this branch

1. Preserved the current project Canon and did not add the earlier improvised Harlan/Neda story.
2. Authored exactly 50 enemy appearances across the three playable missions: 17 / 17 / 16.
3. Added 40 runtime profiles to the existing 10-profile book, for exactly 50 unique spawn/profile IDs.
4. Expanded the archetype catalog to 34 entries: 20 BLACKTIDE, 7 SURVIVORS, 7 INFECTED.
5. Extended the existing EnemyCombatBrain and EnemySquadCoordinator; no second brain stack was introduced.
6. Added bounded per-agent evidence memory, provenance, exponential confidence decay and source-aware record merging.
7. Added delayed local squad reports and commander-only command relays.
8. Added profile-driven vigilance, patience, memory, listening, communication, risk and team-trust tuning.
9. Added deterministic patrol micro-pauses using existing Look/Listen animation states and a short suppression overlay.
10. Added EditMode regression tests and Python static audits for profile/roster consistency.

## Explicitly pending

- New distinct 3D character meshes, rigging, skin weights, UV/PBR, LODs, prefab integration and deformation acceptance.
- New voice recordings, radio foley, weapon audio and music.
- Unity Editor compilation, Play Mode, scene/prefab validation, NavMesh and physics runtime.
- Android build, FPS/memory/thermal profiling and device visual QA.

## Verification boundary

Run JSON/Python static validation only in this asset-production phase. Do not execute Unity runtime/editor tests unless explicitly requested. Do not claim models, voice assets or device performance are ready until actual acceptance evidence exists.
