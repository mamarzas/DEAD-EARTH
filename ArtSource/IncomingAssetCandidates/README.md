# Incoming Asset Candidates — 2026-12-25

This folder records the seven packages supplied in `تست زیپ.zip` for DEAD-EARTH asset intake.

> **Status: catalogued only — source binaries are not yet committed or imported into the Unity project.**
> The supplied archive was inspected locally, but the available GitHub file-write integration accepts text content only and cannot transfer these binary packages. This record deliberately does not claim that the models are already in the repository.

## Intake inventory

| Package | Main source file(s) observed | Supporting textures | Intake notes |
|---|---|---|---|
| UTCM POV | `source/UTCM POV.blend` | `textures/cyan_glow.png` | Blender scene/source; inspect dependencies and export settings before Unity import. |
| Uralvagonzavod T-90AM / T-90M | `source/T-90M Main Battle Tank.zip` (nested archive) | `textures/body.png`, `textures/track_2.png`, `textures/8db2ee2d.png` | Nested source archive must be unpacked and reviewed separately. |
| TSM 2.1 Foot | `source/TSm 2_1 Foot.glb` | footwear color, normal, and channel textures | GLB candidate; preserve texture filenames and verify material/channel mapping. |
| TSM 2.1 Bottom | `source/TSm 2_1 bottom.glb` | sole color, normal, and channel textures | GLB candidate; likely a companion component to TSM 2.1 Foot, not yet assembled. |
| Transmission Impossible | `source/transmission impossble.glb` | sapper, glass, tag, and normal textures | GLB candidate; retain original spelling until provenance is confirmed. |
| Sunglasses Skibidi | `source/Sunglasses Skibidi.glb` | diffuse and normal textures | GLB candidate; intended in-game role not assigned. |
| Rocket 2 | `source/Rocket2.glb` | body diffuse and normal textures | GLB candidate; no gameplay behavior or functional weapon logic is implied. |

## Required gates before production use

1. Record the original download/source page and verify each package's licence, attribution, and redistribution rights.
2. Extract and virus-scan the original packages; retain an untouched source copy.
3. Inspect mesh integrity, UVs, scale, transforms, texture references, material setup, and polygon counts.
4. Test import in the repository's actual Unity version/render pipeline; generate Unity `.meta` files in Unity rather than fabricating GUIDs.
5. Decide which candidates belong in the shipped game. Keep unapproved items in this intake area and do not wire them into scenes or gameplay.
6. For the nested T-90 archive and Blender file, document any additional dependencies before conversion.

## Recommended eventual layout

Keep source packages separate from production-ready Unity assets, for example:

- `ArtSource/IncomingAssetCandidates/<PackageName>/` — untouched source files and provenance
- `Assets/Art/Environment/`, `Assets/Art/Props/`, or other project folders — only reviewed, approved, Unity-tested assets

## Provenance and limitations

The only source available for this intake was the user-provided outer ZIP, containing seven nested ZIP packages. No source URLs, creator names, licence files, or redistribution permissions were present in the inspected package listings. Therefore all seven entries remain **unverified candidates**. This manifest is an inventory, not a licence grant or an approval for public redistribution.

