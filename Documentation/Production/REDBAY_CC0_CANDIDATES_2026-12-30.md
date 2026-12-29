# Red Bay — verified CC0 candidate shortlist (30 December 2026)

This shortlist is a source-discovery result, not an import or runtime approval. Every entry remains DISCOVERED_NOT_DOWNLOADED; no external binary has been placed in Assets/Resources or in a runtime scene by this change. Preserve the existing source-quarantine and seven-gate promotion contract.

## Priority candidates

| Candidate | Intended map use | Published technical detail | Status |
|---|---|---|---|
| Grey Alder | Hyrcanian broadleaf canopy | GLB; 10.424 × 11.081 × 8.613 m; LODs 29,144 / 7,770 / 1,980 triangles | Not downloaded |
| European Beech | Secondary temperate canopy silhouette only | GLB; 16.66 × 25.01 × 18.31 m; LODs 38,648 / 17,674 / 5,708 triangles | Not downloaded |
| Hart's-Tongue Fern | Close wet-forest understory | GLB; 0.74 × 0.33 × 0.79 m; LODs 35,440 / 7,040 / 1,200 triangles | Not downloaded |
| Flat-Bottomed Boat | Distant shoreline / cove dressing, not the hero skiff | GLB; 1.25 × 0.45 × 3.57 m; LODs 650 / 566 / 44 triangles | Not downloaded |
| Radio Mast Camp | Secondary outpost / ridge silhouette candidate | GLB; 12.57 × 16.71 × 10.89 m; LODs 15,086 / 7,591 / 5,066 triangles | Not downloaded |
| Poly Haven — Low Tide Rocks | Coast wet-sand / pebble transition PBR | CC0; 8K source; 2.2 m tile; diffuse, AO/ARM, displacement, roughness and DirectX/OpenGL normal variants | Not downloaded |
| ambientCG — Gravel 027 | Shore / riverbank pebble PBR variant | CC0; 1K/2K/4K source variants; 1.5 m tile; colour, normal, roughness, displacement and AO maps | Not downloaded |

## Integration decisions

- Grey Alder is the strongest candidate for the alder family because the published model has three LODs and a broadleaf silhouette. Verify leaf shape, species fit, pivot, scale, texture set and wind deformation before it becomes a tree prototype.
- European Beech is a secondary silhouette source only. It must not be used to replace a required Persian ironwood, hornbeam or alder species with a biologically incorrect stand.
- Hart's-Tongue Fern is a close-up understory candidate. Its LOD0 triangle count is too costly for dense unbatched placement; use the LOD chain and test GPU instancing / billboards or atlas conversion.
- Flat-Bottomed Boat is only a low-cost background prop. It is not a substitute for the authored Caspian fishing-skiff hero asset.
- Radio Mast Camp may contain generator/cable geometry that duplicates existing outpost dressing. Import only after object-level review and anchor clearance.
- Low Tide Rocks and Gravel 027 are source candidates only. Their source resolution must not become the Android runtime resolution by default; build tested 1K/2K mipmapped, compressed variants and check texel density in the scene.

## License and lifecycle boundary

The linked source pages expose CC0-1.0 / CC0 licensing. The machine-readable registry records the source evidence, intended consumer and exact planned authoring folder. The original source payloads have not been fetched, hashed, DCC-inspected, imported by Unity, given Unity-generated .meta files, optimized, assigned to runtime consumers, or tested on Android. Therefore every candidate is explicitly marked runtimePromotionAllowed: false. Do not copy these files into Assets/Resources or claim they are integrated until all project asset gates pass.

See REDBAY_CC0_CANDIDATES_2026-12-30.json for the pinned URLs, map-purpose notes, LOD counts, physical dimensions and source-license evidence.
