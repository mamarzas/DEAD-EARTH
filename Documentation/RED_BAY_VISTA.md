# Red Bay: Caspian coastal vista

## Art direction

The first environment pass establishes a grounded southern-Caspian / Hyrcanian visual identity: cold slate water, a narrow pebble shore, steep forested escarpments, layered mountain ridges, and a river ravine. The generated concept reference is stored at `Assets/Resources/Art/Environments/RedBay_CaspianCoast_Concept.jpg`.

## Geographic reference

The direction is based on the real southern Caspian landscape rather than generic alpine scenery. UNESCO describes the Hyrcanian forest belt along the southern Caspian shore and the steep Talish/Alborz slopes; the dossier also describes rapid rivers and gorges draining toward the sea. See the [UNESCO World Heritage Centre overview](https://whc.unesco.org/en/list/1584/) and the [Hyrcanian nomination dossier](https://whc.unesco.org/document/186544).

Vegetation should read as humid temperate broadleaf forest, not a conifer-only biome. Species references for future authored foliage include Persian ironwood (*Parrotia persica*), hornbeam (*Carpinus betulus*), Caucasian alder (*Alnus subcordata*) and wingnut (*Pterocarya fraxinifolia*), as summarized by [Encyclopaedia Iranica](https://www.iranicaonline.org/articles/flora-ii-in-persia/).

## Runtime implementation

`RedBayVista` builds four deterministic, combined, vertex-colour meshes at Chapter 01 startup:

- coastal escarpments to frame the shore;
- broad forested hills and three atmospheric ridge layers;
- a combined distant canopy mesh (240 low-poly, irregular broadleaf silhouettes) placed only on the forested hillside;
- Caspian water and a winding ravine river ribbon.

The vista is intentionally non-colliding and excluded from NavMesh sources. The existing `Landing.json` mission route, enemy placements, outpost and 24 m prop streaming remain unchanged. Meshes are combined by visual layer to avoid hundreds of separate renderers. Vista geometry is released with the existing `LandingIsland.Dispose` mesh lifecycle.

## Scope and known limitations

This is a scenic world-extension pass, not a new traversable 600 m map. The authoritative gameplay corridor remains the existing approximately 36 m by 288 m area. The new mountain, sea and forest geometry frames that corridor and creates a stronger sense of geographic scale; it does not extend player navigation or mission bounds.

The generated concept image is art direction only. It is not a terrain heightmap, photogrammetry scan, texture atlas or 3D mesh. The separately generated modular radar outpost GLB is a prototype asset and has not been imported into Unity because the current engineering sandbox could not be provisioned and the signed model download is not part of the repository.

## Verification still required

- Unity 6000.7.1f1 compile and PlayMode startup.
- Check terrain visibility, winding, fog, overdraw and camera framing from beach, forest and outpost.
- Profile added vertices, draw calls, GPU time and memory on low/mid-range Android devices.
- Verify the new vista does not occlude mission targets or enemy sight lines.
- If the playable footprint is expanded, update terrain collision, NavMesh bounds, sector streaming, mission coordinates, out-of-bounds rules and save/checkpoint validation as one coordinated change.
