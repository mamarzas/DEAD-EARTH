# DEAD EARTH — Runtime Architecture

## Runtime modules
- App: persistent GameFlowController owns app phase and scene transitions. Keep pause/time-scale ownership singular.
- Input: shared mobile input service; move toward Unity Input System action maps so touch, keyboard, and gamepad share one action contract.
- Player: camera-relative movement and CharacterController.
- Camera: current orbit camera remains until the vertical slice proves a need for a camera package.
- Interaction: ray probe and IInteractable contract.
- Inventory / Quests / Dialogue: data-authored definitions and runtime services.
- Story: Echo Trace, CampaignContent, CampaignDirector, stable mission/objective/choice IDs.
- Characters: NavMesh-based abstract pursuit/return state machine.
- World: day/night cycle and bounded object pool.
- Save: versioned JSON schema v2 with backup recovery.

## Scene bootstrap contract
1. Create one persistent systems root. Do not duplicate singleton services across scenes.
2. Keep one owner for pause, time scale, app phase, and scene transitions. Audit GameFlowController and any scene UI before wiring pause buttons.
3. Add ThirdPersonExplorer and CharacterController to the player. Assign the gameplay camera transform.
4. Add OrbitCamera to the gameplay camera and assign the player as target.
5. Add InteractionProbe and connect the interaction UI to the shared input service.
6. Connect the virtual joystick to movement input, look drag to look delta, sprint press/release to sprint state, and jump only after the player controller implements jump consumption.
7. Register ItemDefinition and QuestDefinition assets with their runtime services from a scene bootstrap component.
8. Bake a NavMesh and ensure NavMeshAgent starts on it before enabling AbstractEnemyBrain.
9. Assign the sun Light, ambient Gradient, and intensity curve to DayNightCycle.
10. Add CampaignDirector once to the persistent systems root. Wire mission, objective, radio, dialogue, choice, and ending events to presentation adapters; UI must not mutate campaign save data directly.

## Production technology baseline
See PRODUCTION_TECHNOLOGY_2026.md. The project is pinned to Unity 6.7.1f1 LTS. URP and other packages must be installed via that Editor's Package Manager so the exact compatible versions and lock file are generated rather than guessed.

## Save compatibility
Current campaign save schema is v2. Schema v1 data is normalized on load; future unknown schema versions are rejected rather than overwritten. Preserve backup recovery. Add migration tests before changing schema.

## Validation truth
The repository now has a Unity project bootstrap manifest and version pin, but does not yet contain a complete playable Unity project: scenes, prefabs, serialized input/content assets, full ProjectSettings, automated test assemblies, and Android signing configuration remain to be added. The GitHub workflow's static audit is not Unity compilation. EditMode/PlayMode validation requires configured Unity license secrets; Android build additionally requires an enabled chapter scene and Android Build Support. Profile the minimum target Android device before making performance claims.
