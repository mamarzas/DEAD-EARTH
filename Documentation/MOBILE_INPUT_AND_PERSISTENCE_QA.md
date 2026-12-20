# Mobile Input, Echo Trace and Save QA

This checklist is an integration gate for the Unity 6 vertical slice. It is not evidence that these tests have already passed.

## Scene wiring

### Input service
- Add exactly one `MobileInputService` to the persistent bootstrap object.
- Keep the service enabled while gameplay is active.
- Bind UI pointer-down/up/cancel to `SetFire(bool)`, `SetAim(bool)`, and `SetSprint(bool)`.
- Bind virtual-stick drag to `SetMove(Vector2)` and release/cancel to `ReleaseMoveControl()`.
- Bind right-side look drag to `AddLookDelta(Vector2)` and release/cancel to `ReleaseLookControl()`.
- Bind tap actions to `PressInteract()`, `PressJump()`, and `PressReload()`.
- If using the legacy touch fallback, set Active Input Handling to Input Manager (Old) or Both. If using the UI-driven path, verify all UI events are wired and do not rely on the fallback.
- Verify there is no second input service in additive scenes.

### Weapon
- Assign the active aim camera, muzzle transform and a recoil pivot that is not overwritten by the camera follow script.
- Assign owner layers so player colliders are excluded from hitscan queries.
- Configure hit masks to include only intended world and damageable layers.
- Assign impact prefab, tracer, muzzle flash and audio only when their assets are ready.
- Pool impact effects before high-volume combat profiling if Instantiate/Destroy produces measurable spikes.

### Echo Trace
- Create one `EchoTraceDefinition` asset per trace with a globally unique, stable trace ID.
- Assign localized title/transcript keys and the authored audio fragment.
- Assign an AudioSource to the interactable.
- Subscribe to `Revealed` to open the waveform/transcript experience and present the first-discovery vs replay state.
- Persist player choice separately from discovery; discovering a trace must not silently imply a story choice.

### Save
- Keep one persistent `AdventureSaveSystem` instance.
- Call `CapturePlayer` at checkpoint/save boundaries and verify the scene name is in Build Settings.
- Do not use scene-load success alone as proof that player position, quest progress or inventory are persisted; those systems still require explicit save-data wiring.

## Required verification matrix

| Area | Test | Expected result |
|---|---|---|
| Input lifecycle | Disable and re-enable the input service while a UI pointer is held | No stuck movement/look ownership or held fire/aim/sprint state |
| Focus/pause ordering | Pause app, regain focus while still paused, then resume; repeat with reverse callback order | Input remains suspended until both focus is regained and pause is cleared |
| Left-handed fallback | Toggle left-handed mode with UI-driven controls disabled; touch both sides | Movement and look ownership mirror with the HUD; no invisible right-handed zone remains |
| Touch movement | Move, release, cancel and re-touch the left zone | Movement returns to zero and the next touch is accepted |
| Touch look | Drag, cancel, then drag again on the right zone | Camera input resumes without stale finger ownership |
| Multi-touch | Use eight distinct pointers for move, jump, camera-look, sprint, interact, crouch, fire and aim | All eight HUD actions remain independently owned; releasing jump does not release fire/aim, and releasing fire does not release aim |
| Weapon touch | Hold fire and aim while a separate pointer holds jump | PlayMode verifies the weapon controller fires while jump is held and that releasing jump does not release fire; physical Android touch behavior still requires device QA |
| World loot | Look at a ground pickup and interact, then reload the scene | Focus ring/marker pulses; pickup enters inventory once and its stable ID prevents respawn |
| UI actions | Pointer exits a button or OS interrupts touch | Held action is released by pointer-up/cancel handling |
| Weapon ammo | Add a very large reserve amount | Reserve remains bounded and never wraps negative |
| Echo Trace | Discover, force-close app, relaunch and inspect prompt | Discovery remains saved and prompt changes to replay |
| Echo Trace replay | Replay an already discovered trace | Audio and transcript reopen without duplicating discovery |
| Save recovery | Corrupt primary save while backup is valid | Backup is loaded and warning is logged |
| Save lifecycle | Pause app and resume; quit and relaunch | Latest committed save is restored |
| Android layout | Test narrow/tall and standard aspect ratios | No HUD/control overlap or clipped touch targets |
| Localization | Switch Persian and English | Persian shaping/RTL order is correct; English fallback remains readable |

## Performance and release gates
- Run on a physical mid-range Android device, not only in Editor.
- Capture CPU/GPU frame time, GC allocations, memory, load time and thermal behavior.
- Target sustained 30fps as the minimum vertical-slice gate; 60fps is an optimization goal only after measurement.
- Verify touch latency, control reach and readability at the device's actual resolution and safe areas.
- Record device model, OS, build identifier, test duration and measured results in the release report.

## Current implementation notes
- UI input ownership is cleared in `OnDisable` to avoid stale ownership after lifecycle interruption.
- Focus loss and app pause are tracked independently; regaining focus alone must not resume input while the app remains paused.
- Legacy fallback touch zones mirror movement/look ownership when the saved left-handed layout setting is enabled.
- The PlayMode pointer regression test simulates eight independent HUD pointers: movement, jump, look, sprint, interact, crouch, fire and aim. A separate Chapter 01 integration test checks that WeaponController fires while jump is held and that releasing jump leaves fire held. These are automated source-level regressions, not physical-device proof.
- World loot uses stable pickup IDs, inventory stack limits and save-backed collection state; the Chapter 01 field kit is generated as a low-poly runtime prop.
- Directly ray-selected interactables take priority over a nearby story objective and display a pulsing ground ring/marker.
- Settings quality preset is only reapplied when the preset changes, not for every slider update.
- Reserve-ammo addition is clamped without integer overflow.
- A first-time Echo Trace discovery is saved immediately.
- These source changes still require Unity compilation, Play Mode testing and physical-device validation.
