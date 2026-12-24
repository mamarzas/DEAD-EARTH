# Red Bay Chapter 01 — Source Models

These are authored polygonal source meshes placed under `Assets/`, so Unity imports them as Model assets when the project is opened or refreshed. The project now also includes an Editor pipeline that creates materialized prefabs, collision components, distance-cull LOD groups, and scene instances.

## Import contract
- Coordinate system: metres, Y-up, Z-forward; object origin is at the mission landmark centre except the Annex and Recorder which use ground/body origin.
- Formats: Wavefront OBJ + adjacent MTL. Keep each OBJ and its matching MTL in the same directory.
- Unity: Model Importer should use **Scale Factor 1.0**, **Import Materials enabled**, **Normals = Calculate** (OBJ contains UVs but intentionally leaves normals for Unity to recalculate), **Generate Lightmap UVs disabled** until the final lightmap workflow is approved.
- Do not apply destructive mesh compression or automatic collider generation to the cave/annex. Add purpose-built colliders after visual review.
- Unity generates the `.meta` files on first import. Do not invent or manually duplicate GUIDs.

## Assets
| Source | Approx. triangles | Intended bounds / details |
|---|---:|---|
| `DE_RB_HoldingAnnex_Source.obj` | 2,548 | Annex architectural shell, steel security door, barred observation windows, roof parapet/drains, attached detention cage and gate. Approx. 16.2m wide × 12.3m deep including cage × 4.83m high. |
| `DE_RB_RiverCaveMouth_Source.obj` | 3,280 | Open arch and tunnel lining, 6.4m nominal clear width, ~5.25m clear height, outer rock wings spanning ~22m, 12m depth. The opening is intentionally not capped. |
| `DE_RB_EchoTraceRecorder_Source.obj` | 1,276 | 120mm × 190mm chassis, layered display, controls, speaker perforations, antenna, battery hatch and fasteners; antenna raises total height to ~235mm. |

## Mission placement (world metres)
- Holding Annex: (8, 0, 164)
- River Cave Mouth: (0, 0, 224)
- Echo Trace Recorder: (2, 0, 176)

These are source model assets, not approved scene instances. Run `DEAD-EARTH/Production/Import + Build Chapter 01 Source Prefabs` from the Unity Editor to import the OBJ files, create prefabs/materials/colliders, and install the three instances into `Assets/Scenes/Chapter01.unity`. The `Build Chapter 01 Source Prefabs Only`, `Install Chapter 01 Hero Prefabs In Scene`, and `Validate Chapter 01 Source Prefabs` commands are also available separately. The source pipeline uses LOD0 source geometry plus an explicit far-distance cull band; it does not claim a reduced polygon LOD. The Unity Editor still must execute this pipeline and visual/collision review must pass before the assets can be called production-ready.
