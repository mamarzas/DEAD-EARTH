# Combat foundation — integration and tuning

This branch contains a prototype combat layer. It is not yet a complete playable game and still requires Unity-side scene/prefab wiring and device validation.

## Runtime components

- `HealthComponent`: health, damage/heal events, death signal and normalized health value.
- `WeaponDefinition`: per-weapon damage, fire cadence, magazine, reload, hip/aim spread, sustained-fire bloom, recovery and recoil tuning.
- `WeaponController`: camera-origin hitscan, semi/automatic trigger behavior, ammo, reload, impact particles, optional tracer, muzzle/audio feedback and spring-return recoil.
- `EnemyCombatBrain`: finite-state patrol/suspicion/investigation/search/engagement lifecycle; gradual visual awareness; attenuated sound and damage clues; confidence-decaying last-known position; utility-selected cover/flank/advance/retreat; delayed patrol-group intel; bounded NavMesh recovery; telegraphed LOS-validated hitscan attacks.
- `MobileInputService`: touch fallback and UI-callable controls. UI and desktop held states are independent, preventing a released mouse/key from leaving a UI action stuck.

## Recommended baseline tuning

These are starting points, not universal balance values. Tune per weapon and test at the target frame rate.

| Weapon archetype | RPM | Damage | Magazine | Reload | Hip spread | Aim spread | Recoil |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Service rifle | 600 | 24 | 30 | 1.8 s | 2.2° | 0.45° | 0.8° |
| Compact SMG | 780 | 15 | 32 | 1.65 s | 3.0° | 0.8° | 0.55° |
| Heavy rifle | 420 | 34 | 20 | 2.15 s | 2.8° | 0.55° | 1.25° |

The controller adds a small spread bloom per shot and recovers it over time, so controlled bursts are more accurate than holding the trigger indefinitely. Recoil is only visible when a dedicated recoil pivot is assigned. Do not assign a camera transform that another camera script overwrites every frame; use a child pivot dedicated to weapon kick.

## Unity setup

1. Add `HealthComponent` to the player and each damageable enemy.
2. Create weapon assets from **Create → Dead Earth → Combat → Weapon Definition**.
3. Add `WeaponController` to the player and assign the weapon asset and gameplay camera.
4. For recoil, assign a dedicated `recoilPivot` transform. For visual feedback, assign muzzle particles, impact particle prefab, audio sources and an optional two-point LineRenderer. The tracer must have a material and be configured for a short lifetime.
5. Add `EnemyCombatBrain` and a baked NavMeshAgent to enemy prefabs. Assign patrol points, player target at runtime via `SetTarget`, muzzle and optional feedback components.
6. Bind mobile UI pointer down/up to `SetFire(true/false)`, `SetAim(true/false)` and `SetSprint(true/false)`. Bind reload to `PressReload`. Ensure UI controls send the release callback on pointer-up, pointer-exit and cancellation.
7. Ensure weapon and enemy raycast masks include valid world/player hit layers and exclude irrelevant layers. Set player layers in WeaponController's Owner Layers to prevent self-hits.
8. Because the touch fallback uses `UnityEngine.Input`, set **Active Input Handling** to **Input Manager (Old)** or **Both** in Player Settings unless the project replaces this service with the new Input System.

## Known limitations and validation gates

- No Unity Editor compile, Play Mode, automated test, Android build or physical-device profiling has been run in this environment.
- Recoil requires a dedicated assigned pivot; tracers and particles are optional and require correctly configured assets/materials.
- BLACKTIDE adds prototype tactical navigation and patrol-group radio intelligence, but it does not yet include dedicated cover-enter/peek animation, authored cover-slot components, suppressive fire, grenade tactics, weapon-role loadouts or per-archetype ScriptableObject tuning.
- No weapon switching UI, reload animation, hit reaction animation, armor, projectile simulation, inventory-ammo binding, save migration for combat state, or full scene/prefab wiring is included.
- Confirm that the player and enemy colliders are on the intended raycast layers; test line of sight, damage ownership, reload interruption and mobile pointer cancellation in Unity before merging.
- Profile on the target Android device. Particle instantiation currently uses short-lived runtime instances; replace with pooling if profiling shows allocation spikes.
