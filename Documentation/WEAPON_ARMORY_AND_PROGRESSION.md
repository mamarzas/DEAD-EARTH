# Weapon armory and campaign progression

The main-menu armory reads its catalogue directly from `Assets/Resources/Weapons`.
It does not contain a hard-coded list of weapon names. A new `WeaponDefinition`
asset appears in the catalogue after it is added to that Resources folder.

## Current Chapter 01 setup

- `K9` is the starting sidearm. It is issued from the first weapon cache.
- `AR4` is a primary rifle with progression tier 1.
- Completing every objective in mission `01-01` unlocks the AR-4.
- The AR-4 is equipped automatically when the player advances into the next mission.
- Existing saves from schema 1 or 2 retain the rifle they were previously issued; they
  are not unexpectedly relocked by this update.

## Adding a campaign weapon

1. Create a `WeaponDefinition` asset using **Create → Dead Earth → Combat → Weapon Definition**.
2. Save it under `Assets/Resources/Weapons/<ID>.asset`. Set `weaponId` to a stable,
   unique identifier such as `M7` or `VX12`.
3. Set `displayName`, `displayNameFa`, and both descriptions. Set `slot` to
   **Primary** for rifles, SMGs, shotguns and sniper rifles. The current playable
   loadout keeps the K9 in the sidearm slot.
4. Set `progressionTier` to an integer greater than the previous primary reward.
   A higher-tier primary reward is selected and equipped automatically when unlocked.
   Same-tier alternatives are added to the armory for the player to choose.
5. Set `unlockAfterMissionId` to the stable mission ID from
   `CampaignContent.Missions`, for example `02-03`. Leave it blank only for a
   weapon intended to be available from the beginning of a new campaign.
6. Add the matching converted model payload as
   `Assets/Resources/Models/<ID>.bytes` with its Unity `.meta` file. The runtime
   model loader uses the weapon ID as its model lookup key. When no converted model
   is present, it displays a safe procedural stand-in rather than crashing.
7. Give the weapon balanced damage, fire rate, range, magazine, reload, recoil,
   spread and noise values. Weapon balance is independent of the menu unlock gate.

The unlock service scans all weapon definitions in the Resources catalogue. When a
mission is completed, every weapon assigned to that mission ID is unlocked together.
The unlock IDs and selected primary weapon are saved locally and survive app restarts.
The armory catalogue is scrollable, so adding later-game weapons does not push them
off-screen on landscape mobile devices.

## Menu design decisions

The lobby is intentionally offline-first: the main action is Resume/Deploy, with the
campaign dossier, armory, squad files, echo archive, settings and credits kept one tap
away. The active operation and next weapon reward are visible without entering a
submenu. Existing Red Bay key art, the Dead Earth wordmark and Ajax dossier art are
reused rather than introducing unrelated third-party imagery. Icons are drawn as
lightweight vector UI graphics to remain sharp at different resolutions.
