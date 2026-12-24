# Red Bay Chapter 01 — Source Models

These are authored polygonal source meshes placed under `Assets/`, so Unity imports them as Model assets when the project is opened or refreshed.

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

These are source model assets, not approved scene instances. Prefab baking, material review, collider traversal, LOD authoring, visual sign-off and scene installation remain separate production gates. The existing Editor builder remains available for procedural prefabs; this source-model drop does not claim that Unity has been run in this environment.
