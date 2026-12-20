# Enemy Character Asset Research — Chapter 01 and Campaign

**Research date:** 2026-12-20  
**Target:** Unity 6000.7.1f1, Android, URP, offline single-player  
**Scope:** approximately 20 recognizable enemy variants; preserve the canonical Ajax protagonist.  
**Status:** source research and integration plan only. No third-party model is approved or imported by this document.

## Executive recommendation

Do not build the roster from 20 unrelated character meshes. Use one or a small number of compatible humanoid base rigs, then create distinct enemy appearances with modular clothing, armor, headgear, radios, packs, materials and silhouettes. Keep the same skeleton and animation contract wherever possible. This reduces animation work, import complexity, draw calls and memory pressure on Android.

The current Chapter 01 design is a grounded coastal-collapse survival game. Its named hostile faction is BLACKTIDE, with Scout, Rifleman and Lookout roles. Therefore the primary character source should be realistic tactical humans, not brightly stylized monsters. Infected/zombie models should be a separate enemy family and should not be mixed into BLACKTIDE patrols without an approved art-direction change.

## What is already in DEAD-EARTH

- The canonical Unity project is at the repository root.
- Chapter 01 currently contains 10 hostile spawn entries in `Assets/Resources/Landing.json`, using only `Sentry` and `Warden` model names.
- `Assets/Prefabs/Enemies/Sentry.prefab` and `Warden.prefab` are thin actor prefabs; `FieldActor` loads a model by name and attaches the existing AR4/K9 weapon visuals.
- The production art bible already defines BLACKTIDE Scout, Rifleman and Lookout as the desired first hostile roles.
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

**Proposed use:** start with the 14 prefabs, then derive six controlled variants by swapping modular gear and material presets. Use the same Humanoid skeleton and shared animation set.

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

## Recommended 20-variant BLACKTIDE roster

This is a proposed design roster, not a claim that 20 production-ready models are already present. Build it from a small number of compatible body rigs and modular equipment permutations. Distinguish variants at mobile camera distance through head/shoulder silhouette, armor profile, backpack/radio placement and restrained color/value differences.

| ID | Enemy variant | Visual distinction | Suggested gameplay identity |
|---|---|---|---|
| BT-01 | Scout | Light carrier, shoulder radio, compact pack | Fast patrol and early detection |
| BT-02 | Rifleman | Standard carrier and balanced pouches | Baseline ranged patrol |
| BT-03 | Lookout | Weather shell, optic carrier, antenna | Longer sightline; strong detection telegraph |
| BT-04 | Patrol Lead | Distinct helmet and command radio | Coordinates nearby patrols |
| BT-05 | Heavy Guard | Broader armor and heavier pack silhouette | High durability, slower reposition |
| BT-06 | Flanker | Lightweight vest and asymmetric shoulder profile | Uses side routes and repositions |
| BT-07 | Field Medic | Medical pouch and rescue marker | Supports or retreats toward allies |
| BT-08 | Radio Technician | Antenna, cable and utility pack | Investigates noise and calls reinforcements |
| BT-09 | Rain Patrol | Hood and weatherproof outer layer | Coastal / storm encounter variant |
| BT-10 | Night Patrol | Dark shell and low-profile headgear | Low-light encounter; detection stays fair |
| BT-11 | Veteran | Worn carrier, repaired straps, distinctive helmet | More experienced behaviour / aim discipline |
| BT-12 | Young Recruit | Lighter kit and simpler silhouette | Less experienced, easier to suppress |
| BT-13 | Breacher | Compact loadout and reinforced shoulder silhouette | Close-range pressure; use clear telegraphs |
| BT-14 | Perimeter Guard | High-visibility utility marker and standard carrier | Holds a fixed position |
| BT-15 | Forest Tracker | Camouflaged outer layer and compact pack | Tracks last-known player position |
| BT-16 | Outpost Guard | Utility belt and extra communications gear | Guards story / objective locations |
| BT-17 | Wounded Patrol | Damaged clothing and one-sided limp animation | Reduced mobility; reacts defensively |
| BT-18 | Masked Patrol | Full face covering and altered head silhouette | Resistant-looking visual variant; balance must remain fair |
| BT-19 | Blacktide Elite | Premium modular gear combination | Late-stage coordinated enemy |
| BT-20 | Corrupted Soldier | Reworked human silhouette with restrained infected details | Separate infected / hybrid encounter, only if approved by narrative |

The same model should not be counted as 20 separate production characters just because its material color changes. Each released variant needs a clearly readable silhouette or role identity, and its own provenance entry.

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

**Recommended order:** (1) inspect the existing BLACKTIDE Scout; (2) if it fails, consider Soldier-AAA-Pack.vol2 as the primary paid option; (3) use the Polyy.AI CC0 16-zombie pack only for a separate infected roster; (4) reserve Quaternius and the GitHub shooter library for prototypes, background NPCs and map dressing.

No model is production-approved by this research file. This report does not claim that assets have been downloaded, imported, wired into prefabs, or tested in Unity/Android.
