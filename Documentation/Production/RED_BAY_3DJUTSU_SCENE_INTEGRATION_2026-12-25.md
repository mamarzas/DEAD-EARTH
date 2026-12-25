# Red Bay 3D Jutsu + Repository Asset Integration — 2026-12-25

## Current status

The initial Revision 9 record below is retained as historical context. The current authoritative scene status is Revision 17 and is documented in:

- [RED_BAY_WORLD_RECONCILIATION_2026-12-25.md](RED_BAY_WORLD_RECONCILIATION_2026-12-25.md)

**Current 3D Jutsu project:** https://higgsfield.ai/3d-jutsu/94a3ee55-0eb8-4e21-bf5c-3daa83dce2c4

- Current scene revision: **17**
- Current scene objects: **2,877**
- Terrain: **257 × 257 vertices / 65,536 quads**
- Mission objective markers: **13/13**
- Enemy patrol IDs: **17/17**, represented by 34 endpoint markers
- Main story route: **15 authored waypoints / 302.84 m measured 3D polyline**
- Vegetation instances: **1,055 trees, 380 ferns, 181 shrubs**
- River: main channel + cave tributary
- Hero blockout replacements: **10**
- Collision/NavMesh handoff anchors: **13**
- Unity import/build/test: **not performed**; Unity Editor bridge remains unavailable.

Revision 17 is a substantially expanded Blender/GLB authoring scene. It is not yet a Unity-imported or device-validated game map. Do not interpret the 3D Jutsu project revision as a Unity scene commit.

---

## Historical record — Revision 9

Source inventory reviewed from PR #119 and its asset integration ledger.

### Satellite Panel Computer — selected for Red Bay outpost

- Repository source: `Assets/ArtSource/RedBay/Props/SatellitePanelComputer/gun_satellite_panel_computer.glb`
- Git blob SHA: `a67acf21bf76036c1e225c3050b3218b8c2e66fc`
- Source attribution: gun satellite panel Computer by adventurer (ahmagh2e), CC BY 4.0.
- Source geometry: approximately 38,209 triangles; 3 meshes; 2 materials; 8 embedded images; one animation named `01`.
- Source bounds: 62.892 × 34.370 × 6.832 source units.
- Intended normalized envelope: **0.800 × 0.437 × 0.087 m**.

### Current scene integration state — important distinction

The current 3D Jutsu scene import endpoint accepts curated catalog asset IDs only; it does not accept an arbitrary repository GLB or a file URI. Therefore the exact repository binary has **not** been imported into the Jutsu scene.

To avoid claiming a false binary import, Revision 9 contains a **procedural, dimension-matched source proxy**, explicitly named and marked:

- Collection: `09_INTEGRATED_REPOSITORY_ASSET_PROXIES`
- Source marker: `SRC_SatellitePanelComputer_RepositorySourceProxy`
- Status property: `PROCEDURAL_PROXY_ONLY_SOURCE_GLB_NOT_IMPORTED`
- Proxy envelope: 0.800 × 0.437 × 0.087 m
- Placement: X=73.00, Y=1.10, panel-bottom Z=4.95 m in Blender coordinates (Z-up)
- Outpost floor datum: Z=3.50 m
- Mounting height above floor: 1.45 m
- Orientation: front normal +Y into the operator room

The proxy is visually representative only and must be replaced with the exact repository GLB when a target import route supporting arbitrary binary files is available.

### Rejected catalog candidate

The curated catalog's Bunker Facility Breaker Panel was imported temporarily for technical review. Inspection found a 392-face mesh with a `lowpoly` material. It was removed and is **not** part of Revision 9.

### Other repository candidates deliberately not placed

- Army Character 1: no skin/skeleton and no animation; not valid for the humanoid runtime roster. It is not silently used as a BLACKTIDE enemy.
- Rockets Gun: approximately 133,486 triangles; scale, axis, grip, weapon contract and Android cost remain unverified. Not placed.
- Blacktail, Laser Headphones and unclear archive contents remain quarantined pending provenance, license and technical validation.
- No unreviewed catalog low-poly assets were retained in the photoreal Red Bay scene.

### Revision 9 acceptance boundary

- Revision 9 was structurally verified; this did not establish final visual approval from every camera angle.
- The original satellite panel GLB remained immutable in repository source staging.
- The proxy was not a Unity prefab, not an interactive object, and had no gameplay/save/NavMesh contract.
- No Unity Editor import, compile, EditMode/PlayMode test, Android build or device profiling was claimed.
