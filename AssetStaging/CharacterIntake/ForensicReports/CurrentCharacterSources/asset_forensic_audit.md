# DEAD-EARTH Asset Forensic Audit

Source-package analysis only; not Unity, visual, legal or runtime approval.

## Summary

| Metric | Result |
|---|---:|
| topLevelFileCount | 3 |
| topLevelBytes | 2861872 |
| topLevelFormats | {".glb": 3} |
| extractedFileCount | 0 |
| extractedFormats | {} |
| zipCount | 0 |
| zipStatusCounts | {} |
| modelCount | 3 |
| modelFormatCounts | {"GLB": 3} |
| exactDuplicateHashGroups | 0 |
| checksumPass | 3 |
| checksumFail | 0 |
| checksumMissing | 0 |
| errors | 0 |
| usdCoreAvailable | False |

## Top-level files

| File | Bytes | SHA-256 | Checksum |
|---|---:|---|---|
| audit-source/MintAnimated.glb | 1327104 | 7ea3a18461b761e5dbadf9eefe5ed2fa6e289427ac49cc53ba0f1928349aff09 | PASS |
| audit-source/MintStatic.glb | 1170180 | a5e57c33f8f0347a049c4a62cb50afa330f6b2b7f7a6adece90824422b8ed2ae | PASS |
| audit-source/Tarin.glb | 364588 | 3e18ee2482b2e1839680043610e51ae2005acc2714f7f78355b97396c30ee5fc | PASS |

## ZIP extraction

| Archive | Depth | Members | Expanded bytes | Status |
|---|---:|---:|---:|---|

## 3D model records

| Model | Format | Meshes | Vertices/Points | Triangles | Materials | Images | UV | Skin/Bones | Animations |
|---|---|---:|---:|---:|---:|---:|---|---|---:|
| audit-source/MintAnimated.glb | GLB | 1 | 13488 | 19602 | 1 | 3 | {'TEXCOORD_0': 1} | [] | 0 |
| audit-source/MintStatic.glb | GLB | 1 | 12804 | 19622 | 1 | 3 | {'TEXCOORD_0': 1} | [] | 0 |
| audit-source/Tarin.glb | GLB | 1 | 11088 | 17914 | 1 | 3 | {'TEXCOORD_0': 1} | [] | 0 |

## Exact duplicate groups

No byte-identical duplicate members detected.

## Extraction / parsing errors

No extraction errors recorded.

## Acceptance boundary

- Hashes and package structure do not prove source safety or licence rights.
- GLB accessor counts, UV declarations, material channels and embedded image dimensions are static facts only.
- USDZ parsing depends on usd-core; without it, only the ZIP container is indexed.
- Visual realism, animation/deformation and material appearance require representative DCC/Unity review.
- Unity import, collision, LODs, prefab wiring, play-mode tests and Android profiling remain mandatory.
