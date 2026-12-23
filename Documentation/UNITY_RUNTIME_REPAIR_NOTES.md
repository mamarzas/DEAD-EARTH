# Unity Runtime Repair Notes

**Updated:** 2026-12-20  
**Target:** canonical root Unity project

## Repairs in the active branch

- Restored all 43 missing `Resources/Models/*.bytes` payloads from byte-identical GLB files emitted by the repository's existing exporter; retained the original Unity metadata/GUIDs.
- Removed the duplicate `GameSettingsData` declaration. `GameSettingsService` is now the sole versioned settings owner; `GameSettings` is a compatibility facade and migrates the original PlayerPrefs JSON.
- Fixed the duplicate `WeaponDefinition.NoiseRadius` property while preserving the existing serialized `noiseRadius` values.
- Repaired checkpoint destination selection and same-/cross-scene recovery through `GameFlowController`.
- Added mobile press-and-hold jump, variable jump height, separate air acceleration/deceleration, safe jump release and non-allocating ceiling-clearance checks that prevent standing through low obstacles.
- Added bounded enemy search points after lost contact and connected Story/Standard/Tactical difficulty to enemy perception, cadence, damage and health.
- Bound player weapon muzzle, tracer and recoil pivot at equip time; removed duplicate gunshot stimuli. Camera shake and haptics honor user settings.
- Replaced brittle target-array index checks in `QuietLanding` with stable objective IDs.
- Added visual prop sector streaming, bounded model-instance pooling and asynchronous NavMesh construction/activation before NavMesh agents spawn.
- Connected settings to audio volumes, aim sensitivity, joystick dead zone/scale, subtitle size, tutorial hints, reduced motion, camera shake, difficulty, vibration and UI scale.
- Added explicit SRP-Batcher-compatible URP shadow-caster and depth-only passes to the custom vertex-colour field shader.
- Added pressed-state feedback to touch controls and a safe fallback for missing optional cover art.
- Repaired repository validator and CI workflow; static validation checks GLB payload integrity in place, model references, mission IDs, runtime contracts and readiness prerequisites.

## Important implementation boundaries

- The restored `Assets/Resources/Models/*.bytes` payloads are self-contained canonical runtime inputs. Their structural integrity is checked directly; no web application or exporter mirror is required.
- Do not overwrite root code with either nested Unity project copy.
- Do not invent `.bytes` payloads or hand-write Unity-generated package lock/project settings.
- The 15-mission campaign catalog is not the same as 15 implemented playable missions. Only Chapter01 missions 01-01 through 01-03 are currently wired in the root Unity scenes.

## Validation status

GitHub Actions repository invariants and `git diff --check` pass. Unity EditMode/PlayMode tests and Android build remain skipped because `Packages/packages-lock.json`, `ProjectSettings/ProjectSettings.asset` and Unity license access are missing. No Editor compile, Android build, physical-device test or performance capture is claimed.

## Next native validation

1. Generate and commit the missing package lock and project settings from Unity 6000.7.1f1.
2. Run clean import/compile, then EditMode and PlayMode tests.
3. Inspect GLB rendering, skeleton/animation clips, muzzle/tracer placement, collision, NavMesh triangulation, sector transitions and checkpoint recovery in the Editor.
4. Build Android ARM64 IL2CPP and test touch, safe areas, lifecycle, saves, audio, frame time, memory and thermals on physical devices.
