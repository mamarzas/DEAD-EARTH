# AudioForge integration — DEAD-EARTH

**Integration branch:** `feature/audioforge-audio-stack`  
**Canonical Unity project:** repository root  
**Unity baseline:** `6000.7.1f1`

## What this integration changes

The runtime integration adds a persistent audio director with named buses, pooled 3D and 2D sources, listener-relative 360-degree panning, distance attenuation, material-aware raycast occlusion, profile-based spectral rolloff, soft residual tails, crossfaded music/ambience, manifest-driven clip loading, and legacy fallbacks. The existing `FieldAudio` remains the campaign-facing API, so mission code does not need to be rewritten.

Player footsteps now resolve a ground material/collider label instead of guessing the surface from world Z. The player and enemy paths share the new foley playback pool. Existing gameplay noise emission remains in the movement/AI systems; the audio director does not emit a second hearing event.

The player also receives `NeuroBodyAudio`. Its breathing and heartbeat loops read the existing `ActorEmbodiment.Physiology` snapshot and movement aim state. This layer intentionally contains breathing/heartbeat textures only; it does not fabricate spoken dialogue, character grunts, or pain acting.

## Shared 360-degree acoustics

All `ActorEmbodiment` instances automatically receive `CharacterAudioEmitter` during `Bind`; this is not tied to Ajax, a faction, a particular enemy profile, or the `FieldActor` model name. Player weapons, enemy weapons/charge loops, actor impacts, footsteps and Echo Trace emit through a shared pooled runtime. New actor code can call `CharacterAudioEmitter.PlayOneShot`, `PlayClip`, or `PlaySource` instead of maintaining its own one-off spatial playback path.

World audio is emitted at the sound's world-space origin and listened to from the active `AudioListener` (normally the third-person camera). Unity's 3D panner follows listener yaw for left/right, front/back and rear positioning. If a spatializer/HRTF plugin is selected in Project Settings, the Director enables Unity's spatialize flag for the stronger headphone direction cues; without a plugin, Unity's built-in 3D panner remains the fallback.

### Occlusion and material transmission

`AudioAcousticPropagation` runs three small offset `RaycastNonAlloc` paths from listener to source. Up to two nearest blockers per path contribute transmission and a low-pass frequency. Repeated hard obstacles multiply attenuation. This is a lightweight real-time obstruction model, not a full wave/portal simulation or ray-traced reverb.

The resolver looks for `AudioAcousticSurface` on a collider or its parent first. Otherwise, it infers a conservative preset from Physic Material name, collider tag and object name:

| Surface | Approx. transmission | Low-pass |
|---|---:|---:|
| Concrete / brick / stone | 0.075 | 850 Hz |
| Metal | 0.09 | 1,050 Hz |
| Wood | 0.24 | 1,750 Hz |
| Glass / window | 0.38 | 2,850 Hz |
| Foliage / bush / grass | 0.76 | 6,800 Hz |
| Fabric / curtain | 0.58 | 4,200 Hz |

For reliable building acoustics, add `AudioAcousticSurface` to the principal wall/door/window collider or its parent, then configure its Transmission and LowPassHz for the actual construction. A solid concrete wall should be strongly attenuating; a closed wooden door should leak more sound; a glass window should pass more high frequencies. Avoid attaching the component to every tiny decoration.

### Sound-specific distance and end-of-clip shaping

Non-dialogue profiles use manual distance attenuation with a flat Unity rolloff curve, so the Director can apply its own frequency-dependent curve. Weapon transients begin losing high frequencies earlier and more aggressively than footsteps; impacts and interaction sounds use intermediate curves; machinery and environment beds remain broader; music is the softest profile and retains more high-frequency detail over distance.

The final 6% of a source's authored range is a dedicated near-silence tail. A non-dialogue clip also gets a short end-of-clip gain envelope and a low-pass sweep, with a very faint residual (about -60 dB linear gain scale is not claimed; the code uses 0.001 relative gain) up to its natural end. There is no abrupt early stop at the fade start. Distance tails only end at the configured maximum range. Dialogue and transcript-bearing Echo Trace playback are deliberately excluded from this custom spectral fade/near-silence effect.

The same typed stimulus classification (weapon, footstep, landing, impact) feeds enemy hearing. AI uses the same material transmission sample with category-specific weighting, so a nearby gunshot may still be detected through a barrier that masks a crouched footstep. This does not emit a second sound stimulus; it only changes what an AI listener can infer.

For Android performance, active sources are pooled; the acoustic query uses static NonAlloc hit buffers; spatial obstruction checks refresh every 0.14 seconds per playing source; the player-root lookup refreshes at 1-second intervals after the listener is available.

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
- Added PlayMode coverage for open-path transmission, concrete-wall attenuation/filtering, partial glass transmission, and generic per-actor emitter creation in `Assets/Tests/PlayMode/AudioAcousticPropagationTests.cs`.
- Unity Editor import/compile, EditMode/PlayMode tests, scene wiring, Android IL2CPP build, and physical-device listening/QA have not been run in this environment.
- The AudioForge Vite production build has not been verified here; after extraction run `npm ci` and `npm run build` inside `Tools/AudioForge`.

Treat the integration as a reviewable implementation branch, not as a verified release.
