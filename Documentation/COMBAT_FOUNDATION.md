# Combat foundation

This branch introduces a first playable combat layer for the offline third-person project.

## Runtime components

- `HealthComponent`: health, damage/heal events, death signal and normalized health value.
- `WeaponDefinition`: data-driven weapon tuning through ScriptableObject assets.
- `WeaponController`: camera-origin hitscan, spread, semi/automatic trigger behavior, magazine/reserve ammo and timed reload.
- `EnemyCombatBrain`: NavMesh patrol, field-of-view/line-of-sight acquisition, investigate-last-known-position and short-range attack.
- `MobileInputService`: UI-callable fire, aim and reload controls; desktop mouse/keyboard fallback.

## Unity setup

1. Add `HealthComponent` to the player and each damageable enemy.
2. Create weapon assets from **Create → Dead Earth → Combat → Weapon Definition**.
3. Add `WeaponController` to the player, assign the weapon asset and gameplay camera. Optionally assign muzzle, VFX and audio.
4. Add `EnemyCombatBrain` and a baked NavMeshAgent to enemy prefabs. Assign patrol points and the player target at runtime with `SetTarget`.
5. Add UI EventTrigger/PointerDown/PointerUp bindings to `MobileInputService.SetFire`, `SetAim`; bind reload button click to `PressReload`.
6. Ensure the weapon hit mask excludes irrelevant layers and the player hierarchy is assigned in Owner Layers if needed.

## Known integration work

This is a code foundation, not a fully wired game. No Unity Editor compile, play-mode test, Android build, animation controller, cover system, squad tactics, projectile weapons, weapon switching UI, armor, inventory-ammo binding, save migration for combat state, or balancing pass has been run in this environment. Build and test in the target Unity 6 LTS project before merging.
