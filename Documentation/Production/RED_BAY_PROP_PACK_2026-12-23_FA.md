# Red Bay — Prop Pack Procedural Authoring Drop

**Date:** 2026-12-23  
**Unity target:** 6000.7.1f1 / URP 17.7.0  
**Status:** source-controlled Unity Editor builder added; generated prefab bake is pending execution in the Unity Editor.

## Scope

This increment closes part of the Red Bay environment-prop gap without spending unavailable generation credits or presenting concept art as production geometry. The authoring tool creates twelve reusable prop prefabs:

| Prefab | Production purpose |
|---|---|
| CaspianFishCrate | weathered wooden fish transport crate |
| NetDryingFrame | timber net frame with individually generated rope strands |
| WeatheredBuoy | salt-aged mooring buoy and rope eyes |
| HempRopeCoil | multi-turn rope coil with loose tail |
| DieselGenerator | portable diesel generator, cooling louvers, exhaust, frame and control panel |
| CoastalCableReel | flanged cable reel, ribs, axle and wound cable |
| OxideFuelDrum | corroded drum, rolled ribs, fill neck and vent cap |
| MilitarySandbagCover | three staggered sandbag rows and tie details |
| ConcreteRoadBarrier | modular precast checkpoint barrier |
| WreckFuselageFragment | damaged aircraft fuselage section with internal ribs and torn skin flaps |
| WreckedSeatFrame | damaged aircraft seat, frame and restraint belt |
| FieldSupplyChest | painted metal field chest with hinges, latch and protectors |

## Authoring design

- `Assets/Editor/RedBayPropPackBuilder.cs` is an Editor-only builder; use **DEAD-EARTH → Production → Build Red Bay Prop Pack** to bake assets, then **DEAD-EARTH → Production → Validate Red Bay Prop Pack** to check prefab structure, LODs, material assignment and root colliders.
- The builder reuses the Red Bay PBR source library created by the existing Realism Kit; it refuses to build if the prerequisite material assets are missing.
- Each prefab contains a detailed LOD0 assembly and a simplified LOD1 silhouette, with a single root BoxCollider. Rope strands are generated as low-sided tube meshes stored as Unity mesh assets.
- Existing prefab outputs are preserved. Rebuilding does not overwrite previously baked props automatically.
- The builder creates assets only. It does not open or save Chapter 01, place props in the world, or alter objective, patrol, spawn, save, NavMesh or mission data.

## Approaches considered

1. AI-generated GLB/FBX: rejected for this increment because current verified balances and plan gates do not cover a game-appropriate batch; two prior low-cost 3D attempts failed upstream.
2. Primitive-only scene dressing: rejected because it would create loose scene content instead of reusable and inspectable prefab assets.
3. Unity Editor procedural prefab builder: selected as the no-credit path. It generates actual Unity prefab geometry from reusable mesh components, reuses existing PBR materials, applies LOD and collision and remains isolated from mission scenes.

## Validation and release boundary

- scripts/tests/test_red_bay_prop_pack.py checks the authoring contract, twelve declared prefab families, geometry dispatch, LOD/collider setup, material reuse and scene isolation.
- Static Python checks do not prove that Unity can import or bake the prefabs. Run the menu in Unity 6000.7.1f1, then inspect generated prefabs for material assignment, shading, LOD transitions, collider coverage and mesh normals.
- This is a procedural mid-detail prop kit, not photogrammetry or a claim of AAA hero-asset fidelity. The fuselage section, net and rope are blockout-to-mid-detail game assets and need artist review before hero close-up use.
- Prefab placement is deliberately separate; perform route clearance and Android profiling before placing these objects in mission scenes.

## Current limitations

Magnific reports the current Free plan with zero image quota remaining today and SFX unavailable on this plan. Higgsfield reports two credits, while the quoted higher-quality 3D routes exceed that balance. No paid trial, upgrade, external license or purchase was initiated. No audio placeholder or generated binary is added to the runtime manifest.
