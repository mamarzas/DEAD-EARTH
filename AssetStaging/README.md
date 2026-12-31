# Asset Staging Intake

This directory is the canonical, non-runtime source intake area for externally sourced or generated packages awaiting technical and production review.

## Contents

- `SourceAssets/`: 29 original source packages from the initial intake plus separately preserved character source GLBs added by the character intake phase.
- `SHA256SUMS.txt`: canonical SHA-256 ledger for the original 29 source packages; its package-list parity is enforced by the asset-promotion gate.
- `CharacterIntake/STAGED_SHA256SUMS.txt`: separate SHA-256 ledger for the newly staged character source GLBs and versioned derivatives.
- `Derived/Characters/`: versioned compatibility derivatives; originals remain byte-identical in `SourceAssets/`.
- `CharacterIntake/`: character source registry, DCC/runtime gates and forensic reports. This folder does not authorize Unity import.
- `.gitattributes`: Git LFS tracking for all `SourceAssets/**` files; the repository root `.gitattributes` also tracks `.glb` files under `Derived/`.

Do not unpack over the source packages or rewrite these originals in place. Keep source package names and hashes stable; perform extraction and inspection into temporary or generated output directories.

## Forensic tooling

The read-only inspection tools live in `Tools/AssetForensics/`:

- `asset_forensic_audit.py`: bounded archive extraction, checksum verification, package inventory, GLB/USDZ metadata inspection and duplicate detection.
- `render_asset_model_previews.py`: isolated, non-destructive geometry preview generation using Blender with the configured format fallbacks.

Example from the repository root:

```bash
python Tools/AssetForensics/asset_forensic_audit.py \
  --source AssetStaging/SourceAssets \
  --checksums AssetStaging/SHA256SUMS.txt \
  --out audit-output

python Tools/AssetForensics/render_asset_model_previews.py \
  --source AssetStaging/SourceAssets \
  --out audit-output/previews
```

The GitHub Actions workflow `.github/workflows/asset-forensic-audit.yml` runs the same intake audit with Git LFS hydration enabled.

## Story and map placement decisions

The 29-package narrative disposition is maintained in:

- `Documentation/Production/ASSET_TO_LORE_MAP_PLACEMENT_2026-12-29_FA.md` — human-readable story and level-design decision for each package.
- `Documentation/Production/ASSET_TO_LORE_MAP_PLACEMENT_2026-12-29.json` — machine-readable registry checked by `scripts/validate_asset_lore_map_registry.py`.

Map coordinates in that registry refer only to existing canonical anchors; they are not final object transforms. The registry does not authorize importing, deriving or promoting any package. The original source archives remain immutable in quarantine.

## Promotion gate — mandatory

Presence in this folder, checksum success, static parsing, archive extraction, or a rendered preview does **not** make an asset production-ready. Character files staged through `CharacterIntake/` remain non-runtime until their source rights, DCC, skin/rig, LOD, Unity and Android gates are explicitly passed.

Before an asset is copied or imported into the active Unity project under `Assets/`, it must pass the relevant review gates:

1. Verify source provenance, redistribution licence and attribution requirements.
2. Review the asset visually and technically in the appropriate DCC application.
3. Validate scale, transforms, topology, normals, UVs, material maps, texture resolution, rigging and animation where applicable.
4. Configure Unity import settings, compression, LODs, colliders and platform budgets.
5. Create and preserve Unity `.meta` files and stable GUIDs.
6. Integrate through the correct prefab, material, scene and runtime data contracts.
7. Run Unity import/build/play-mode and target-device performance checks.

Never replace canonical runtime content or stable identifiers merely to make an intake package fit. Raw intake content is evidence for review, not an automatic runtime dependency.
