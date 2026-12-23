# DEAD-EARTH — Gameplay assets and survival-loop audit

**Audit date:** 2026-12-23  
**Baseline:** repository-root Unity project on `main`  
**Scope:** player-facing equipment, weapons, loot, inventory, radio/comms, vehicles and survival resources.

## Executive finding

The repository has a substantial gameplay foundation, but the available source does **not** prove that the game has a complete survival-equipment loop. Some systems and assets exist; several are only data, models, audio, or isolated runtime hooks. Do not treat an imported asset as a usable in-game item.

## Verified present in the canonical root

| Category | Evidence | Status |
|---|---|---|
| Player weapons | `Assets/Resources/Weapons/AR4.asset`, `K9.asset`; weapon controller, ammo, reload, recoil, hit events and progression code | Implemented in source/data; visual/audio/device calibration unverified |
| Extra weapon models | Imported assault rifles, pistol, revolver, shotgun, sawn-off shotgun, sniper rifle and SMG under `Assets/Resources/Models/Imported/Weapons/` | Models are present; not proof of configured weapon definitions, unlocks, balancing or player access |
| Medical kit | `field-medkit` inventory registration, a runtime-built field-kit pickup, medkit use path and a story-choice medical path | Partial vertical slice; player-facing inventory UX and full loop need acceptance testing |
| Inventory | `InventoryService`, stack/capacity/weight support, persistence arrays and restore path | Core service exists; complete inventory presentation/economy is not verified |
| Other inventory IDs | Player registers `water-ration`, `battery-cell`, `field-notes` | Registered item types only; this does not prove pickup placements, use effects or a complete survival loop |
| Radio/comms | `CampaignRadioBeat`, campaign radio event, `Radio.ogg`, radio model payload and campaign comms data | Narrative radio trigger/audio hooks exist; a usable player-held radio, tuning/scanning UI and radio interaction loop are not established |
| World vehicles | Ambulance and delivery vehicle GLBs in the CC0 shooter library | Art assets exist; drivable/interactive vehicle gameplay is not established |
| Enemy roster | Two runtime model families, Sentry and Warden, with ten Chapter 01 spawn entries | Not a broad distinct enemy roster |

## Gaps to close before calling the game a complete survival experience

1. **Inventory presentation:** a visible inventory/quick-slot screen, item descriptions, quantities, capacity/weight feedback, full-inventory feedback and touch-friendly interaction.
2. **Consumables:** explicit use rules and feedback for medkits, water and batteries. Water should affect a defined hydration/status mechanic only if that mechanic is intentionally part of the design. Batteries need a real supported device/tool to power.
3. **Ammunition pickups:** world pickups tied to the equipped weapon/ammo family, with reserve caps, clear pickup feedback and save/load coverage. Do not create ammo as generic inventory unless the weapon system is deliberately migrated to that model.
4. **Loot content:** stable-ID placements for medical supplies, ammo, water, batteries, notes/evidence and mission-specific keys/tools, with deterministic respawn/collection behavior.
5. **Radio as equipment:** decide whether the radio is merely a narrative presentation device or a player-operated tool. If it is equipment, implement an actual radio UI/interaction, channel/state behavior, power constraints if desired, and readable subtitle/audio fallback. Existing one-shot campaign radio beats alone are not this feature.
6. **Weapon breadth:** author definitions, progression/unlock rules, ammo/reload tuning, visual calibration and usable acquisition paths for any additional imported gun models. Models alone are not weapons.
7. **Vehicle gameplay:** only add driving if it supports a campaign route or meaningful survival choice; otherwise keep the vehicles as static environmental storytelling.
8. **World-use tools:** flashlight, batteries, map/compass, lock/key tools, repair tools and crafting materials should be added only when a mission or survival mechanic consumes them. Avoid collecting meaningless inventory clutter.
9. **QA:** Unity import/compile, EditMode/PlayMode tests, full Chapter 01 playthrough, save/load, Android build and physical-device profiling remain required. Static source inspection cannot verify these.

## Implementation boundary

This audit intentionally does not invent a second inventory, weapon-ammo or campaign progression system. The project already has authoritative services and stable save identifiers. The next safe code slice should connect the existing inventory to a player-facing mobile inventory/quick-slot UI and then add one end-to-end consumable (pickup → display → use → effect → save/load) with regression tests. After that, add ammo pickups through `WeaponController.AddReserveAmmo` rather than duplicating ammunition state in inventory.

## Verification note

This is a repository source/data audit, not a Unity Editor run. The project documentation records that Unity compilation, PlayMode execution, Android packaging and physical-device QA have not been verified. No claim of full playability or release readiness is made here.
