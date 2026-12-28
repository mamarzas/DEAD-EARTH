# Asset Staging Repository Migration

**Date:** 2026-12-28  
**Destination:** [mamarzas/DEAD-EARTH](https://github.com/mamarzas/DEAD-EARTH)  
**Source:** [mamarzas/DEAD-EARTH-ASSET-STAGING](https://github.com/mamarzas/DEAD-EARTH-ASSET-STAGING)  
**Source repository ID:** `1512083906` (private)  
**Destination default branch at migration start:** `main` @ `e6fab4240fddfe17534f494c184152c2622aeb31`

## What was inventoried

The staging repository had three branches and one open Draft PR. Its default `main` tree contained 31 file blobs plus the `SourceAssets/` directory. All 31 blobs had already been copied byte-for-byte into this repository under `AssetStaging/`; their Git blob SHAs matched exactly. No source package was found missing from the destination Git tree.

The 29 source packages are tracked through Git LFS. Their Git commits contain LFS pointer files rather than the multi-gigabyte source payloads. The pointer OIDs and the `SHA256SUMS.txt` manifest were identical between source and destination. LFS payload hydration in the destination must still be independently confirmed by the migrated workflow before the source repository can safely be retired.

## Forensic QA evidence from the source

The latest successful source Actions run was `52013005901` (2026-12-26 UTC). Its report bundle records:

| Check | Result |
|---|---:|
| Original source packages | 29 |
| Total original package bytes | 1,642,106,429 |
| SHA-256 checksums passed / failed / missing | 29 / 0 / 0 |
| ZIP containers extracted | 23 / 23 |
| Extracted files inventoried | 382 |
| Static 3D model records | 15 (14 GLB, 1 USDZ) |
| Exact duplicate hash groups | 8 |
| Geometry preview candidates rendered | 29 / 29 |
| Unsupported preview candidates | 0 |
| ZIP/RAR extraction errors | 0 |

The USDZ preview used the OpenUSD-to-diagnostic-OBJ fallback; the report records 8 USD meshes, 445,305 points and 793,344 triangles. These are inspection results only. They are not Unity import, visual quality, licence, runtime, or production approvals.

The source report artifact was GitHub Actions artifact ID `17938015326` (12,576,972 bytes). A local copy of that ZIP was retained during migration.

## Branch and pull-request preservation

Source root commits had no parents, so there was no multi-commit parent history to replay. The source refs and content snapshots are preserved as destination branches, based on the destination `main` baseline:

| Source ref | Source head | Destination |
|---|---|---|
| `audit/asset-forensics-2026-12-27` | `a6e149b17e4b06cf9292c572b26123f1ab2bd7fb` | Same branch name; tools mapped into `Tools/AssetForensics/` |
| `forensics/fix-blender5-rar-pipeline-2026-12-27` | `27bad652f04d599870b76385782a9f928acfb37c` | Same branch name; latest renderer and workflow paths adapted to this repository |

The open source Draft PR #1, `[DRAFT] Repair non-destructive Blender preview pipeline and recover nested RAR`, had no comments or reviews. Its purpose and draft state are carried into a destination Draft PR. The workflow paths are adapted from the standalone staging layout (`SourceAssets/`, `tools/`) to the canonical project layout (`AssetStaging/SourceAssets/`, `Tools/AssetForensics/`).

## Safety boundary

Nothing in `AssetStaging/SourceAssets/` has been promoted into the active Unity runtime by this migration. The authoritative Unity project remains at the repository root. Read `AssetStaging/README.md` for the required provenance, DCC, Unity import, metadata, integration and platform-validation gates.

**Retirement condition:** do not delete the source repository until the destination GitHub Actions run proves that all 29 LFS payloads hydrate and all 29 SHA-256 values match, and the destination branches and Draft PR are visible. A Git blob-SHA match alone verifies only the pointer text, not the underlying LFS object.
