# Ajax Medium and Audio Production Import Record

Date: 2026-12-22

## Ajax Medium source

The user supplied `Ajax_new.zip`. Its intended medium-tier source is:

- Archive member: `public/models/soldier_lite.glb`
- Intended canonical asset name: `AjaxMedium`
- Format: binary glTF 2.0
- File size: 5,592,472 bytes
- SHA-256: `578938060bf9e90b7f99323ebf93273583cf4cd57c3a9f3affb7eeab205dd1df`
- Parsed structure: 7 meshes, 60 nodes, 1 skin, 7 materials, 2 animations.

The archive also contains a React/Vite preview application. That application is not a Unity runtime dependency and must not be copied into the game.

### Required Unity destination

The runtime loader added in the Ajax quality-tier change resolves native prefabs from:

`Assets/Resources/Models/Imported/Characters/AjaxMedium.prefab`

The GLB source should be retained separately as an immutable import source, for example:

`Assets/Art/Characters/Ajax/Source/AjaxMedium.glb`

After importing with the project's supported glTF importer, create the native prefab named exactly `AjaxMedium` under the Resources path above. Do not overwrite the original `Ajax.prefab`, its source, or any existing .bytes payload. Keep the two animation clips and the single skin during import. Confirm materials, textures, rig/avatar, animation playback, weapon mount, tattoos, face, clothing and equipment before making this tier the default for Balanced.

### Current transfer status

This record is not the binary GLB. The archive's model has been inspected locally and its identity/hash recorded, but the binary has not yet been committed to the Git repository and no Unity prefab has been generated. The GitHub file-write connector available in this session accepts UTF-8/base64 text blobs but has no local-file streaming or release-asset upload operation; transferring a 5.59 MB binary through the text-only tool path is not reliable. Do not treat this documentation commit as the model import.

## Audio production brief

The user supplied `dead-earth-audio-production-brief.zip`, containing a self-contained Persian HTML production brief and procedural audio generator. It is an authoring source, not a finished Unity audio bank.

The source catalog contains 328 entries across 12 groups:

| Group | Entries |
|---|---:|
| PLAYER | 15 |
| FOLEY | 84 |
| WATER | 26 |
| WEATHER | 25 |
| NATURE | 15 |
| COMBAT | 55 |
| MACHINERY | 36 |
| AMBIENCE | 11 |
| INTERACTION | 26 |
| ECHO_TRACE | 16 |
| UI | 16 |
| MUSIC | 3 |
| **Total** | **328** |

The brief's intended output is 48 kHz / 24-bit WAV, followed by a separate OGG conversion/import step. It does not provide recorded human voice performances or animal recordings; enemy spoken callouts are not present.

### Partial generation experiment

A local generation attempt produced 105 WAV files (approximately 58 MB) before execution stalled on computationally expensive procedural generators. The full catalog is estimated by the source durations/channels to produce roughly 0.463 GB of WAV output. The partial set is not a complete or approved pack, and it has not been committed or connected to runtime. It must not be represented as the 328-entry bank.

### Correct Unity integration target

Generated/imported audio should live below:

`Assets/Resources/Audio/DEAD-EARTH_AUDIO/`

The runtime manifest should be:

`Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json`

Do not copy the HTML authoring page into Resources or treat its JavaScript as runtime audio. Build the manifest from verified output files, with unique IDs, Resources-relative paths, bus, loop, spatial flag and distance metadata. Convert WAV to OGG only after validating duration, sample rate, channel count, clipping and audible output. Keep existing legacy OGG assets and fallback routing intact.

### Known project gaps to preserve

- The existing 41 spoken VO clips are synthetic TTS, not final actor performances.
- The 3 intentional caption-only Comms entries remain caption-only.
- No animal recordings are supplied by this brief.
- The existing physiological breathing/heartbeat implementation has missing source assets; only use generated PLAYER assets after their content and loop quality are verified.
- Enemy spoken callouts remain unassigned until actual actor VO exists.
- Audio occlusion, mix, spatialization and Android performance require Unity runtime/device QA.

## Completion gates

This import is complete only when:
1. The AjaxMedium GLB binary is present in the repository with the SHA-256 above.
2. Unity imports it and creates `AjaxMedium.prefab` at the canonical Resources path.
3. The visual identity and both clips are inspected in Unity; no original Ajax asset is replaced.
4. The complete audio catalog has verified outputs or explicitly documented exclusions.
5. The generated audio manifest resolves every imported asset, and no placeholder path is counted as a real clip.
6. Unity EditMode/PlayMode, audio playback/mix checks and Android device QA pass.

Until then, keep the PR draft and describe only the source-level work as complete.
