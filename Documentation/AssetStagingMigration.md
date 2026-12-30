# Asset Staging Repository Migration

**Date:** 2026-12-28  
**Destination:** [mamarzas/DEAD-EARTH](https://github.com/mamarzas/DEAD-EARTH)  
**Source:** [mamarzas/DEAD-EARTH-ASSET-STAGING](https://github.com/mamarzas/DEAD-EARTH-ASSET-STAGING)  
**Source repository ID:** `1512083906` (private)  
**Destination default branch at migration start:** `main` @ `e6fab4240fddfe17534f494c184152c2622aeb31`

## What was inventoried

The staging repository had three branches and one open Draft PR. Its default `main` tree contained 31 file blobs plus the `SourceAssets/` directory. All 31 blobs had already been copied byte-for-byte into this repository under `AssetStaging/`; their Git blob SHAs matched exactly. No source package was found missing from the destination Git tree.

The 29 source packages are tracked through Git LFS. Their Git commits contain LFS pointer files rather than the multi-gigabyte source payloads. The pointer OIDs and the `SHA256SUMS.txt` manifest were identical between source and destination, but this did **not** copy the binary LFS objects.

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

## Destination LFS verification — blocker confirmed

Destination validation run `52195315092` on `audit/asset-forensics-2026-12-27` failed during checkout, before the manifest audit could start. Git LFS returned HTTP 404 (`Object does not exist on the server`) for the referenced source OIDs. This confirms that the target repository currently has the pointer files but **does not have the 29 binary LFS objects**. The second branch's validation run was also started separately; it cannot remedy missing LFS storage by itself.

The original private source repository must therefore remain intact. Do not delete, archive, empty, or otherwise retire it until all 29 payloads have been transferred into the target repository's LFS store and a fresh destination run proves 29/29 hydration and SHA-256 matches. A Git blob-SHA match verifies only the pointer text, not the underlying LFS object.


## Required LFS payload transfer

Run the following from a machine where Git and Git LFS are installed and you are authenticated to both repositories. This transfers the binary LFS objects only; it does not push or rewrite Git branches:

```bash
git clone https://github.com/mamarzas/DEAD-EARTH-ASSET-STAGING.git
cd DEAD-EARTH-ASSET-STAGING
git lfs fetch --all origin
git remote add destination https://github.com/mamarzas/DEAD-EARTH.git
git lfs push --all --dry-run destination
git lfs push --all destination
```

Do **not** run `git push --mirror` or force-push any refs to the destination. After the LFS transfer completes, rerun `DEAD-EARTH Asset Forensic Audit` on the destination branch `forensics/fix-blender5-rar-pipeline-2026-12-27`. Proceed with source repository retirement only after the run passes checkout, LFS hydration, 29/29 SHA-256 checks, archive audit and preview generation.

## Repository deletion capability

The connected GitHub toolset used for this migration supports repository reads, Git object writes, branch creation and PR creation, but exposes no repository-delete operation. The source repository has intentionally been left untouched. Once the LFS transfer and destination audit are successful, an administrator must delete it through GitHub: repository **Settings → General → Danger Zone → Delete this repository**. This deletion step was not performed by this migration.

## Final transfer closure — 2026-12-29

The historical LFS 404 blocker described above was resolved after the migration snapshot. The final destination-side full-LFS checkout and verification completed in forensic run [#4](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52431329154) at commit `b7afc2c2b3a7f058f898027ccec967ffdaa1c02f`:

- 29/29 LFS objects hydrated in the canonical repository.
- 1,642,106,429 aggregate source bytes.
- 29/29 SHA-256 checks passed after fetching the destination objects.
- 382 extracted files, zero extraction errors.
- 29/29 diagnostic model previews rendered.
- Forensic Artifact `18106493348` uploaded (12,577,178 bytes).

This supersedes the earlier "blocker confirmed" status for binary transfer only. It does not change the production-acceptance boundary: source packages remain in `AssetStaging/SourceAssets/`, the original private source repository remains preserved, and no package is approved for Unity Runtime or redistribution. See `Documentation/Production/ASSET_INTAKE_29_SKETCHFAB_2026-12-27.json` for all seven per-asset gates.
