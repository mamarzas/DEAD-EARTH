# DEAD-EARTH — Asset Quality Gate Audit

**Date:** 2026-12-26  
**Canonical Unity root:** repository root  
**Target:** grounded semi-realistic cinematic survival realism; URP 17.7.0; Unity 6000.7.1f1.

## Evidence-based findings

### Quarantined from runtime Resources

Eight third-party weapon GLBs from the Kenney/Quaternius CC0 shooter pack were explicitly documented as **low-poly**, were not assigned to the live weapon loadout, and had not passed the Unity shoulder-camera grip/orientation/muzzle acceptance check. Keeping them under `Assets/Resources` made them eligible for runtime resource inclusion despite their unapproved status.

They have been moved, without modifying their binary contents, to `ArtSource/Quarantine/LowPolyWeaponCandidates/`. This is a reversible quarantine, not a claim that every low-poly asset is inherently unusable. They are no longer in a Resources lookup path and must not be wired into gameplay until they pass visual, material, scale, silhouette, animation/grip and mobile performance review.

| Asset family | Count | Decision | Evidence |
|---|---:|---|---|
| Q-Guns50 weapon GLBs | 8 | Quarantine outside Assets/Resources | Explicit low-poly description; unassigned to live loadout; no Editor/device approval recorded |

### Not deleted

- The 43 custom `.bytes` models, including Ajax, Sentry and Warden families, were retained. File size and names alone do not establish visual quality, and these models participate in the current runtime model path.
- The three Red Bay OBJ source meshes were retained. Their source documentation provides measurable geometry and scale, but they still require Unity import and visual review.
- The ten Red Bay concept sheets were retained outside `Resources`. They are explicitly reference-only images, not game-ready meshes or facade textures.
- The CC0 modular environment kit was not mass-deleted. The current repository documentation says its scene use, material response, collision, LOD and Android performance have not yet been verified.
- The 34-character expansion entries with `design_ready_model_not_generated` or `candidate_external_unreviewed` states are design records, not imported production characters. They must not be counted as shipped character assets.
- The incoming package named `Sunglasses Skibidi` is catalogued only and its binary is not in the repository. It is an unverified intake candidate, not an installed game asset.

## Quality gate required before any asset is called production-ready

1. **Visual realism:** no toy proportions, low-poly faceting, cartoon shading, plastic skin, painted-on detail, baked fake highlights or inconsistent art direction.
2. **Geometry:** correct scale and pivots; watertight where required; clean normals/tangents; no broken UVs; LOD0 silhouette and detail budget justified by camera distance.
3. **PBR:** Base Color, tangent-space Normal, packed Metallic/Roughness/AO channels with correct color spaces; plausible roughness response; no missing or duplicated materials.
4. **Characters:** Humanoid rig validation, skin-weight integrity, deformation tests, natural proportions, facial microdetail, practical wardrobe and equipment, animation coverage, LODs.
5. **Environment:** modular fit, texel-density consistency, collision coverage, lightmap UVs, occlusion and NavMesh review.
6. **Runtime:** explicit prefab/scene references, no unapproved assets under Resources, memory/texture budgets, shader variant coverage and Android device profiling.
7. **Provenance:** source URL, creator, license, checksum and redistribution permission.

A repository tree, extension, byte count or catalogue label cannot prove photorealistic appearance. Final visual rejection requires Unity renders or source-image inspection at representative gameplay camera distances. No such Unity render/device session was available for this audit, so no unviewed model has been labelled cartoonish or deleted on guesswork.
