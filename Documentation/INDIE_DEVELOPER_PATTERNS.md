# Indie Developer Patterns — DEAD EARTH

This guide records practical patterns observed in small and independently maintained Unity game repositories. It is an adaptation plan for DEAD EARTH, not a code or asset import. Existing DEAD EARTH systems remain authoritative; features are extended rather than replaced.

## Reference projects reviewed

- **Roo-Roo-Roo/survivors-roguelike-kit** — ScriptableObject-driven content, modular combat/skills, event channels, pooling, save/settings, and inspector-friendly authoring.
  - https://github.com/Roo-Roo-Roo/survivors-roguelike-kit
- **nguoimoi123/Survival-Odyssey** — a practical multi-scene survival prototype with inventory, equipment, crafting, world interactions, respawn, and save/load.
  - https://github.com/nguoimoi123/Survival-Odyssey
- **iskoto/beyond-the-island** — a 3D survival project connecting resource gathering, crafting, wildlife AI, player needs, and day/night.
  - https://github.com/iskoto/beyond-the-island
- **mhmdwaelanwr/CoinRushSurvivor** — mobile-first progression, persistent upgrades, touch UI, settings, and editor-side tooling.
  - https://github.com/mhmdwaelanwr/CoinRushSurvivor
- **hmtinc/Project-Flare** — a small third-person survival-shooter project emphasizing self-contained gameplay systems and low external-asset dependence.
  - https://github.com/hmtinc/Project-Flare
- **Jason404T/ArenaSurvival-Unity** — clear separation of movement, shooting, waves, pickups, UI feedback, audio, and game state in a small learning project.
  - https://github.com/Jason404T/ArenaSurvival-Unity

These projects vary in scope and maturity. Their READMEs describe developer-reported features; they are references for design patterns, not proof that every implementation is production-ready.

## Patterns worth adapting

### 1. Data-driven content, not hard-coded content
Keep weapons, items, enemy archetypes, loot tables, and mission tuning in ScriptableObjects with stable IDs. Runtime systems should consume definitions rather than duplicate balance values. Preserve existing save IDs and schema v2 compatibility.

### 2. Small systems with clear ownership
Keep movement, camera, interaction, combat, AI, mission flow, persistence, and presentation as separate responsibilities. Connect them through existing interfaces/events instead of adding another global manager or replacing GameFlow ownership.

### 3. Mobile-aware feedback and performance
Pool repeatable short-lived effects, avoid per-frame allocations, expose touch-friendly controls, and make HUD feedback readable at phone aspect ratios. Pooling must have a safe fallback when an optional pool is not assigned.

### 4. Survival loops that reinforce the story
Use the existing inventory, quests, dialogue, day/night, and Echo Trace systems to make exploration meaningful: clues reveal safe routes, optional supplies support later encounters, and noise/light can change enemy awareness. Do not add hunger/thirst meters merely because another survival game has them; only add mechanics that serve DEAD EARTH's campaign and pacing.

### 5. Playable slices before content multiplication
Build and validate one complete chapter segment: boot → explore → interact → encounter → objective update → checkpoint/save → reload → continue. Only then scale the same proven workflow to more missions.

### 6. Honest project health
Keep a visible status for each feature: designed, implemented, editor-wired, tested in Play Mode, device-tested, or release-verified. A source file or README claim is not evidence of a playable build.

## DEAD EARTH implementation order

1. **Combat reliability:** owner-hierarchy filtering, local-space aim spread, pooled impact feedback, ammo/reload event checks.
2. **Mobile feel:** verify touch ownership/release, aim/fire/reload affordances, safe areas, pause and app-resume behavior.
3. **World loop:** wire existing interaction, inventory, quest, dialogue, Echo Trace, and day/night systems into a single playable scene.
4. **Enemy readability:** perception, investigation, patrol recovery, telegraphed attacks, and fair disengagement.
5. **Persistence:** test checkpoint/new-game/continue flows and backup recovery without changing save schema v2.
6. **Production gates:** Unity compilation, EditMode/PlayMode tests, scene validation, Android IL2CPP build, and physical-device profiling.

## Copying and licensing boundary

Use the repositories above to learn workflows and design decisions. Do not copy their code, art, audio, prefabs, or project files into DEAD EARTH unless the exact file's license and attribution requirements have been checked. Prefer original implementations that fit DEAD EARTH's architecture and existing narrative.

## Current validation note

This document is a research and adaptation plan. It does not claim the Unity Editor, Play Mode, Android build, or physical-device checks have passed. See the modernization changelog and roadmap for the current implementation state.
