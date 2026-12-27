# Red Bay — Revision 51 / 53 P0 Reconciliation

**Prepared:** 2026-12-27  
**Unity baseline:** `6e2bf12282126d27fec69bcb882324bcf2f925fa`  
**3D Jutsu baseline:** Revision 51, scene sequence 4  
**3D Jutsu result:** Revision 53  
**Git branch:** `fix/red-bay-revision-51-p0`

## What was corrected

### 1. Coastal shelf and landing datum

The Revision 51 sand shelf was a closed 1024 x 68 x 2.4 m cuboid. It has been replaced with a closed terrain-conforming mesh. The replacement is driven by actual ray samples from `ENV_RedBay_MainTerrain_1024m`, has an 8 m broad grid, a measured sea-to-beach transition, a shallow inland blend, and a distinct wet-sand tide band. The mesh contains 5,852 vertices and 11,332 faces, with zero non-manifold edges. A ground-following sub-base supports the landing hardstand.

The hardstand now spans Z=0.80..2.05 m. Spawn anchor is Z=2.05 m and player marker Z=2.10 m. Radio case and handset meet at Z=2.47 m and both now sit on the same raised hardstand datum. The radio trigger's lower bound is aligned to the hardstand top.

### 2. Patrol contracts

All **17 unique patrol IDs and 34 3D endpoint markers** were preserved. The alleged 10-versus-17 mismatch is not present in the Unity source contract: every authored route has a corresponding encounter gate. No patrols were deleted.

The cave floor is 4.70 m wide. Reserving 0.35 m for the agent capsule on each side leaves a 2.00 m centerline allowance. `river.b` now runs from X=1.00 m to X=-1.50 m; both endpoints fit this envelope.

The runtime patrol data now carries resolved vertical positions (`y`/`y2`) into `FieldActor` and samples NavMesh close to those positions first (1.25 m), with the original 4 m fallback retained for older authored layouts. The continuous cave floor profile is resolved explicitly for Chapter 01: Y=1.05 m at northing 224 m, dropping 0.021875 m per metre through northing 256 m.

### 3. Forest observation lane

The former `forest.patrol` objective at (6,117) overlapped the communications-outpost foundation footprint. It was moved to (-35,108). The `forest.a` route now runs from (-34,118) to (-40,125), fully west of the main-outpost and generator foundation bounds. Objective-to-endpoint distances are 10.05 m and 17.72 m. Blender ray checks found clear structural sightlines along both routes after ignoring the non-opaque atmospheric fog volume.

### 4. Forest map board

The map board's lower edge remains at Z=1.073 m; the underlying terrain at its location is Z=-0.0142 m. Two weathered-timber support legs and two foot plates were added. Their bounds now meet the measured ground and board underside without a visible support gap.

## Validation recorded

- Revision 53 mesh audit: coastal shelf topology has 0 non-manifold edges; hardstand, spawn and radio elevations share one datum; board supports contact measured ground; forest trigger matches the moved objective; the cave endpoint is within the 2.00 m lateral clearance; all 34 patrol markers remain.
- Blender ray checks: both forest observation sightlines clear of structural occluders.
- Added Unity PlayMode assertions for cave clearance, forest foundation separation, and vertical patrol data.
- Added Python regression checks for the JSON patrol contract and source/runtime ground-resolution contract.

## Remaining release gates

Unity Editor compilation, PlayMode execution, NavMesh rebake/validation in the actual game scene, Android build, on-device performance profiling, and gameplay QA were not available during this operation. These have not been marked as passed. The Unity source and regression tests are committed as a reviewable branch; they still require execution in the project's Unity CI/editor environment.
