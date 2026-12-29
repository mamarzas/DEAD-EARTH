# DEAD-EARTH — Red Bay Periodic PBR Surface Pipeline V2

**Date:** 2026-12-27  
**Scope:** Chapter 01 / Red Bay architecture and terrain surface maps  
**Unity target:** 6000.7.1f1 · URP · Android-first  
**Change type:** additive editor-time content generator and acceptance-gate upgrade

## Delivery boundary

This change replaces the old non-periodic procedural surface-noise implementation with one shared deterministic periodic texture synthesizer. It is called by both the Red Bay architecture material builder and the 1 km terrain-layer builder.

It does **not** create placeholder GLBs, alter Ajax, rewrite mission/save IDs, edit gameplay logic, or claim that Unity-generated assets have already been baked and visually approved. The generated PNGs, material bindings, TerrainLayers, prefabs, and scene serialization are produced when the Unity Editor build menu is run.

The pre-existing editor builders remain the authoritative assembly path:
- eight Red Bay story-architecture prefab families;
- twelve reusable prop prefab families;
- eleven bounded VFX prefab families;
- the deterministic 500-placement environmental detail pass;
- five biome TerrainLayers and the three broadleaf tree prototypes.

The 34-character roster remains subject to its separate GLB → Humanoid Rig → animation → LOD → technical/runtime approval gates. A design entry is not counted as an imported character.

## Surface inventory

### Shared architecture PBR library — 1,024 × 1,024

| Surface key | Intended use | Physical response |
|---|---|---|
| SaltPlaster | Fisher house and clinic plaster | Chalky mineral body, salt bloom, shallow pitting, rain-darkened patches |
| WeatheredTimber | Cladding, beams, fishing structures | Directional grain, damp darkening, worn fibres and uneven roughness |
| OxideSteel | Corrugated roofs, brackets, industrial parts | Oxide islands, exposed metal variation, directional scratches |
| SaltConcrete | Checkpoints, foundations, industrial walls | Fine aggregate, pores, salt deposits and restrained dampness |
| TerracottaTile | Coastal and forest roofs | Warm ceramic variation, chipped micro-relief and low metallic response |
| WetCanvas | Covers, field equipment and fabric surfaces | Fibre variation, absorbed-water darkening and roughness breakup |
| SmokedGlass | Insulated windows and dark glazing | Low-amplitude relief, high smoothness and restrained tint variation |
| WetCaspianSilt | Route C wet Hyrcanian footpath | High moisture response, fine sediment grain and low metallic response |
| SaltCrustEfflorescence | Exposed hull and mast at The Salt Wreck | Pale salt crystallization on drying faces, suppressed under persistent dampness |
| RiverBiofilmStone | Flooded River Crossing culvert | Moisture-biased olive biofilm, porous mineral relief and restrained gloss |

The .mat asset paths remain under Assets/Generated/RedBayRealism/Materials. Their Unity GUIDs are retained. Before changing an existing material's map bindings, the editor build makes a one-time copy under Assets/Generated/RedBayRealism/LegacyMaterialBackups/. Existing V1 texture files are left untouched. New maps live under Assets/Generated/RedBayRealism/Textures/PBR_V2/.

### Red Bay Terrain — 512 × 512 per map

The same generator authors the five world biomes:
- Caspian_Pebble
- Wet_Sand
- Forest_Soil
- Hyrcanian_Grass
- Exposed_Limestone

This keeps the current mobile-conscious 512-pixel terrain texture budget. It does not inflate the terrain to 2K or 4K simply because the architecture materials use 1K.

## Mathematical construction

All fields are sampled over a unit torus. UV coordinates are reduced to [0,1) and the integer lattice wraps independently by periodX and periodY.

For a lattice cell, hashed corner values are interpolated with the quintic fade polynomial:

    q(t) = 6t^5 - 15t^4 + 10t^3

The polynomial has zero first and second derivatives at t = 0 and t = 1, suppressing visible lattice transitions. The 2D value-noise field is bilinear interpolation of four deterministic lattice hashes, with all integer indices wrapped modulo the integer tile period.

Multi-octave detail uses integer-doubled periods and geometrically decreasing amplitude:

    F(u,v) = sum(2^-k * V(2^k Px u, 2^k Py v, seed + kC)) / sum(2^-k)

The domain-warp fields are themselves periodic and are wrapped before resampling. Therefore, translating u or v by one full UV period returns the same mathematical field; the first/last texel neighbourhood does not contain a non-periodic Perlin seam.

The coastal extension adds two physically weighted coverage terms to the same periodic fields. Salt efflorescence is strongest on exposed/drying faces and suppressed by persistent dampness:

    S(u,v) = S0 * smoothstep(a,b,0.57 B(u,v) + 0.43 W(u,v)) * (1 - 0.72 D(u,v))

River biofilm is biased toward persistent moisture and medium-scale surface breakup:

    F(u,v) = F0 * smoothstep(c,d,0.64 W(u,v) + 0.36 M(u,v))

The terms are deterministic, use the existing wrapped octave fields, and are bounded by the style-profile weights. The normal map is derived from the resulting composite height field with a wrapped central-difference stencil. AO is a bounded local-cavity estimate from a wrapped four-neighbour height stencil and pore field. This avoids baking global illumination, cast shadows, or a directional light into the albedo.

## PBR channel contract

### Architecture materials

- Base Color: sRGB texture.
- Normal: tangent-space normal map, imported as TextureImporterType.NormalMap.
- Metallic / Smoothness: URP Lit metallic-gloss map.
  - R = metallic
  - A = smoothness
- Ambient Occlusion: separate grayscale texture, sampled from its R channel.
- Height: retained in the B channel of the shared packed mask for reuse by compatible terrain/shader paths.

### TerrainLayer mask

The TerrainLayer mask keeps Unity's terrain channel layout:
- R = metallic
- G = ambient occlusion
- B = height
- A = smoothness

All data maps are imported as linear data; only Base Color is sRGB.

## Filtering and distance behaviour

The maps remain sharp source textures. We do **not** Gaussian-blur or soften the authored source to hide aliasing. Distance stability is handled by the standard texture sampling chain:

1. mipmaps are generated from the source image;
2. Repeat prevents a UV border seam at tile boundaries;
3. trilinear filtering blends between adjacent mip levels as projected texel density changes;
4. anisotropic filtering improves oblique/grazing-angle terrain and wall sampling;
5. the project's renderer/LOD system remains responsible for geometry distance transitions and cross-fades.

Architecture maps use 1K source resolution, mipmaps, high-quality compression, trilinear filtering and anisotropy 8 for normal maps / 4 for colour and data maps. Terrain maps remain 512px with mipmaps, high-quality compression, trilinear filtering and the same anisotropy policy.

No amount of mipmapping can repair bad UVs, stretched texels, incorrect tangent handedness, or a broken mesh normal. Those remain asset-import and visual-QA gates.

The three new coastal/river material families are source-code additions to the existing Editor builder. Their 1K PNG maps and URP materials are generated on the next authorized Unity build; this PR has not run the Unity Editor, so generated artifacts and final image-space seam checks are not yet claimed as complete.

## Generation and integration

In the root Unity project, open the authored Chapter 01 scene and run:

**DEAD-EARTH → World → Build + Install Red Bay into Chapter 01**

This calls the canonical world build, which now invokes the shared periodic generator for:
- all seven 1K architecture surfaces and their Base / Normal / Mask / AO maps;
- all five 512px terrain biomes and their Diffuse / Normal / Mask maps.

The existing builder then completes its architecture, prop, VFX, dressing, tree, water, landmark and navigation authoring. The command writes the generated world and invokes the Red Bay structural audit.

Useful follow-up validation:
- **DEAD-EARTH → World → Run Red Bay Production Audit**
- **DEAD-EARTH → Production → Validate Red Bay Prop Pack**
- **python -m unittest scripts.tests.test_red_bay_surface_texture_generator -v**
- **python -m unittest scripts.tests.test_red_bay_realism_upgrade scripts.tests.test_red_bay_world_builder scripts.tests.test_red_bay_prop_pack -v**

The first full Editor build is intentionally explicit because it replaces generated world artifacts and serializes Chapter 01. It must not be run silently in a scene with unsaved edits.

## Acceptance gates

A structural pass must establish:
- seven architecture material assets reference all four V2 maps from the versioned folder;
- each material's maps have the expected dimensions and import colour space;
- Base Color is sRGB; Normal / Mask / AO are linear;
- mipmaps, compression, Repeat wrap, Trilinear filtering and anisotropy are enabled;
- TerrainLayers reference all five generated biome triplets;
- the TerrainLayer mask channel layout is preserved;
- the existing 8 building / 12 prop / 11 VFX / 500 dressing systems remain intact;
- source material backups exist before the first V2 rebind.

The structural audit does not prove that the surface reads correctly under every lighting condition. Visual inspection is still required for tiling repetition, texel density, roughness response, normal intensity, wet/dry transitions, mip shimmer and compression artefacts. Unity PlayMode and representative Android profiling are also required before release claims.

## Current execution status

- Source generator and integration hooks: committed on the feature branch.
- Python regression contract: added on the feature branch; execution still requires the repository checkout/CI runner.
- Unity-generated PNGs / .mat bindings / TerrainLayers / prefabs / scene: **not yet generated in this remote session** because no live Unity Editor connection is available.
- Unity Editor compile, structural audit, PlayMode and Android-device profiling: **not run here**.

The intended output is a deterministic editor-time asset bake, not a runtime procedural texture cost. No generated map is counted as approved until the Editor audit and visual/device gates have actually passed.
