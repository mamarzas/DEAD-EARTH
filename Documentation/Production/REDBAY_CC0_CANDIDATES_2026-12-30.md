# Red Bay — verified CC0 candidate shortlist (30 December 2026)

This shortlist is a source-discovery result, not an import or runtime approval. All 11 entries remain DISCOVERED_NOT_DOWNLOADED; nine GLB candidates have pinned per-LOD byte counts and SHA-256 values from the publisher manifest, but no external binary has been placed in Assets/Resources or in a runtime scene by this change. Preserve the existing source-quarantine and seven-gate promotion contract.

## Priority candidates

| Candidate | Intended map use | Published technical detail | Status |
|---|---|---|---|
| Grey Alder | Hyrcanian broadleaf canopy | GLB; 10.424 × 11.081 × 8.613 m; LODs 29,144 / 7,770 / 1,980 triangles | Not downloaded |
| European Beech | Secondary temperate canopy silhouette only | GLB; 16.66 × 25.01 × 18.31 m; LODs 38,648 / 17,674 / 5,708 triangles | Not downloaded |
| Hart's-Tongue Fern | Close wet-forest understory | GLB; 0.74 × 0.33 × 0.79 m; LODs 35,440 / 7,040 / 1,200 triangles | Not downloaded |
| Flat-Bottomed Boat | Distant shoreline / cove dressing, not the hero skiff | GLB; 1.25 × 0.45 × 3.57 m; LODs 650 / 566 / 44 triangles | Not downloaded |
| Radio Mast Camp | Secondary outpost / ridge silhouette candidate | GLB; 12.57 × 16.71 × 10.89 m; LODs 15,086 / 7,591 / 5,066 triangles | Not downloaded |
| Granite River Boulder | Flooded Valley bank / larger water-worn geology | GLB; 1.174 × 0.563 × 1.121 m; LODs 3,786 / 1,262 / 294 triangles | Not downloaded |
| Veined Greywacke River Stone | Mid-scale wet river-edge detail | GLB; 0.697 × 0.359 × 0.756 m; LODs 1,984 / 660 / 154 triangles | Not downloaded |
| Fishing Landing Net | Fisherman's Cove equipment dressing | GLB; 0.505 × 0.037 × 1.052 m; LODs 1,956 / 672 / 256 triangles | Not downloaded |
| Forest Track Barrier | Secondary quarantine / forest-track checkpoint detail | GLB; 4.708 × 1.61 × 0.32 m; LODs 792 / 474 / 140 triangles | Not downloaded |
| Poly Haven — Low Tide Rocks | Coast wet-sand / pebble transition PBR | CC0; 8K source; 2.2 m tile; diffuse, AO/ARM, displacement, roughness and DirectX/OpenGL normal variants | Not downloaded |
| ambientCG — Gravel 027 | Shore / riverbank pebble PBR variant | CC0; 1K/2K/4K source variants; 1.5 m tile; colour, normal, roughness, displacement and AO maps | Not downloaded |

## Additional integration decisions

- Granite River Boulder is a natural-scale macro bank asset (about 1.17 m long); assign only to dry or partly wetted margins and keep the active water channel and collision path clear.
- Veined Greywacke River Stone is more suitable for small-to-mid waterline clusters because its lower half carries a darker wet band; preserve its orientation and do not scatter identical copies without rotation/scale variation.
- Fishing Landing Net is a low-cost narrative prop for Fisherman's Cove, placed outside interaction and pickup anchors.
- Forest Track Barrier is only a secondary visual candidate. The existing checkpoint/route collision and gameplay gate remain authoritative; this asset must not become the gameplay blocker by itself.

## Integration decisions

- Grey Alder is the strongest candidate for the alder family because the published model has three LODs and a broadleaf silhouette. Verify leaf shape, species fit, pivot, scale, texture set and wind deformation before it becomes a tree prototype.
- European Beech is a secondary silhouette source only. It must not be used to replace a required Persian ironwood, hornbeam or alder species with a biologically incorrect stand.
- Hart's-Tongue Fern is a close-up understory candidate. Its LOD0 triangle count is too costly for dense unbatched placement; use the LOD chain and test GPU instancing / billboards or atlas conversion.
- Flat-Bottomed Boat is only a low-cost background prop. It is not a substitute for the authored Caspian fishing-skiff hero asset.
- Radio Mast Camp may contain generator/cable geometry that duplicates existing outpost dressing. Import only after object-level review and anchor clearance.
- Low Tide Rocks and Gravel 027 are source candidates only. Their source resolution must not become the Android runtime resolution by default; build tested 1K/2K mipmapped, compressed variants and check texel density in the scene.

## Sources reviewed but not promoted

| Source | Decision | Reason |
|---|---|---|
| Unity Asset Store — Abandoned Factory (Lite) | Rejected for this pass | The listing reports outdated textures and no published LOD chain; it would not be a quality upgrade without a major rework. |
| 3DAssets.dev — Dense Temperate Forest Flora | Not selected for hero forest | CC0 and broad asset coverage, but the pack is low-poly; retain only as a possible distant-prototype/reference source, not a realistic close-range Hyrcanian forest replacement. |
| SENDU — Abandoned Industrial Sampler | Hold | FBX/GLB and 1K PBR maps are advertised, but the reviewed page does not provide an explicit license identifier or LOD data. |
| Quixel Megascans / Fab | Hold | The library is free to acquire under Fab terms, but it is not CC0; review individual Standard License restrictions and Unreal-only content before any Unity/runtime use. |

These are deliberate non-promotions rather than missing work. A free download button is not proof of an appropriate license, technical quality, or a right to redistribute source payloads in the public game repository.

## License and lifecycle boundary

The linked source pages expose CC0-1.0 / CC0 licensing. The machine-readable registry records source evidence, intended consumer and exact planned authoring folder. The nine Tevy GLB records also pin every LOD URL, byte length and SHA-256 from the publisher's models.json manifest; these are expected payload identities, not hashes verified by a local download. The original source payloads have not been fetched, hashed, DCC-inspected, imported by Unity, given Unity-generated .meta files, optimized, assigned to runtime consumers, or tested on Android. Therefore every candidate is explicitly marked runtimePromotionAllowed: false. Do not copy these files into Assets/Resources or claim they are integrated until all project asset gates pass.

See REDBAY_CC0_CANDIDATES_2026-12-30.json for the pinned URLs, map-purpose notes, LOD counts, physical dimensions and source-license evidence.
