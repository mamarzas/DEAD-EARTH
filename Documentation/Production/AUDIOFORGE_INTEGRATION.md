# AudioForge integration — DEAD-EARTH

**Integration branch:** `feature/audioforge-audio-stack`  
**Canonical Unity project:** repository root  
**Unity baseline:** `6000.7.1f1`

## What this integration changes

The runtime integration adds a persistent audio director with named buses, pooled 3D sources, distance attenuation, simple raycast occlusion, crossfaded music/ambience, manifest-driven clip loading, and legacy fallbacks. The existing `FieldAudio` remains the campaign-facing API, so mission code does not need to be rewritten.

Player footsteps now resolve a ground material/collider label instead of guessing the surface from world Z. The player and enemy paths share the new foley playback pool. Existing gameplay noise emission remains in the movement/AI systems; the audio director does not emit a second hearing event.

The player also receives `NeuroBodyAudio`. Its breathing and heartbeat loops read the existing `ActorEmbodiment.Physiology` snapshot and movement aim state. This layer intentionally contains breathing/heartbeat textures only; it does not fabricate spoken dialogue, character grunts, or pain acting.

## Companion import package

The complete AudioForge web-tool source and generated OGG library are supplied in the companion file `DEAD-EARTH_AUDIOFORGE_INTEGRATION.zip`. Extract it at the repository root. It contains:

- `Assets/Resources/Audio/DEAD-EARTH_AUDIO/`: 293 OGG design assets and the 456-entry `audio_manifest.json`.
- `Tools/AudioForge/`: the full React/TypeScript authoring tool, including catalog, procedural engine, recording store, views, export code, package manifests and README.
- `AUDIOFORGE_BUILD_REPORT.json` and `AUDIOFORGE_IMPORT_FA.md`: generation report and import notes.

The binary/audio payload is not duplicated in this source-only PR. The ZIP is the import payload to place into the repository; keep it with the project handoff until the imported files are committed. Existing `Assets/Resources/Audio/Ambience`, `Music`, `SFX`, and `Voice` assets are not overwritten or deleted.

## Asset and voice policy

The build generated 293 non-dialogue clips across Foley, body breathing/heartbeat, water, weather, nature, combat, machinery, interaction, Echo Trace, music, and UI. The generated OGG files were encoded from 48 kHz / 24-bit PCM masters using Vorbis quality 5 to reduce Android runtime storage.

The manifest contains 456 catalog slots. The 145 character VOICE slots are deliberately empty until real actor takes have been recorded, reviewed, and assigned. Eighteen pseudo-vocal injury/fatigue/recovery slots were also deliberately omitted: there are no synthetic words, grunts, groans, or pain reactions in this delivery. Do not treat a catalog slot as a playable asset until the file exists and the manifest path resolves.

The procedural clips are first-pass design prototypes, not final artist-approved sound. Review them in-game on target Android devices before replacing or approving any production sound.

## Validation boundary

- The source ZIP was inspected and the audio catalog was rendered locally: 293 OGG outputs, zero render failures.
- Static review was performed on the Unity C# integration.
- Unity Editor import/compile, EditMode/PlayMode tests, scene wiring, Android IL2CPP build, and physical-device listening/QA have not been run in this environment.
- The AudioForge Vite production build has not been verified here; after extraction run `npm ci` and `npm run build` inside `Tools/AudioForge`.

Treat the integration as a reviewable implementation branch, not as a verified release.
