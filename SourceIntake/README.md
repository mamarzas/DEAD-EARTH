# Source intake — DEAD-EARTH

This directory is a **non-runtime quarantine/staging area** for uploaded source packages and loose assets.

## Canonical project boundary

The only active Unity project is the repository root: `Assets/`, `Packages/`, and `ProjectSettings/`.
Nothing in `SourceIntake/` is a Unity asset, approved production asset, scene dependency, or runtime dependency. Do not move files into `Assets/` merely to make them appear in the Project window.

## Intake layout

- `2026-12-25/Archives/` — original ZIP archives and split archive parts, kept byte-for-byte.
- `2026-12-25/Models/` — loose GLB candidates, kept byte-for-byte.
- `2026-12-25/Textures/` — loose PNG candidates, kept byte-for-byte.
- `2026-12-25/INTAKE_MANIFEST.json` — original/staged paths, byte sizes, Git blob hashes, and explicit review states.

## Required gates before promotion

1. Record creator, source URL, acquisition date, licence, attribution and redistribution permissions.
2. Preserve the original package; inspect archive entries before extraction. Reject path traversal, symlinks/special files, case-colliding paths, oversized entries, excessive compression ratios and duplicate normalized paths.
3. Extract only into a fresh isolated staging directory; record SHA-256 for every extracted file and preserve archive-to-file provenance.
4. Inspect model topology, transforms, scale, normals, UVs, skeleton/rig, material slots and texture references; inspect texture channel semantics and color space.
5. Validate target platform budgets and the project's pinned Unity/URP import behavior.
6. Let Unity generate missing `.meta` files and GUIDs. Never fabricate importer metadata.
7. Promote only approved assets to a documented `Assets/ArtSource/` source location, then build generated materials/prefabs/LODs/colliders through the project's approved pipeline.
8. Keep runtime connection, visual approval and Android performance/device verification as separate acceptance states.

All entries in this intake are currently `QUARANTINED_UNREVIEWED`; no licence, provenance, extraction safety, model quality, or runtime compatibility is implied.
