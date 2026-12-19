# DEAD EARTH — Runtime Architecture

## Runtime modules
- Core: persistent game phase and pause/time-scale ownership.
- Input: UI-driven mobile input adapter with desktop editor fallback.
- Inventory: ScriptableObject item definitions and bounded stack storage.
- Quests: ScriptableObject quest definitions and runtime objective progress.
- Dialogue: data-authored dialogue nodes and branching choices.
- Characters: NavMesh-based abstract pursuit/return state machine.
- World: normalized day/night cycle.
- Utilities: bounded reusable GameObject pool.

## Unity integration
1. Add the required components to dedicated scene objects; avoid duplicate singleton instances.
2. Assign item/quest definitions and register them with their runtime services during scene bootstrap.
3. Connect virtual joystick and touch buttons to MobileInputService public methods.
4. Bake a NavMesh before enabling AbstractEnemyBrain.
5. Assign the sun and ambient gradient to DayNightCycle.

## Compatibility and validation
The scripts intentionally use UnityEngine APIs and avoid third-party packages. The repository does not yet include a Unity project manifest, scenes, prefabs, assets, or a configured Unity license/build runner. Compile and validate in the target Unity Editor version before shipping; Android device profiling and build signing remain release gates.
