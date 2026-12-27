# Main-branch reliability repair — 2026-12-27

## Scope and implementation status

This repair was applied directly to `main`. It targets interconnected runtime and production-tool paths where a local defect could corrupt state across scene transitions, lose campaign progress, poison UI transforms, or remove authored build content.

The work is **source implemented** and has passed repository/Python contracts plus Roslyn syntax parsing. It is not marked Unity-verified or device-verified: the existing CI gate skips Unity EditMode/PlayMode execution and Android packaging when the Unity license is unavailable.

## Runtime and campaign state

### Scene-local progress and checkpoint ownership

- Player resume snapshots and objective checkpoints are now tagged with the actually loaded campaign scene instead of the legacy hard-coded `Chapter01` label.
- Mission transitions are compared against `SceneManager.GetActiveScene()`, not stale save metadata.
- Every mission boundary invalidates scene-local player/checkpoint transforms, even when two missions share a fallback scene.
- Continue resolves the canonical scene from the persisted mission ID. It migrates the known legacy `Chapter01` stamp only for non-opening missions and only when their canonical scene is available.
- Checkpoint restart uses the checkpoint's scene when valid; otherwise it prefers the currently loaded campaign scene and refuses to transfer coordinates into an unrelated fallback scene.
- If an authored next scene is unavailable, the fallback is derived from the new campaign mission mapping rather than forcing the campaign back to mission 01-01.
- At player spawn, the resume transform and checkpoint transform are validated independently; a valid local resume can no longer leave a stale foreign checkpoint armed for the next death.
- A death commits the actual respawn destination before the death delay. When the checkpoint is valid, the save records its scene/position and full-health recovery state; cross-scene respawn waits for the destination scene to finish loading before the old player controller can write another snapshot.
- Cross-scene respawn and application pause/quit snapshots include current health and magazine/reserve ammunition.

### Persistence policy

- Routine save bursts are coalesced with a realtime debounce, so a paused game does not prevent the save timer from firing.
- `JsonUtility` serialization and sanitization remain on Unity's main thread. The resulting immutable UTF-8 snapshot is written sequentially by a static filesystem-only background writer. The save path is captured on the Unity main thread; neither the writer nor its rollback helper queries Unity paths or objects.
- Writes use a temporary file, flush the file data, and retain a backup/rollback path. Platform-specific replacement failures fall back to a rollback copy.
- Pause, application quit, object destruction, load and save deletion flush/wait for outstanding work before proceeding.
- `SaveImmediate` / `SaveCurrentImmediate` provide durable commit points for campaign transitions, choices, objectives, evidence, checkpoint changes, inventory changes, world loot/actions and weapon selection.
- High-frequency dialogue/radio presentation bookkeeping and periodic world/survival updates remain debounced where immediate disk waits would add avoidable hitches.
- Inventory transfers use the existing `Inventory.Changed` owner to commit the inventory snapshot and related world IDs together; redundant second disk writes were removed from the loot/cache success paths.

### Input and perception data

- A single canonical `AcousticStimulusBus` rejects non-finite positions/radii and clamps the shared hearing budget to 150 metres. Typed source-origin metadata preserves the previous perception-versus-combat calibration. `PerceptionNoiseBus` and `CombatNoiseBus` now act only as compatibility adapters; enemy AI, actor stress and world consequences consume one canonical event.
- HUD position, scale and opacity restoration rejects NaN/Infinity. Profile application skips invalid entries rather than poisoning a RectTransform. The HUD editor reports whether a profile entry was actually accepted.
- Death/patrol persistence deduplicates stable patrol IDs instead of appending the same ID repeatedly.
- `FieldActor` now owns named event handlers and explicitly subscribes/unsubscribes on enable/disable/destroy, preventing old pooled actors from retaining callbacks. Legacy physical-inventory migration captures the resulting inventory before its durable save.
- `GameSettingsService` flushes dirty settings when disabled, uses a realtime debounce while paused, and flushes compact JSON with a durable file write.
- `LandingIsland.Dispose()` is idempotent, unloads streamed sectors before disposing model pools, releases owned outpost/material/mesh resources, and defers NavMeshData destruction until an outstanding asynchronous bake completes.
- Enemy LOS queries now distinguish a saturated non-alloc raycast buffer from a clear ray; tactical cover/peek decisions fail closed on ambiguous visibility, and delayed squad intel cannot override an active direct visual engagement.
- Difficulty-driven maximum-health changes preserve the actor's current normalized health fraction.

### Legacy model payload reader

The custom `.bytes` loader remains a deliberately restricted GLB 2.0 subset reader, not a general glTF loader. It now validates the GLB header/chunk boundaries, buffer-view ranges, finite float values, node/mesh/child indices, one-root connectivity, hierarchy cycles, unindexed triangle position/color lengths, and animation node/sampler/key references before allocating runtime Unity objects. Translation, rotation and scale channels are handled explicitly. Hierarchy-only `Mount`/`Arms` and the established root-with-children convention remain supported. Resource disposal is idempotent and uses the appropriate Unity destruction path in Editor versus Play Mode.

The loader still does not become a general skinned-mesh glTF pipeline; it does not add JOINTS/WEIGHTS, skinning, bind poses or arbitrary accessor/component support.

## Editor and build safety

- Android preparation no longer overwrites `EditorBuildSettings.scenes` with a two-scene hard-coded subset. The build path validates and forwards the complete enabled scene list, and fails if any of the 15 canonical campaign scenes is absent or disabled.
- A shared Editor confirmation guard protects destructive Red Bay world/realism/hero/shore rebuild and install actions. `DEAD_EARTH_DISABLE_DESTRUCTIVE_EDITOR_OPERATIONS=1` blocks guarded operations; batch mode is fail-closed unless `DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS=1` is deliberately supplied.
- Scene-mutating Red Bay installers first offer to save currently modified scenes.
- The campaign scene builder preserves existing scene contents and unrelated Build Settings entries; it only creates missing canonical scenes and enables/registers the fifteen mission scenes after a confirmation listing affected paths.
- Central confirmation also covers Android project/player setting mutation, the Chapter 02 blockout, selected-mesh realism baking, additive prop generation, Ajax rig candidate import, Zombie Walk package import, physiological/SFX installs, character prefab generation, asset batch creation and the Chapter 01 source-model prefab/scene pipeline.
- `DeadEarth.Editor.asmdef` now groups the Editor scripts into an Editor-only assembly referencing the runtime and URP assemblies. This is source-configured, not yet semantically compiled by Unity.

## Automated regression coverage

The latest successful main-branch run at the time of this update is commit `6b12c1464bd13da6cdbe7161253043c65ab499fb` (GitHub Actions run 52047145115):

| Gate | Result |
|---|---:|
| `scripts/tests` | 190 passed |
| `Tools/tests` route-graph suite | 6 passed |
| `Tools/CausalWorldMemory` reference suite | 13 passed |
| Roslyn syntax gate | 157 C# files parsed |
| Repository structure/readiness validators | Passed |

The CI workflow reports repository/static validation as successful. The Unity Editor-gated job was skipped, not passed. The added PlayMode/EditMode tests are present in source but have not been executed in this run.

## Outstanding verification boundary

The following remain unverified and must not be interpreted as release approval:

1. Unity semantic compilation and EditMode/PlayMode execution under the pinned Unity Editor.
2. Android IL2CPP build, GPU/CPU/memory profiling, thermal testing and physical-device input/audio QA.
3. Runtime visual/animation QA of every canonical `.bytes` model after the stricter loader checks.
4. Save crash-injection testing on Android filesystems, including interruption during temp write and rollback.
5. The larger architectural work: decomposing `EnemyCombatBrain` and `QuietLanding` with behavior-preserving regression evidence, and adding a Unity-executed sector-streaming stress test.
6. Complete Git LFS history migration. `.gitattributes` and LFS-aware CI checkout are in place for future binary model changes, but existing large Git blobs have not been rewritten into LFS pointers.

The Unity test/build gate currently skips because the repository workflow has no active `UNITY_LICENSE` secret in this environment. `Packages/packages-lock.json` and Unity-generated `ProjectSettings/ProjectSettings.asset` are also absent; they must be generated/resolved by the pinned Unity Editor rather than guessed or hand-authored.

## Source of truth

For ongoing work, treat the main-branch source, authored scene/build settings, current validators and fresh CI runs as implementation evidence. A passing static gate is not proof of Unity runtime correctness or device performance.
