# DEAD-EARTH — Asset Quality Gate and Repository Cleanup Audit

**Date:** 2026-12-26  
**Canonical Unity root:** repository root  
**Target:** grounded semi-realistic cinematic survival realism; URP 17.7.0; Unity 6000.7.1f1.  
**Baseline:** `e87999aaf89637ef73358119994c0174cdda7ab0`

## Corrected weapon dependency audit

The previous quarantine pass incorrectly described all eight Q-Guns50 GLBs as unassigned. Source inspection of the serialized weapon definitions found four real campaign references:

| Weapon | Visual key | Runtime owner |
|---|---|---|
| ViperSMG | `q-guns50-submachinegun-1` | `WeaponDefinition` → `FieldModels.Spawn` |
| Breach12 | `q-guns50-shotgun-1` | `WeaponDefinition` → `FieldModels.Spawn` |
| SentinelAR | `q-guns50-assaultrifle2-1` | `WeaponDefinition` → `FieldModels.Spawn` |
| Longwatch | `q-guns50-sniperrifle-1` | `WeaponDefinition` → `FieldModels.Spawn` |

Those four models are restored to `Assets/Resources/Models/Imported/Weapons/`, the exact resource path used by `FieldModels`. This repairs the broken link introduced when the earlier quarantine moved every GLB outside `Resources`. The four models retain four different weapon silhouettes and preserve the existing weapon IDs, unlock missions, save data and balance profiles.

The other four weapon GLBs had no `WeaponDefinition`, progression or runtime reference; they were deleted from the current tree. The duplicate quarantine folder itself is gone.

**Important quality boundary:** the four retained GLBs are known low-poly assets. They are preserved only because they are current connected weapon variants and there is no verified replacement asset available in the repository. They are not certified AAA visuals. A replacement must pass PBR, geometry, shoulder-camera silhouette, scale, grip, muzzle, animation, LOD and Android device gates before the existing resources are removed. A missing imported model must never silently degrade to a generic cube/primitive.

The repository validator now asserts the four model-key mappings and verifies the GLB payloads. The Unity EditMode weapon test additionally resolves each model via `Resources.Load<GameObject>` using the production path.

## Removed from the current GitHub tree

- The nested historical Unity copy `DEAD-EARTH/` and extracted duplicate tree `IMPORT_EXTRACTED/`; repository-root `Assets/`, `Packages/` and `ProjectSettings/` remain the only project.
- The complete `SourceIntake/` bulk staging tree: 20 unreviewed ZIP/split archives, two unlicensed/rights-unclear GLBs, 15 loose associated PNGs, and their staging manifest/readme. These items had no runtime dependency and had not passed source-rights or technical acceptance. Their earlier Git objects remain in repository history; no history rewrite is claimed.
- The obsolete 360 × 420 m `RedBayTerrainBuilder.cs` and its Unity metadata. The 1,024 × 1,024 m `RedBayOpenWorldBuilder` is the canonical Red Bay authoring path.
- The retired `RED_BAY_VISTA.md` note and stale `ARCHIVE_INTEGRATION_REVIEW.md` instructions for the old FieldPlayer/exporter mirror.
- Archive extraction and whole-project import workflows that depended on the removed ZIP staging or could recreate duplicate project trees.

Three licensed CC-BY source candidates remain in their domain-specific `Assets/ArtSource/` locations with attribution records. They are not silently promoted to production prefabs. The satellite-panel candidate is referenced by an Editor-time candidate-prefab builder but is not claimed as live gameplay content.

## Retained assets and diversity

- The 43 canonical custom `.bytes` model payloads and their existing Unity metadata remain untouched.
- The four connected campaign weapon variants remain available through the runtime resource path.
- The CC0 modular environment kit, Red Bay OBJ source meshes and reference concept sheets remain because they serve distinct environment-source/reference roles and have not been proven defective or unused.
- Character design records and externally licensed source candidates remain records/candidates, not shipped model counts.
- No Ajax model, approved character identity, save ID, mission/objective ID, scene, audio payload or gameplay balance field was deleted in this cleanup.

## Verification and limits

- Repository-level checks now reject the retired duplicate/staging roots, reject the old low-poly quarantine directory, and validate the four campaign weapon model references.
- The Unity EditMode regression test now checks that all four referenced GLBs resolve as imported `GameObject` resources.
- GitHub Actions must provide the actual Python/static CI result for this branch. Unity Editor import/compilation, EditMode/PlayMode execution and Android device profiling still require a licensed Unity runner; none is claimed by this document.
- No Unity renders or Android screenshots were available for direct visual QA. The retained four weapons are explicitly marked as temporary quality debt rather than falsely described as upgraded.

## Release-quality gates

1. **Visual realism:** no toy proportions, low-poly faceting, cartoon shading, plastic skin, painted-on detail or baked fake highlights.
2. **Geometry:** correct scale/pivots; clean normals/tangents; sound UVs; LOD budgets justified by shoulder-camera distance.
3. **PBR:** Base Color, tangent-space Normal, packed Metallic/Roughness/AO channels with correct color spaces and plausible roughness response.
4. **Characters:** Humanoid rig, skin-weight integrity, deformation, natural proportions, facial microdetail, wardrobe/equipment, animation and LODs.
5. **Environment:** modular fit, texel-density consistency, collision, lightmap UVs, occlusion and NavMesh review.
6. **Runtime:** explicit prefab/scene references, no unapproved bulk imports, bounded memory/texture budgets, shader variants and Android profiling.
7. **Provenance:** source URL, creator, license, checksum and redistribution permission.

A repository tree, extension or byte count cannot prove visual quality. Final approval requires representative Unity renders, material/animation inspection and target-device evidence.
