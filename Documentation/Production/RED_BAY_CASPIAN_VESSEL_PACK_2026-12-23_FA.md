# Red Bay — Caspian Fishing Vessel Multi-Asset Pack

**Project:** DEAD-EARTH  
**Asset family:** fictional RB-07 Caspian coastal fishing skiff  
**DCC project:** https://higgsfield.ai/3d-jutsu/e669b39b-83cb-4b7b-bca3-6ab0bcd53166  
**Authored scene revision:** 2  
**Scale:** metres; hull length 7.47 m, beam 2.38 m  
**Status:** hosted DCC scene authored; Unity import/Prefab bake pending local Editor execution.

## Production intent

This asset family is designed around the Red Bay coastal setting. One authored vessel scene carries a hero fishing skiff and independently extractable modules. The scene is organized for reuse rather than being a single monolithic prop.

The latest DCC revision contains 317 mesh objects and 13 named modular roots in a hierarchy under HERO_RB_Caspian_Coastal_Fishing_Skiff_07.

## Module catalog

| Module | Intended use |
|---|---|
| PROP_RB_FishCrate_Stackable_A | Open fish transport crate |
| PROP_RB_FishCrate_Stackable_B | Compact crate variant |
| PROP_RB_Hemp_Rope_Coil_Heavy | Deck rope coil |
| PROP_RB_Oxide_FuelDrum_200L | Fuel drum with pressed ribs and stencil |
| PROP_RB_Weathered_Mooring_Buoy | Weathered mooring buoy |
| PROP_RB_Admiralty_Anchor_Heavy | Heavy salvage anchor |
| PROP_RB_Lifebuoy_Safety_Ring | Safety ring and mounting detail |
| PROP_RB_Trawl_Net_Panel_Modular | Trawl-net panel with lead weights |
| MODULE_RB_Marine_Diesel_Detailed_Inline4 | Marine diesel machinery detail |
| MODULE_RB_Wheelhouse_Helm_Station | Wheelhouse controls and helm |
| PROP_RB_Marine_Searchlight_Deck | Deck searchlight |
| MODULE_RB_Hull_Repair_Plates_And_Scupper_Details | Hull repair plates and scuppers |
| PROP_RB_Transom_Boarding_Ladder | Boarding ladder |

The authored vessel also contains hull and deck, wheelhouse, trawl gantry, winch, mast, rail and fitting assemblies.

## Import into Unity

The repository already declares com.unity.cloud.gltfast 6.21.0. glTFast's Editor importer imports GLB files placed under Assets as native Unity assets. See the official Editor import instructions:
https://github.com/Unity-Technologies/com.glTFast/blob/main/Packages/com.unity.cloud.gltfast/Documentation~/ImportEditor.md

1. Open the DCC project link above and export the latest committed scene as a binary GLB.
2. In the canonical Unity project (Unity 6000.7.1f1), run DEAD-EARTH → Production → Import Caspian Fishing Vessel GLB... and select the exported file.
3. The importer copies the file to Assets/ArtSource/RedBay/CaspianVessel/DE_RB_CaspianFishingSkiff_R02.glb, lets glTFast import it, and creates the hero prefab plus 13 standalone module prefabs under Assets/Generated/RedBayCaspianVessel/Prefabs.
4. Run DEAD-EARTH → Production → Validate Caspian Vessel Prefabs and inspect the created prefabs in the Project window.
5. The rebuild menu overwrites only generated output prefabs after an explicit confirmation; it never edits mission scenes.

## Technical and quality gates

- The vessel is a procedural, authored DCC mesh assembly. It is not photogrammetry, a 4K texture-scan asset, or a finished hero prop approved for release.
- The GLB scene has no authored LOD0/LOD1 mesh pairs. The importer deliberately does not invent LOD geometry or add a misleading LODGroup.
- Standalone modules receive centered root BoxCollider bounds for initial placement and blockout. These are broad-phase proxies; inspect and replace with tailored primitive/compound colliders where needed.
- The hero vessel prefab receives no gameplay collider, Rigidbody, NavMesh source, objective trigger or runtime component.
- Imported renderers are marked for static batching and occlusion receiving; materials are set to allow GPU instancing where their shader supports it. Actual Android draw-call, overdraw, memory and frame-time budgets remain unmeasured.
- Procedural surface detail and authored geometry require close-up visual review for intersections, text legibility, UV density, normal quality and collision fit.
- Final LODs, UV/channel audit, texture atlases, decal pass, roughness/normal maps, bespoke damage variants, lightmap review and Android profiling remain production work.

## Scene/gameplay isolation

This delivery adds an Editor-only importer and production documentation. It does not open or save mission scenes, and it does not alter objective IDs, spawns, patrol routes, save data, progression, collision layers, NavMesh, player controls, weapons or runtime code.

## Delivery truth

| Item | State |
|---|---|
| Hosted DCC scene | Authored, revision 2 |
| Hero skiff geometry | Present in hosted GLB scene |
| Named modular roots | 13 |
| GLB export | Available from the 3D Jutsu project |
| GLB binary checked into Git | No; export it from the hosted project and select it in Unity |
| Unity prefab bake | Pending Unity Editor execution |
| Unity validation | Pending local Editor execution |
| Runtime / Android validation | Not run |
