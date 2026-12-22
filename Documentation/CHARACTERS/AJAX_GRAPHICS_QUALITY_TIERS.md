# Ajax Graphics Quality Tiers

This change configures the runtime to select one of three Ajax asset tiers. It does not generate, modify, compress, or overwrite any model.

## Asset names and import locations

Import each user-authored GLB through Unity's supported native model importer and create a prefab under:

`Assets/Resources/Models/Imported/Characters/`

Use these exact prefab names:

| Game setting | Prefab name | Intended asset |
| --- | --- | --- |
| Performance / Low | `AjaxLow.prefab` | User-created lowest-cost derivative |
| Balanced / Medium | `AjaxMedium.prefab` | User-created medium derivative |
| Quality / Original | `Ajax.prefab` | Existing approved original/full-detail model |

The prefab name is the Resources key. Keep the source GLB and the existing full-detail Ajax asset unchanged. Do not replace `Ajax.prefab` with a reduced model.

If a tier is not imported yet, the loader falls back safely:
- Missing `AjaxLow`: try the legacy `AjaxMobile` prefab, then the original `Ajax`.
- Missing `AjaxMedium`: use the original `Ajax`.
- Missing `Ajax`: existing model fallback behavior remains unchanged.

This lets the game run while the derivatives are being prepared, without spawning a procedural placeholder just because a tier is absent.

## Runtime graphics profiles

The existing settings enum and persistence remain unchanged:

- `Performance` (0): shadows off, 28 m shadow distance, one pixel light, no MSAA, mipmap limit 1, LOD bias 0.7, maximum LOD level 1, 16 particle raycasts, reflection probes off.
- `Balanced` (1): hard shadows, 65 m shadow distance, two pixel lights, 2x MSAA, full texture mip level, LOD bias 1.0, maximum LOD level 0, 64 particle raycasts.
- `Quality` (2): full shadows, 110 m shadow distance, four cascades, four pixel lights, 4x MSAA, full texture resolution, LOD bias 1.5, maximum LOD level 0, 256 particle raycasts, reflection probes on.

The selected Unity Quality Settings asset index is still controlled by the existing serialized mapping in `GameSettingsService`. The runtime profile applies explicit budgets after selecting that asset, so these three choices remain meaningful even if the project's Quality asset names differ.

The target frame rate remains user-configurable through the existing setting. VSync remains disabled as before.

## Validation boundary

Repository changes configure selection and runtime budgets only. They do not prove that the imported GLBs preserve Ajax's approved appearance, that their rigs/animations work, or that the chosen budgets meet a target frame rate on Android. After importing each prefab, verify tattoos, face, clothing, gear, materials, rig deformation, animation, weapon mount, and device performance. Keep the original as the rollback asset until those checks pass.
