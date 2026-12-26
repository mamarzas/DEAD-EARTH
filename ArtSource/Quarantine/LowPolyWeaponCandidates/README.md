# Quarantined low-poly weapon candidates

These eight original CC0 weapon GLBs were previously imported under Unity `Resources`. They are explicitly described as low-poly in the original project documentation and were not assigned to the live loadout. They had not passed the Unity shoulder-camera grip, orientation, muzzle, material or Android performance checks.

They are preserved byte-for-byte here, outside `Assets/`, so Unity cannot include them through the current `Resources.Load` route. Do not copy them back into `Assets/Resources` or wire their model keys into a `WeaponDefinition` until the asset passes the production visual-quality gate in `Documentation/Production/ASSET_QUALITY_GATE_AUDIT_2026-12-26.md`.

Original provenance: CC0 1.0 Kenney/Quaternius pack, documented in `Documentation/ART_ASSETS_AND_MAPS.md`.
