# Dead Earth Archive Audit

## Integrity
- ZIP integrity check: PASSED.
- Reconstructed archive SHA-256: `2699285528f8080e08e9ba0f942e7d08e888645fc27c943c5de79dc3576b0408`.
- Archive size: 72,878,395 bytes.
- Entries: 1,607 total, including 124 directories.
- Files inspected in temporary extraction: 1,483.
- Extracted project files were NOT copied into the active Unity project. Only audit reports are committed.

## Correct interpretation of model-related entries
The earlier aggregate of 162 means **model-related paths**, not 162 usable Unity model payloads:
- 108 `.glb` paths, representing 54 model names duplicated across two FieldPlayer locations.
- 54 `.bytes.meta` metadata files.
- 0 `.bytes` payload files in the audited archive listing.

Therefore the Unity `Resources/Models/*.bytes` payloads are still missing from this archive snapshot. The GLB files belong to the FieldPlayer/web asset layout and are not drop-in replacements for Unity `.bytes` assets.

## Archive inventory highlights
- 56 C# files
- 5 assembly definition files
- 2 Unity scenes
- 3 prefabs
- 108 GLB paths (54 unique model names)
- 54 `.bytes.meta` files
- 231 JPG, 163 PNG, 339 OGG paths

See `extension-counts.txt`, `file-list.txt`, and `model-files.txt` for the complete generated inventories.
