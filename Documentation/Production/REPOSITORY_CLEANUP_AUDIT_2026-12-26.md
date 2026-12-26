# DEAD-EARTH — Repository Cleanup and Dependency Audit

**Date:** 2026-12-26  
**Base:** `e87999aaf89637ef73358119994c0174cdda7ab0`  
**Canonical project:** repository-root Unity 6000.7.1f1  
**Scope:** obsolete project snapshots, bulk asset intake, superseded Red Bay tooling, workflow entry points, weapon visual dependency integrity.

## Disposition

| Area | Action | Reason |
|---|---|---|
| Nested `DEAD-EARTH/` and `IMPORT_EXTRACTED/` | Removed from current tree | Historical duplicate project copies; root Unity project is the only build root. |
| `SourceIntake/` | Removed from current tree | 20 unreviewed archives, 2 rights-unclear GLBs and 15 loose textures had no gameplay references or acceptance evidence. |
| Q-Guns50 weapon candidates | 4 required variants reconnected; 4 unreferenced variants deleted | Preserve distinct campaign weapon roles without retaining unused alternatives. |
| `RedBayTerrainBuilder.cs` and `RED_BAY_VISTA.md` | Removed | Superseded by the 1 km Red Bay world builder and its current production specification. |
| Old archive/import workflows | Removed | Their source archives are gone and they could recreate duplicate project trees. |
| `ARCHIVE_INTEGRATION_REVIEW.md` | Removed | Described the retired FieldPlayer/exporter-mirror dependency after root payload restoration. |

## Weapon graph repair

The serialized definitions contain four real references. The previous all-eight quarantine decision missed these call sites; moving every binary outside Resources left the definitions pointing to absent runtime assets.

| Definition | Stable model key | Runtime resource path |
|---|---|---|
| ViperSMG | `q-guns50-submachinegun-1` | `Models/Imported/Weapons/<key>` |
| Breach12 | `q-guns50-shotgun-1` | `Models/Imported/Weapons/<key>` |
| SentinelAR | `q-guns50-assaultrifle2-1` | `Models/Imported/Weapons/<key>` |
| Longwatch | `q-guns50-sniperrifle-1` | `Models/Imported/Weapons/<key>` |

The four GLBs have been restored to `Assets/Resources/Models/Imported/Weapons/`, the exact lookup used by `FieldModels.Spawn`. Weapon IDs, progression gates, save identifiers, combat stats and weapon diversity remain unchanged. The other four candidate files had no active references and were removed.

The four connected models are known low-poly source assets and remain transitional quality debt. They are not described as AAA-approved. A future upgrade must preserve four distinct silhouettes and pass geometry/PBR, shoulder-camera grip, muzzle origin, animation, LOD and Android device gates before changing model keys or deleting the current payloads.

## Preserved production sources

The three CC-BY source models remain in domain-specific `Assets/ArtSource/` folders with attribution. The satellite-panel source is used by an Editor-time candidate-prefab generation path. The 43 canonical `.bytes` runtime payloads, their GUIDs, Ajax-approved model data, three Red Bay OBJ sources, reference sheets and the modular environment kit were not deleted.

## Automated guardrails added

- `scripts/audit_unity_structure.py` now fails when a retired duplicate/staging root returns.
- `scripts/validate_repo.py` rejects the retired roots and verifies all four weapon definition → GLB references.
- `scripts/tests/test_asset_cleanup_contract.py` asserts the cleaned tree and all four binary model mappings.
- `WeaponCatalogueExpansionTests` checks that Unity's `Resources.Load<GameObject>` resolves every active weapon GLB.
- `test_red_bay_world_builder.py` now expects the legacy builder to be absent and the canonical build/install menu to remain.

## Verification boundary

This repository edit does not run the Unity Editor. GitHub Actions must provide the Python/static validation result. Unity import, C# compilation, EditMode/PlayMode execution and Android packaging/device profiling remain gated by the project's Unity runner/license and generated Unity settings. No visual render or device benchmark is claimed.

The four retained weapon GLBs are a consciously preserved compatibility/variety exception, not an art-quality sign-off. Replacing them requires newly reviewed production assets, not a generic primitive fallback.
