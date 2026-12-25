# Source intake — DEAD-EARTH

This directory is a **non-runtime quarantine/staging area** for uploaded source packages and loose assets.

## Canonical project boundary

The only active Unity project is the repository root: `Assets/`, `Packages/`, and `ProjectSettings/`.
Nothing in `SourceIntake/` is a runtime dependency or a scene placement.

## Current intake layout

- `2026-12-25/Archives/` — 20 original ZIP/split-archive files, kept byte-for-byte.
- `2026-12-25/Models/` — 2 unlicensed/unverified GLB candidates remain quarantined.
- `2026-12-25/Textures/` — 15 loose PNGs remain quarantined; 11 are associated by material/image names with `laser headphones.glb`, and 4 with `blacktail.glb`.
- `2026-12-25/INTAKE_MANIFEST.json` — all 40 original uploads, original/staged paths, sizes, Git blob hashes, source metadata, and review states.

Three GLBs with embedded Sketchfab CC-BY 4.0 attribution metadata have been promoted out of quarantine into domain-specific `Assets/ArtSource/` folders:
- Army Character 1 → `Assets/ArtSource/Characters/ExternalUnreviewed/ArmyCharacter1/`
- Satellite panel computer → `Assets/ArtSource/RedBay/Props/SatellitePanelComputer/`
- Rockets Gun → `Assets/ArtSource/Weapons/Candidates/RocketsGun/`

**The purpose-built BLACKTIDE Scout model also exists in the connected Creations3D workspace (model ID 3ceebz4plbPjduTH5IrB, 17,914 triangles, 1.82 m); its export metadata is available, but its binary is not staged in this repository. It is the primary character candidate to review before generic character uploads.

Promotion means source staging only.** None has been Unity-imported, prefab-baked, placed in a scene, connected to runtime, or approved for Android. The GLBs intentionally have no hand-authored `.meta` files; Unity must generate stable GUIDs when the pinned Editor imports them.

## Intake and promotion gates

1. Record creator, exact source URL, licence/version, attribution, acquisition path and redistribution rights.
2. Inspect archive central directories before extraction; reject path traversal, symlinks/special files, case-colliding paths, encrypted entries, oversized entries, excessive compression ratios and duplicate normalized paths.
3. Run CRC/integrity validation and inspect nested archives in isolation. This repository pass indexed top-level archive metadata only; CRC validation, nested extraction and malware scanning remain pending.
4. Preserve immutable originals and record Git blob SHA, byte size and SHA-256 for extracted files.
5. Inspect model topology, transforms, scale, normals, UVs, skeleton/rig, material slots, texture channel semantics and animation timing.
6. Validate target Android budgets, colliders and real geometry LODs.
7. Let Unity 6000.7.1f1 generate missing `.meta` files and GUIDs. Never fabricate importer metadata.
8. Promote approved sources to `Assets/ArtSource/`, then generate native prefabs/materials/LODs through the approved Editor pipeline.
9. Scene placement and runtime mapping are separate acceptance states; no filename alone implies a gameplay role.
10. For audio, require exact manifest resolution, 48 kHz source checks, audible start/end, click-free fades, verified loop seams, bus/spatial metadata and human listening.

Unlicensed, copyright-unclear, technically unsuitable, or role-unclear assets remain quarantined or blocked. No archive is wholesale-merged over the canonical Unity project.
