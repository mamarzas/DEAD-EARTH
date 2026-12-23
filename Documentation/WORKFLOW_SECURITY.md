# Import workflow safety policy

The workflows below can copy large archives or third-party assets into repository branches and create pull requests. They are intentionally manual-only:

- `.github/workflows/acquire-enemy-assets.yml`
- `.github/workflows/import-optimized-archive.yml`
- `.github/workflows/import-season-one-assets.yml`
- `.github/workflows/extract-uploaded-zip.yml`
- `.github/workflows/archive-audit-report.yml`

The standalone FieldPlayer prototype and its dedicated organization workflow have been retired. The remaining import workflows are manual-only. A change to a workflow definition is not authorization to run its import operation. These workflows therefore use `workflow_dispatch` rather than triggering when their own YAML file is pushed to `main`.

## Operational rules

1. Inspect the archive/source and its expected destination before dispatch.
2. Keep imports on a review branch. Do not merge an archive over the canonical Unity root.
3. Preserve the root Unity project as the only canonical game project. Treat nested project copies and `IMPORT_EXTRACTED/` as historical material.
4. Keep write permissions limited to workflows that genuinely create branches or pull requests.
5. Use `--force-with-lease` rather than unconditional force-push when a branch update is unavoidable.

## Remaining hardening work

Manual-only dispatch prevents accidental execution, but it does not make an archive trustworthy. Before accepting untrusted archives, extraction should additionally enforce:

- rejection of symbolic links and special filesystem entries;
- maximum entry count, individual uncompressed file size, total uncompressed size and compression ratio;
- duplicate/case-colliding normalized paths;
- extraction into a fresh staging directory followed by a reviewed merge;
- provenance and checksum records for every imported binary.

The existing path traversal checks are useful but are not a complete archive security boundary. Do not treat this policy note as proof that all import scripts already implement every control above.
