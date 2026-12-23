# Deep gameplay systems implementation

Branch: `feature/deep-survival-systems`

This implementation extends the existing inventory, health, weapon, interaction and save systems rather than creating parallel replacements.

## Delivered

### 1. Player survival simulation
- Added `SurvivalSystem` with hydration, nutrition, fatigue and stress, bounded to 0..100.
- Needs drain in game time; hydration and nutrition reaching zero apply gradual damage through the existing `HealthComponent`.
- Fatigue responds to actual CharacterController movement and recovers while stationary; sprinting accelerates fatigue.
- Fatigue feeds into weapon spread and reload penalties, while survival stress feeds the existing procedural body-physiology response.
- A bounded adaptive event director varies warning/recovery events and their intervals based on combined player need pressure.
- Survival state is saved periodically and immediately after consumable use.
- Save schema advanced from v5 to v6. Legacy saves migrate to a full, safe baseline; malformed numeric values are clamped.

### 2. Consumables and inventory UX
- Added runtime item definitions for food ration, bandage, painkillers and energy bar alongside existing medkit, water, battery and notes.
- Implemented use effects for water, food, medkit, bandage, painkillers and energy bar.
- Medical items use the existing health and anatomical injury recovery systems.
- Added a touch-friendly runtime inventory panel with live weight, stacks, survival state and direct item-use buttons. Desktop can toggle it with I.
- Added a primary-weapon cycling control that only lists unlocked primary weapons and uses the existing progression/save authority.
- Random survival warnings and radio intelligence are surfaced through the same HUD notice area.
- Story-choice medical kits retain their existing one-time campaign behavior.

### 3. Adaptive supply director
- Added deterministic cache manifests keyed by stable cache ID and campaign mission.
- Supply categories: medical, rations, ammunition, field utility and mixed.
- Drop quantity and mixed-manifest weighting respond to scarcity, current hydration/nutrition, reserve ammunition and whether the player carries a medkit.
- Ammunition is routed to the active `WeaponController`, not duplicated as inventory ammo.
- Cache opening is persistent through the existing world-action save contract.
- Full-manifest capacity preflight and atomic batch inventory transactions prevent partial transfers, item loss and most duplicate-on-reload edge cases.
- Added runtime prop factories for supply caches, generic persistent pickups and field radios.
- Integrated two stable-ID supply caches, one field radio and a two-cell battery pickup into every generated campaign mission. Their supply category and scarcity/generosity curve vary by chapter; collected cache and battery IDs persist across reloads.

### 4. Field radio
- Added an interactable, battery-powered field transceiver.
- Signal quality varies; transmissions can be degraded to static.
- Call signs and intelligence vary between patrol, medical, relay, survivor and enemy-comms reports.
- Radio use consumes the existing battery-cell inventory item and displays the transmission in the player HUD.

### 5. Weapon catalogue expansion
Added four `WeaponDefinition` assets in `Resources/Weapons`, automatically discovered by the existing `WeaponProgression` catalog:
- Viper SMG, unlocked after 02-03.
- Breach-12 shotgun, unlocked after 03-01.
- Sentinel AR, unlocked after 03-02.
- Longwatch precision rifle, unlocked after 04-01.

Each has an independent damage, fire-rate, range, magazine, reload, mass, spread and recoil profile and points to an existing imported weapon GLB. The existing progression system automatically unlocks and selects higher-tier primary weapons after mission completion.

### 6. Automated coverage added
- Deterministic cache manifest repeatability.
- Supply archetype item-family constraints.
- v5-to-v6 survival save migration.
- Clamping and preservation of v6 survival values.
- Atomic batch inventory mutation and one-shot change notification.
- New weapon catalogue asset availability and unlock gates.

## Integration notes and honest limits

- Player survival simulation and inventory UI are attached automatically during `FieldActor.Player` setup.
- Campaign bootstrap currently places caches and radio relative to authored objective anchors with ground raycasts. These offsets still need visual/navmesh validation in the Unity Editor for each authored mission layout.
- The radio currently provides procedural field intelligence, not a full frequency-tuning minigame or branching campaign radio dialogue replacement.
- The adaptive loot director is deterministic rule-based gameplay AI, not a neural model. It is explainable, reproducible and safe to save/load.
- Imported weapon models are referenced by their repository resource names. Final muzzle/hand alignment, model scale, animation and audio calibration still require Unity Editor visual QA.
- Unity Editor compilation, EditMode/PlayMode execution, Android build, frame-time profiling and device testing have not been run in this environment. The new tests are committed but not claimed as passing.
- This branch does not fabricate new character rigs, vehicle physics or enemy spawn placements. Those require authored scene/navmesh and asset validation, not just adding C# classes.

## Main integration points
- `Assets/Scripts/Characters/FieldActor.cs`
- `Assets/Scripts/Save/AdventureSaveSystem.cs`
- `Assets/Scripts/Story/CampaignDirector.cs`
- `Assets/Scripts/Interaction/RuntimeLootFactory.cs`
- `Assets/Scripts/Survival/*`
- `Assets/Resources/Weapons/*`
- `Assets/Tests/EditMode/AdaptiveLootDirectorTests.cs`
- `Assets/Tests/EditMode/SurvivalSaveMigrationTests.cs`
