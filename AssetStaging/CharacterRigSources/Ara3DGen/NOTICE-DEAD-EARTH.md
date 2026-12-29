# Ara 3D Gen — DEAD-EARTH candidate intake

Generator source: https://github.com/olatunde85/3d-gen
Pinned source commit: 82fbaaa689d6b94fea5c05fda8edea6372c523be
CLI package: ara3d@0.34.0
Generator code: MIT (full license in LICENSE-Ara3DGen-MIT.txt).
Character mesh, MakeHuman morph targets, skins, proxies and garment base data: CC0 1.0, with source notice retained in ASSETS-LICENSE-MakeHuman-CMU-100STYLE.txt.

Animation provenance:
- CMU Graphics Lab Motion Capture Database acknowledgement is retained in the source notice. CMU motion data may be used in commercial products but may not be resold standalone.
- 100STYLE by Ian Mason, Sebastian Starke and Taku Komura is CC BY 4.0. Attribution: https://zenodo.org/records/8127870 . The attribution is retained conservatively because the selected locomotion/action groups may include retargeted 100STYLE motions.

DEAD-EARTH usage boundary:
- These binaries are quarantined source candidates only. They are not approved runtime models.
- No Ajax identity, mesh, rig, materials, prefab, animations or canonical references are modified.
- Exported character meshes have no embedded firearm; the Unity runtime must attach the existing project weapon through FieldActor's WeaponR mount.
- Project-specific skin microdetail, pore/redness/blemish review, Skin Enhancer final pass, SSS material calibration and environmental lighting QA remain required.
- Keep all lore, faction, role, dialogue, AI behavior and character arcs in the canonical Expansion20 catalogue. A generated mesh does not rewrite any authored story information.
