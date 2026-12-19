# DEAD EARTH — Runtime Architecture

## Runtime modules
- App: the persistent GameFlowController is the single owner of app phase, scene transitions and pause/time-scale ownership.
- Input: shared mobile input adapter with desktop keyboard/mouse fallback.
- Player: reads shared movement, sprint and jump actions; retains keyboard fallback when the service is absent.
- Camera: consumes look deltas from the shared input adapter; retains legacy input fallback.
- Interaction: ray probe exposes a prompt and consumes the shared interact action.
- Inventory: ScriptableObject item definitions and bounded stack storage.
- Quests: ScriptableObject quest definitions and objective progress.
- Dialogue: data-authored dialogue nodes and branching choices.
- Story: Echo Trace definitions and replayable environmental-memory interactions.
- Characters: NavMesh-based abstract pursuit/return state machine.
- World: normalized day/night cycle.
- Utilities: bounded reusable GameObject pool.
- Save: versioned JSON data with a backup recovery path.

## Required scene wiring
1. Create one persistent systems GameObject and add GameFlowController, MobileInputService, AdventureSaveSystem, InventoryService, QuestJournal, and DialogueRunner as needed. Do not add a second pause/time-scale owner. Do not add duplicate singleton instances.
2. Add ThirdPersonExplorer and CharacterController to the player. Assign the gameplay camera transform.
3. Add OrbitCamera to the gameplay camera and assign the player as its target.
4. Add InteractionProbe to the player (or a dedicated interaction object), assign the gameplay Camera, and connect the UI interact button to MobileInputService.PressInteract.
5. Connect the virtual joystick to SetMove on drag and SetMove(Vector2.zero) on release. Connect look drag to AddLookDelta, sprint press/release to SetSprint(true/false), and jump to PressJump. Jump consumption is exposed but a jump action is not yet implemented in the player controller.
6. Register ItemDefinition and QuestDefinition assets with their runtime services from a scene bootstrap component.
7. Bake a NavMesh and ensure the NavMeshAgent starts on it before enabling AbstractEnemyBrain.
8. Assign the sun Light, ambient Gradient, and intensity curve to DayNightCycle.

## Save compatibility
The save schema is versioned. The current schema is version 1. Unknown future versions are rejected rather than overwritten on load. The backup file is used when the primary save cannot be read.

## Compatibility and validation
The scripts use UnityEngine APIs and avoid third-party packages. The repository does not yet include a Unity project manifest, scenes, prefabs, art/audio assets, a configured Unity license/build runner, or automated test assemblies. Compile and validate in the target Unity Editor version before shipping; Android device profiling and build signing remain release gates.
