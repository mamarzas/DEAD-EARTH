# Archive-to-Unity Integration Review

**Scope:** static comparison of the seven core runtime/editor files present in the active repair branch against the corresponding files inside the uploaded archive's nested `DEAD-EARTH/` project folder.

**Safety boundary:** this review does not import archive files into the active project, modify scenes/prefabs, change mission data, or alter `main`.

## Executive decision

Do **not** replace the active repair-branch scripts with the archived copies. In the inspected high-risk systems, the active branch contains later defensive fixes that the archived copies do not have. A wholesale copy would reintroduce known crash/race risks and could regress mobile input.

## File-by-file comparison

| System | Active repair branch | Archived copy | Decision |
|---|---|---|---|
| `MobileInputService.cs` | 268 lines; includes focus/pause/disable input resets, EventSystem touch filtering, explicit UI ownership and fallback touch zones | 139 lines; earlier touch-routing implementation | Keep active version. Do not overwrite it with archive copy. |
| `ThirdPersonExplorer.cs` | 179 lines; analog movement, acceleration/deceleration, sprint/crouch scaling, buffered jump and coyote time | 151 lines; includes jump events but lacks the active version's same movement refinements | Keep active movement implementation; selectively review event hooks only if a verified consumer needs them. |
| `EnemyCombatBrain.cs` | 352 lines; guarded NavMesh access and combat-noise integration | 319 lines; older implementation with less consistent guard coverage | Keep active implementation. Review behavior in Unity before tuning enemy numbers or damage. |
| `OrbitCamera.cs` | 78 lines; low default sensitivity (0.045) and bounded settings multipliers | 89 lines; default sensitivity 0.16 and wider multiplier range | Keep active low-sensitivity camera. Do not import the archived sensitivity behavior. |
| `ObjectPool.cs` | 94 lines; lease-version protection for delayed release | 49 lines; no lease-version protection | Keep active implementation. Replacing it risks stale coroutine releases after object reuse. |
| `FieldModels.cs` | 268 lines; validates missing/invalid model payloads and creates a temporary fallback | 165 lines; dereferences `Resources.Load<TextAsset>(...).bytes` without a null guard | Keep active implementation. The archive has metadata and GLB files, not the expected Unity `.bytes` payloads. |
| `FieldBuild.cs` | 91 lines; portrait-only configuration and guards the ProjectSettings lookup | 79 lines; indexes `LoadAllAssetsAtPath(...)[0]` without checking for an empty result and disables portrait autorotation | Keep active implementation. |

## Important asset finding

The archive audit lists:
- 54 `.bytes.meta` files under the archived Unity Resources model folder.
- 108 GLB paths, corresponding to 54 model names duplicated in two FieldPlayer locations.
- No `.bytes` model payload files.

A `.meta` file is not the model itself. The GLB files are not automatically compatible with the custom Unity `.bytes` loader. Do not rename or copy GLB files to `.bytes` paths. That would create misleading assets and likely runtime failures.

## What is safe to do next

1. Preserve the active repair-branch versions of the seven files above.
2. Keep the archived project as a reference source, not as an overwrite source.
3. Recover the actual Unity `.bytes` payloads from the original project/export, or deliberately implement and test a GLB import pipeline as a separate task.
4. Before increasing enemy health/counts or changing mission prefabs, inspect the actual Chapter01 scene and prefab references and run Unity EditMode/PlayMode tests.
5. Connect the HUD customization work to the real runtime FieldUI/FieldPad controls only after confirming the serialized UI hierarchy and event wiring.

## Validation status and limits

This is a repository-level static review only. It does not prove that the Unity project compiles or that the game runs correctly on an Android device. Unity Editor compilation, EditMode/PlayMode tests, NavMesh baking, IL2CPP build, touch-device QA, and performance profiling remain unverified.

## Files deliberately not changed

- No scenes or prefabs
- No mission/story data
- No production model payloads
- No active project assets copied from the nested archive
- No changes to `main`
