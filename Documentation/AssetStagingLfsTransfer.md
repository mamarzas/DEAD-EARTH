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

## Temporary CI bootstrap guard

Until the LFS transfer and follow-up forensic audit meet the acceptance criteria below, Unity CI on `main` intentionally checks out Git LFS pointer files without hydrating missing payloads. The repository-readiness gate and gated Unity runtime validation are temporarily suppressed on `main`; source-level Python audits and Roslyn syntax validation remain enabled. This prevents the known-missing LFS payloads from breaking every push while the transfer is pending.

This is not a production-readiness pass. After the transfer succeeds and the forensic audit confirms all 29 payloads, a follow-up PR must remove the temporary `main` bootstrap conditions, restore normal LFS hydration and re-enable the readiness/Unity gates. Do not close the migration effort before that cleanup PR is merged and a fresh `main` CI run confirms LFS hydration.

## Acceptance criteria

Do not retire the private source repository until all of these are true:

- Destination checkout hydrates every package; no LFS pointer text remains in `AssetStaging/SourceAssets/`.
- Exactly 29 package files are present.
- The total file size is exactly 1,642,106,429 bytes.
- All 29 SHA-256 manifest checks pass in the destination checkout.
- The follow-up Asset Forensic Audit passes extraction and preview generation.

A successful LFS upload alone is not final acceptance. The follow-up audit must also pass. Raw intake content remains quarantined and is not production-ready Unity content.
