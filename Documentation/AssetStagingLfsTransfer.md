# DEAD-EARTH Git LFS payload transfer runbook

## Purpose

Transfer the 29 original source packages from the private `mamarzas/DEAD-EARTH-ASSET-STAGING` repository into the canonical `mamarzas/DEAD-EARTH` Git LFS store. The Git trees and pointer files are already present in the canonical repository; this workflow transfers the missing binary LFS objects only.

The expected package total is **1,642,106,429 bytes**. The workflow does not push Git branches, rewrite commit history, delete source files, or import any package into the Unity runtime.

## Verified transfer record — 2026-12-29

The 29 source packages were transferred from the private staging repository using the authorized GitHub Codespaces route. The transfer task fetched the source LFS payloads, pushed only the LFS objects to the canonical destination, independently fetched the destination payloads, and completed its SHA-256 manifest validation.

Verified transfer evidence:

- **29/29** Git LFS objects received and hydrated at the destination.
- Exact aggregate payload size: **1,642,106,429 bytes**.
- **29/29 SHA-256** checks passed against `AssetStaging/SHA256SUMS.txt` after re-fetching from the canonical destination.
- No Git branches, tags, refs, or commit history were pushed or rewritten by the transfer.
- The private source repository was left unchanged.
- The transfer script retained its diagnostics in the Codespace at `/tmp/dead-earth-lfs-transfer.jgX98P`.

The transfer script attempted to dispatch the forensic workflow automatically, but GitHub returned HTTP 403 for the Codespaces integration's workflow-dispatch request. The workflow was subsequently dispatched manually from the authenticated GitHub Actions UI.

### Forensic audit execution

The first post-transfer dispatch, run **#3** ([52429881080](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52429881080)), remained queued. The workflow uses the concurrency group `dead-earth-asset-forensics` with `cancel-in-progress: false`, so overlapping forensic runs are serialized rather than cancelling each other.

The final destination audit, **run #4** ([52431329154](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52431329154)), completed successfully on `main` at commit `b7afc2c2b3a7f058f898027ccec967ffdaa1c02f`.

- Full-LFS checkout of all source packages: **passed**.
- Explicit hydration check (no top-level LFS pointer text): **passed**.
- Bounded extraction and inspection of all 29 packages: **passed; 382 extracted files; zero extraction errors**.
- Preview pipeline syntax validation: **passed**.
- Diagnostic geometry previews: **29/29 rendered; 0 failed**.
- Final report artifact: **uploaded** as artifact `18106493348`, 12,577,178 bytes.

This closes the **binary transfer and source-integrity gate only**. It does not approve any package for redistribution, DCC visual sign-off, Unity import, runtime use or Android release. See `Documentation/Production/ASSET_INTAKE_29_SKETCHFAB_2026-12-27.json` for the per-package seven-gate state. The original private source repository remains preserved.

## Current Unity CI and LFS separation

The repository has deliberately separated runtime content from the legacy source-asset quarantine. Standard Unity CI checks out the Git tree without hydrating every LFS path, then explicitly hydrates the project assets while excluding:

`AssetStaging/SourceAssets/**`

The current workflow's hydration command is:

`git lfs fetch --exclude="AssetStaging/SourceAssets/**" origin HEAD`

followed by `git lfs checkout`. This is intentional: the source packages are raw intake material, not approved Unity runtime assets. Normal CI must continue validating and hydrating project/runtime content without automatically importing or unpacking quarantined source packages into the playable project.

The dedicated **DEAD-EARTH Asset Forensic Audit** workflow uses a full-LFS checkout for the quarantined source packages and validates them separately. Do not remove the exclusion from regular Unity CI merely to make the source-asset audit run.

A successful repository readiness/static CI run does not mean these source packages have been imported into Unity, assigned reviewed Editor-generated `.meta` files, converted to runtime assets, or approved for production. Asset acceptance remains a separate gate.

## Acceptance criteria

Do not retire the private source repository until all of these are true:

- Destination checkout hydrates every package; no LFS pointer text remains in `AssetStaging/SourceAssets/`.
- Exactly 29 package files are present.
- The total file size is exactly 1,642,106,429 bytes.
- All 29 SHA-256 manifest checks pass in the destination checkout.
- The follow-up Asset Forensic Audit passes extraction and preview generation.

A successful LFS upload alone is not final acceptance. The follow-up audit must also pass. Raw intake content remains quarantined and is not production-ready Unity content.
