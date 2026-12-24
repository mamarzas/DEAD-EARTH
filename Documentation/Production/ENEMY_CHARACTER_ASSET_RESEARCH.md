# Enemy Character Asset Research — Chapter 01 and Campaign

**Research date:** 2026-12-20  
**Target:** Unity 6000.7.1f1, Android, URP, offline single-player  
**Scope:** 50 authored Chapter 01 enemy appearances, 20 BLACKTIDE role archetypes and shared humanoid asset families; preserve the canonical Ajax protagonist.  
**Status:** source research and integration plan only. No third-party model is approved or imported by this document.

## Executive recommendation

Do not build the roster from 20 unrelated character meshes. Use one or a small number of compatible humanoid base rigs, then create distinct enemy appearances with modular clothing, armor, headgear, radios, packs, materials and silhouettes. Keep the same skeleton and animation contract wherever possible. This reduces animation work, import complexity, draw calls and memory pressure on Android.

The current Chapter 01 design is a grounded coastal-collapse survival game. Its named hostile faction is BLACKTIDE, with Scout, Rifleman and Lookout roles. Therefore the primary character source should be realistic tactical humans, not brightly stylized monsters. Infected/zombie models should be a separate enemy family and should not be mixed into BLACKTIDE patrols without an approved art-direction change.

## What is already in DEAD-EARTH

- The canonical Unity project is at the repository root.
- Chapter 01 now contains 50 authored BLACKTIDE appearances across three playable missions (17 / 17 / 16), with 50 matching bilingual runtime profiles in `Assets/Resources/EnemyProfiles/Chapter01.json`.
- Runtime geometry still resolves through only two model families, `Sentry` and `Warden`. The new role/archetype and profile data do not create new meshes or visual variants by themselves.
- `Assets/Prefabs/Enemies/Sentry.prefab` and `Warden.prefab` are thin actor prefabs; `FieldActor` loads a model by name and attaches the existing AR4/K9 weapon visuals.
- The production roster now defines 20 BLACKTIDE roles: Scout, Rifleman, Lookout, Patrol Lead, Heavy Guard, Flanker, Field Medic, Radio Technician, Rain Patrol, Night Patrol, Veteran, Breacher, Signal Interceptor, Breach Specialist, Tracker, Detention Warden, Communications Officer, Dock Enforcer, Purge Liaison and Evidence Custodian.
- A BLACKTIDE Scout GLB candidate already exists in the provenance documentation, but it is explicitly **unapproved**. Its rig, skin weights, UVs, PBR maps, scale and deformation have not been inspected. Do not silently promote it to production.
- The current model loader, `Assets/Scripts/World/FieldModels.cs`, reads a narrow custom GLB-derived `.bytes` format. It does not implement a general glTF skin/weight/UV/PBR import pipeline. `FieldActor.cs` uses Unity's legacy `Animation` component and expects specific clip names plus a specific weapon-mount hierarchy. A normal rigged GLB/FBX cannot simply be copied into `Resources/Models` and expected to work.

## Candidate sources

### A. Primary match for BLACKTIDE: Soldier-AAA-Pack.vol2

Source: https://assetstore.unity.com/packages/3d/characters/soldier-aaa-pack-vol2-326560

The listing advertises 14 ready-to-use soldier prefabs, 150+ modular gear parts, 18 camouflage styles, three heads, a Unity Humanoid/Mecanim skeleton, PBR maps, an atlas system, and URP/HDRP material converters. The listed price at research time is USD 119.99 and the package size is 4.1 GB. The listing reports compatibility through Unity 6000.4.3f1; this project is pinned to 6000.7.1f1, so compatibility must be verified by an actual import rather than assumed.

**Why it is the strongest visual fit:** it is a tactical human character kit with enough modularity to create 20 distinct BLACKTIDE looks without maintaining 20 unrelated skeletons.

**Limitations / legal handling:**
- It is paid and governed by the Standard Unity Asset Store EULA.
- Do not commit the purchased source package or its raw model/texture files into this public repository.
- Keep the pack in the authorized Unity Asset Store account/project checkout; commit only our own integration code, prefab references that can resolve locally, and permitted provenance notes.
- Review and remove/replace real-world flags, country patches, manufacturer marks and readable third-party insignia to match the fictional BLACKTIDE identity.

**Proposed use:** start with the available prefabs, then derive controlled variants by swapping modular gear and material presets. The roster is 20 role archetypes, not a requirement for 20 unrelated meshes. Use the same Humanoid skeleton and shared animation set wherever compatible. The 50 chapter presences are distributed 17/17/16 and are not intended to run 50 full AI brains simultaneously.

### B. Existing project candidate: BLACKTIDE Scout

Source record: `Documentation/Production/ASSET_BATCH_001_BLACKTIDE_SCOUT.md`

The project already has a Creative Claw / Hyper3D rigged GLB candidate with a matching coastal-tactical concept. This is the best first model to inspect because its visual brief was written specifically for DEAD-EARTH. It is not accepted yet. First verify:
1. Humanoid skeleton mapping and skin weights.
2. Scale, forward axis, pivot and neutral pose.
3. Shoulder, elbow, hip, knee and wrist deformation.
4. UV seams and independent Base Color / Normal / Metallic / Roughness maps.
5. Mobile draw calls, texture memory and LODs.
6. Rifle grip and attachment points.

If this candidate passes, derive Scout / Rifleman / Lookout equipment variants from it instead of discarding it for a visually unrelated pack.

### C. Free optional infected roster: Polyy.AI — 3D Zombies Pack

Source: https://polyyai.itch.io/3d-zombies-pack

The pack lists 16 rigged GLB zombies, each with a 52-bone Mixamo-named humanoid rig and five clips: Idle, Shamble, Drag, Reach and Attack. Listed meshes range from 7.3k to 19.8k triangles (about 11k average), with embedded 1024 px PBR textures. It is CC0 1.0, free/name-your-price, and commercially usable. The pack was updated on 2026-12-20 and declares AI-assisted creation.

The 16 listed characters are: Cop, Overalls, Rotten Suit, Ragged, Bloater, Yellow Hoodie, Green Sweater, Brute, Bathrobe, Office Clerk, Runner, Grocer, Chef, Red Dress, Butcher and Red Hoodie.

**Use case:** a distinct infected faction / later campaign wave. Do not use these as BLACKTIDE soldiers. Before acceptance, visually inspect all 16 models, verify the embedded textures and animation clips, test Unity import and profile the highest-poly variants on Android. Because these are standard GLB assets, import them with a real glTF importer or convert them through Blender; do not route them through the current `.bytes` reader.

### D. Free low-poly supporting packs — prototype only

- Quaternius Zombie Apocalypse Kit: https://quaternius.com/packs/zombieapocalypsekit.html  
  60 total assets, four playable characters, four enemies, 20 animations per playable character, plus dogs, vehicles and environment assets. CC0, with FBX/OBJ/Blend/glTF formats. Useful for greyboxing, test scenes and low-poly variants, but its stylized look should not be mixed into the grounded BLACKTIDE art direction without a deliberate style decision.
- Quaternius Ultimate Modular Men: https://quaternius.com/packs/ultimatemodularcharacters.html  
  11 modular characters and 24 animations, CC0. Useful for background survivors or prototype NPCs; not the preferred final tactical enemy set.
- Shooter Asset Library: https://github.com/Touhid-HZ/shooter-asset-library  
  A searchable catalogue of 3,309 CC0 GLB assets sourced from Kenney and Quaternius, including environment props. Helpful for greyboxing and map dressing; most of its character/environment style is low-poly, so it is not a substitute for the final realistic enemy set.

## Recommended 20-role BLACKTIDE archetype roster

These are 20 recognizable operational/visual archetypes, not 20 unrelated body meshes. Use three to five compatible humanoid base rigs where possible, then modularize head, hair, outerwear, vest, pouches, radio, pack, boots, materials and condition layers. Distinguish silhouettes and behavior at mobile camera distance; color-only duplicates do not count as a distinct archetype.

| ID | Archetype | Visual distinction | Gameplay / narrative identity |
|---|---|---|---|
| BT-01 | Scout | Light carrier, compact pack, shoulder radio | Observes, verifies evidence and reports before escalating |
| BT-02 | Rifleman | Standard carrier and balanced pouches | Baseline line soldier with disciplined routine |
| BT-03 | Lookout | Weather shell and optic carrier | Holds a defined observation sector |
| BT-04 | Patrol Lead | Command radio and distinct field kit | Manages squad reports and orders |
| BT-05 | Heavy Guard | Reinforced vest and heavier pack silhouette | Anchors a fixed defensive point; slower reposition |
| BT-06 | Flanker | Lightweight vest and asymmetric profile | Uses lateral routes only when evidence supports movement |
| BT-07 | Field Medic | Medical pouch, bandage roll and marked kit | Prioritizes casualties and medical resources |
| BT-08 | Radio Technician | Antenna, cable pouch and service tools | Maintains relay hardware and notices signal faults |
| BT-09 | Rain Patrol | Hood, rain shell and wet-weather layers | Works in rain and on slippery ground |
| BT-10 | Night Patrol | Low-profile headgear and dark outer layer | Low-light watch with fair perception limits |
| BT-11 | Veteran | Repaired straps, worn carrier and distinctive helmet | More patient, evidence-led and experienced |
| BT-12 | Breacher | Compact loadout and reinforced shoulder silhouette | Inspects access points and structural hazards |
| BT-13 | Signal Interceptor | Radio headset and recording pouch | Preserves original warnings and detects edited transmissions |
| BT-14 | Breach Specialist | Rescue-entry tools and structural inspection kit | Opens damaged access without destroying occupied spaces |
| BT-15 | Tracker | Field notebook, terrain tools and compact pack | Reads environmental evidence and trail changes |
| BT-16 | Detention Warden | Ledger pouch and holding-area equipment | Maintains transfer records and holding-corridor routine |
| BT-17 | Communications Officer | Mobile radio and repeater kit | Tracks signal origin, timing and report provenance |
| BT-18 | Dock Enforcer | Mooring tools and waterproof utility layers | Controls quay, gates and transfer equipment |
| BT-19 | Purge Liaison | Boundary meter, waterproof clipboard and pressure gauge | Compares containment readings and signed purge records |
| BT-20 | Evidence Custodian | Document tube, carbon-copy wallet and evidence tags | Preserves transfer manifests and chain-of-custody records |

The 50 runtime profiles are individual people assigned to these archetypes. The 20 archetypes must not be counted as 20 production-ready models until each source mesh, rig, skin weights, UV/PBR maps, animation compatibility, LOD and prefab path has passed acceptance.

## Integration plan and mandatory gates

1. **Inspect before purchase/import.** Review the existing BLACKTIDE Scout candidate first. If it passes, keep it as the art reference for all derived variants. If it fails, choose the paid modular soldier pack only after budget approval.
2. **Choose one skeleton contract.** Prefer Unity Humanoid / Mecanim. Keep one shared skeleton across the BLACKTIDE roster and retarget common clips. Infected GLBs can use their Mixamo-named skeleton as a separate family.
3. **Fix the runtime import path.** Do not add arbitrary rigged GLBs to `Resources/Models/*.bytes`. Set up a supported Unity FBX/glTF import route and create explicit enemy prefabs with `Animator`, materials, colliders, NavMeshAgent, weapon mounts and `EnemyCombatBrain`.
4. **Replace or bridge legacy animation.** `FieldActor.cs` currently uses legacy `Animation` and specific string clip names. Add a tested Animator-based character adapter or a controlled compatibility bridge; do not silently assume Mecanim clips will work with the old component.
5. **Preserve gameplay mounting.** Standardize `Hips/Spine/Arms/Mount` or replace it with an explicit serialized weapon socket. Confirm rifle attachment, hand grip, muzzle origin, hit reactions, reload and death transitions.
6. **Create LOD and material tiers.** Target the existing art-bible budgets: approximately 12k–20k triangles at LOD0, 6k–10k at LOD1 and 2k–4k at LOD2 for standard rigged enemies. Use shared atlases, mipmaps, Android texture compression, GPU-friendly material counts and pooled effects.
7. **Wire roles to data.** Give each variant a stable ID and a ScriptableObject/data profile for health, damage, perception, movement, accuracy, cover preference, animation set and chapter unlock. Keep difficulty progression independent from the mesh.
8. **Run actual validation.** Import in the pinned Unity Editor, compile, validate Humanoid mapping and clips, test every role in Chapter01, then profile draw calls, memory, CPU/GPU time and thermal behaviour on Android. Repository CI alone is not proof of model correctness.

## Map and environment note

The Shooter Asset Library and Quaternius packs can supply prototype barricades, containers, vehicles, nature and clutter. Use them as individually licensed props, not as copied levels from commercial games. Chapter 01 already has authored world data; the next map-quality step should be to improve original landmarks, cover placement, sightlines and NavMesh routes while keeping the existing coastal-collapse art direction. Do not replace the authored map with an unrelated asset-library scene.

## Decision

**Recommended order:** (1) inspect the existing BLACKTIDE Scout candidate; (2) if it fails, compare a licensed modular humanoid pack against the shared-rig contract before any purchase; (3) use the CC0 zombie pack only for a separate infected family; (4) reserve Quaternius and the GitHub shooter library for prototypes, background NPCs and map dressing.

No model is production-approved by this research file. This report does not claim that assets have been downloaded, imported, wired into prefabs, or tested in Unity/Android.


## Current Chapter 01 implementation status

- 50 stable enemy spawn IDs and 50 profile records are authored across Landing.json and MissionLayouts.json.
- The operational distribution is 6 Coastal Observation, 7 Forest Trackers, 6 Deep Recon, 8 Perimeter Security, 9 Blacksite Garrison, 7 Rapid Response and 7 River Interdiction. Coastal Observation is split into two tactical squads.
- The 20 BLACKTIDE archetypes live in Expansion20.json alongside 7 survivors and 7 infected definitions.
- Current runtime model families remain Sentry and Warden. New archetype prefabs, distinct meshes, rigs, UV/PBR maps, animation clips and Android memory acceptance are pending.
- Do not copy a rigged GLB/FBX into Resources/Models and assume the legacy custom .bytes reader can load it.
- Unity Editor, Play Mode, NavMesh and Android validation remain deferred to the final integration stage.
