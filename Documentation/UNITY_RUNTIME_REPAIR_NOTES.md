# Unity Runtime Repair Notes

This branch repairs concrete defects found in the root Unity project without deleting existing gameplay content.

## Fixed in this branch

- Rebuilt `MobileInputService` so its class and method boundaries are valid C#, restored the public `ResetInputs()` API used by scene flow/UI code, restored focus/pause/disable input cleanup, and prevented fallback touch input from stealing touches that began over EventSystem UI.
- Repaired `ThirdPersonExplorer` by restoring the missing movement/aim/sprint/crouch state and desired velocity calculation. Analog stick travel now controls walking speed continuously; jump buffering and coyote time remain.
- Repaired the malformed `EnemyCombatBrain` block, restored its missing noise-hearing handlers, connected it to both local noise buses, guarded NavMesh operations, and raised the existing shot event when firing.
- Made delayed object-pool release lease-aware so an old timer cannot release an instance after it has been checked out again.
- Made Android build preparation portrait-only and guarded the optional `ProjectSettings.asset` lookup instead of indexing an empty AssetDatabase result.
- Added safe procedural stand-ins when original model payloads are absent or malformed. These keep mission startup from crashing, but they are temporary visuals, not replacements for the original art.
- Added missing Unity `.meta` files for ten committed runtime scripts.
- Restored the original six missing menu/cinematic images and the Grit texture from the archived Unity tree, preserving the existing root GUID metadata.

## Remaining blockers (not fabricated)

- The original `Assets/Resources/Models/*.bytes` binary model payloads are absent from both the root Resources folder and the nested archived project copy. This branch does not invent replacement binary files. The procedural fallback keeps the scene alive while the original model export is recovered.
- The complete native Unity validation still requires Unity Editor 6000.7.1f1, the appropriate Unity license in CI, and an Android toolchain. A GitHub source update is not proof of Editor import, PlayMode success, NavMesh correctness, IL2CPP output, or device behavior.
- Runtime-generated `FieldUI` pads remain the active mobile HUD. The separate drag/resize HUD components are committed with stable metadata but still require explicit scene/prefab wiring before they can be used as an in-game layout editor.

## Validation to run before merge

1. Open the root project in Unity 6000.7.1f1 and allow a full asset import.
2. Confirm there are no C# compiler errors and no missing-script components.
3. Run EditMode and PlayMode test assemblies.
4. Start Chapter 01, verify all objective interactions, enemy patrol/combat, save/resume, and scene transitions.
5. Test portrait orientation, analog movement, jump while moving, fire + simultaneous look drag, pause/resume and focus loss on a real Android device.
6. Build an ARM64 IL2CPP APK and profile frame time/memory on the target device.
