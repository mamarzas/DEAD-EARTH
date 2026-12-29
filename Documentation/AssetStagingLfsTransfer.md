# DEAD-EARTH Git LFS payload transfer runbook

## Purpose

Transfer the 29 original source packages from the private `mamarzas/DEAD-EARTH-ASSET-STAGING` repository into the canonical `mamarzas/DEAD-EARTH` Git LFS store. The Git trees and pointer files are already present in the canonical repository; this workflow transfers the missing binary LFS objects only.

The expected package total is **1,642,106,429 bytes**. The workflow does not push Git branches, rewrite commit history, delete source files, or import any package into the Unity runtime.

## One-time credential setup

In the canonical repository, open **Settings → Secrets and variables → Actions → New repository secret**.

Create:

- **Name:** `STAGING_REPO_TOKEN`
- **Value:** a GitHub fine-grained personal access token restricted to the single private repository `mamarzas/DEAD-EARTH-ASSET-STAGING`, with **Contents: Read-only** permission.

Use a short expiration suitable for this one-time transfer. Do not put the token in source files, workflow inputs, issue comments, or chat messages. The destination write is performed by the workflow's repository-scoped `GITHUB_TOKEN`, which is limited to `mamarzas/DEAD-EARTH`.

## Execute

After this workflow is merged into `main` and the repository secret exists:

1. Open **Actions → Transfer DEAD-EARTH source LFS objects**.
2. Select **Run workflow** on branch `main`.

The workflow fetches all LFS objects reachable from the source refs, verifies the source manifest, pushes the LFS payloads to the canonical destination, fetches them back from the destination LFS endpoint, verifies all 29 destination SHA-256 checksums, and dispatches the canonical **DEAD-EARTH Asset Forensic Audit** workflow.

## Transfer execution record

The LFS payload transfer completed on **2026-12-29** through the canonical repository's authorized GitHub Codespace. The checked-in transfer task fetched the private source repository's 29 reachable LFS objects and then independently fetched and verified them against the canonical destination.

Verified transfer evidence:

- **29/29** Git LFS objects downloaded and hydrated.
- Exact aggregate payload size: **1,642,106,429 bytes**.
- **29/29 SHA-256** checks passed against the source manifest after destination hydration.
- Git refs, branches, tags, and commit history were not pushed or rewritten by the transfer.
- The private source repository and its files were left unchanged.
- The transfer script retained diagnostics under `/tmp/dead-earth-lfs-transfer.jgX98P` in the Codespace.

The transfer script could not dispatch the forensic workflow automatically because the Codespaces GitHub integration received HTTP 403 for the workflow-dispatch API. The workflow was then dispatched manually from GitHub Actions:

- **Workflow:** DEAD-EARTH Asset Forensic Audit
- **Run:** [52429881080](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52429881080)
- **Branch / commit:** `main` / `1d130c69ae8b5e5702245a2279ca1761290d2276`
- **Latest observed state while this runbook update was prepared:** queued; no audit job or artifact had yet been returned.

The transfer itself is verified, but forensic extraction and model-preview generation are a separate acceptance gate. Do not delete the private staging repository or treat the raw packages as runtime-integrated Unity assets until that audit succeeds and its report/previews are reviewed.

## CI restoration

The temporary pointer-only bootstrap has been removed in the follow-up CI restoration branch. All three Unity CI checkout stages request full Git LFS hydration again; the repository readiness validator is enabled for normal CI events; and the manual Unity EditMode/PlayMode plus Android-build job remains explicitly opt-in through `workflow_dispatch.run_unity_validation`. This restores the original validation controls without claiming that Unity licensing, Editor-generated project prerequisites, runtime tests, or Android device validation have passed.

## Acceptance criteria

Do not retire the private source repository until all of these are true:

- Destination checkout hydrates every package; no LFS pointer text remains in `AssetStaging/SourceAssets/`.
- Exactly 29 package files are present.
- The total file size is exactly 1,642,106,429 bytes.
- All 29 SHA-256 manifest checks pass in the destination checkout.
- The follow-up Asset Forensic Audit passes extraction and preview generation.

A successful LFS upload alone is not final acceptance. The follow-up audit must also pass. Raw intake content remains quarantined and is not production-ready Unity content.
