# Repository intake and workflow security

## Current project boundary

The repository-root Unity project is the only active game project. Duplicate project snapshots, extracted archive trees and unreviewed upload staging were removed from the current branch. Do not reintroduce `DEAD-EARTH/`, `IMPORT_EXTRACTED/` or `SourceIntake/`.

## Remaining intake workflow

The only remaining third-party acquisition workflow is:

- `.github/workflows/acquire-enemy-assets.yml`

It is manual-only (`workflow_dispatch`) and stages selected CC0 GLB sources under `Assets/ThirdParty/EnemyLibrary/Source`. Source staging is not Unity import, runtime integration, visual approval or Android acceptance. Each asset still requires provenance, topology, rig/animation, material, silhouette, LOD and device review before promotion.

## Retired workflows

The following archive/import workflows were removed because their source archives are no longer in the current repository and their extraction routes could re-create duplicate project trees or write into retired staging directories:

- `extract-uploaded-zip.yml`
- `import-optimized-archive.yml`
- `import-season-one-assets.yml`
- `archive-audit-report.yml`

There is no active workflow that extracts arbitrary uploaded ZIPs or overlays a historical Unity project onto the canonical root.

## Rules for future intake

1. Keep all acquisition workflows manual-only and open a review branch/PR.
2. Inspect source, author, license/version, redistribution rights and checksums before adding binaries.
3. Reject path traversal, symlinks/special files, case-colliding paths, encrypted entries, oversized files, excessive compression ratios and duplicate normalized paths.
4. Extract any future archive into a fresh temporary directory outside the repository. Never run archive contents or project scripts during inspection.
5. Set maximum entry count, per-file uncompressed size, total uncompressed size and compression ratio; validate CRC and inspect nested archives in isolation.
6. Copy only individually approved source files into domain-specific locations. Never wholesale-merge a Unity snapshot.
7. Preserve attribution and record Git blob SHA-256, byte size, runtime/Editor references, review state and Unity acceptance evidence.
8. Add automated checks proving that each runtime asset reference resolves and that unreferenced bulk content is not retained.

A workflow being manual-only is not a complete security boundary. Future import code must implement the controls above before use.
