# DEAD-EARTH — Physiological Audio Pack v1

**Target:** Chapter 01 / Red Bay / player-body audio layer  
**Unity baseline:** 6000.7.1f1  
**Payload:** 16 mono WAV assets, PCM24, 48 kHz  
**Runtime root:** Assets/Resources/Audio/DEAD-EARTH_AUDIO/PLAYER/

## What this closes

NeuroBodyAudio.cs references sixteen named clips through DeadEarthAudioDirector.LoadClip. Before this pack, those resource keys had no audio payload, so breathing, exertion, water-exit and heartbeat states were silent. This pack supplies the exact sixteen extensionless resource names expected by the existing script. It does not modify the C# runtime state machine, event routing, scenes, objectives, saves or audio bus definitions.

| Group | Count | Use |
|---|---:|---|
| Breathing loop beds | 7 | Calm nasal, post-run, aiming, stealth, combat panting, guarded chest-wound breath, environmental pressure |
| Breathing one-shots | 5 | Deep breath, sudden gasp, water-exit gasp, short cough, heavy-lift exhale |
| Heartbeat loops | 4 | 75 / 105 / 135 / 165 BPM state beds |
| **Total** | **16** | **12 breathing + 4 heartbeat** |

## Sound design and performance policy

These are internal, close-mic airflow and cardiovascular textures. They are not spoken dialogue or recorded actor performances. The generation uses original spectrally shaped stochastic noise and synthesized double-pulse transients. No words, phonemes, voiced grunts, groans, scream, pain acting or synthetic dialogue are included.

- Calm breathing uses a low-turbulence nasal spectrum with a relaxed inhale / longer exhale profile.
- Post-run and combat panting increase the rate, turbulent content and breath irregularity.
- Aiming and stealth reduce level and high-frequency energy to keep the player's breath restrained.
- Chest-wound breathing is shallow and guarded without adding a vocal pain reaction.
- Environmental-pressure breathing is darker and bandwidth-limited.
- Gasp, water exit, cough and heavy-lift cues are isolated non-looping one-shots with shaped attack and terminal cosine fade.
- Heartbeats use a double-pulse morphology: a primary low-mid chest thump followed by a quieter secondary thump. Loop lengths contain exactly twelve beat periods at the declared BPM. The loop-boundary sample pair is verified as exact zero.

The frequency centers in the airflow synthesis are broad spectral-shaping targets, not claims of measured human vocal formants or calibrated oscillator pitches. BPM values, by contrast, are deterministic period targets verified against sample duration.

## Signal format and mastering

- Source masters: mono, 48,000 Hz, PCM signed 24-bit WAV.
- Breath loops contain full-cycle counts and a 12 ms cosine seam guard.
- Heartbeat loops contain exactly 12 periods: duration = 12 × 60 / BPM (sample-quantized at 48 kHz).
- One-shots fade naturally to silence; no abrupt hard-stop ending.
- Loudness and true peak were measured using FFmpeg EBU R128 loudnorm. Mastering applies constant gain constrained by integrated LUFS and true peak; no compressor or limiter reshapes transients.
- All final true peaks are at or below -7.25 dBTP. No sample clipping is present.
- Every WAV has a SHA-256 checksum in the pack manifest and repository contract JSON.

## Unity installation

Source archive: https://d2ol7oe51mr4n9.cloudfront.net/user_3JtD94FKMKgTaCZUmE6EppR4DAv/b6d7be1d-68b9-4d70-add4-724f1f508152.zip

Run these Unity Editor menu commands:

1. DEAD-EARTH → Audio → Install Physiological Audio Pack v1
2. DEAD-EARTH → Audio → Validate Physiological Audio Pack v1

The installer only opens the sixteen whitelisted WAV entries. It validates the embedded pack manifest, all SHA-256 values, RIFF/WAVE structure, PCM24, mono, 48 kHz and duration/BPM invariants before writing. Files are installed to their exact Resources paths. Unknown existing files are preserved; mismatched WAV files or same-key OGG files stop installation instead of being overwritten. The AudioImporter is configured for Preserve Sample Rate, mono-preserving import, Vorbis and Compressed In Memory.

The runtime script sets the breathing and heartbeat AudioSources to looping behavior itself; loop semantics are not inferred from the file extension. No NeuroBodyAudio.cs modification is required. This PR also adds a stable Unity .meta file to the existing RedBayModularPropKitImporter.cs after the canonical structure audit identified that core Editor asset as missing metadata.

## Validation boundary

The archive is publicly reachable and has been uploaded/confirmed. All 16 files were inspected programmatically for hashes, sample rate, channels, PCM24 subtype and duration; heartbeat loop edges were checked for exact zero-to-zero continuity. Loudness/true peak measurements were captured.

Unity Editor compilation, import round-trip, actual Play Mode state transitions, subjective headphone/speaker listening, crossfade audibility, Android CPU/memory profiling and physical-device mix QA have **not** been executed here. These procedural assets are first-pass sound-design prototypes, not final actor-recorded or artist-approved recordings. Keep the PR in draft until the two Unity menu commands and gameplay listening QA pass.

## Repository-side materialization and source safety

A repository-side materializer is available at scripts/materialize_physiological_audio_pack.py. It reads the existing canonical contract JSON, verifies the embedded archive manifest against all sixteen checksum-pinned clips and the actual NeuroBodyAudio resource keys, validates the complete mono 48 kHz PCM24 RIFF/WAVE payloads, and only then stages and installs the sixteen exact Resources paths.

The importer is fail-closed:

- The archive is limited to 32 MiB; aggregate uncompressed data is limited to 32 MiB; each WAV is limited to 8 MiB.
- ZIP paths, duplicate entries, encryption, symlinks, CRC, format, sample count, duration and exact boundary samples are checked before writes.
- Heartbeat clips must contain twelve periods at their declared BPM; duration is checked against T = 12 × 60 / BPM at 48 kHz sample precision.
- SHA-256 and embedded manifest metadata must match both the repository contract and Unity Editor installer hashes.
- Existing WAVs are accepted only when their SHA-256 equals the canonical asset hash. Unknown/artist-authored WAVs, same-key OGGs and symlinked destination paths are rejected. The install is idempotent and removes newly-created files if a later commit step fails.
- The materializer does not create Unity .meta files or claim AudioImporter configuration. Unity 6000.7.1f1 remains the sole authority for Unity import metadata.

Run from the canonical repository root:

~~~bash
python scripts/materialize_physiological_audio_pack.py --project-root . --report .ci-artifacts/physiological-audio-materialization.json
python scripts/validate_physiological_audio_pack.py
~~~

After materialization, open the repository root in Unity 6000.7.1f1 and run both menu commands described above. The Editor installer now applies its canonical AudioImporter configuration even when all sixteen WAVs were already materialized before the Editor opened.

**Current integration boundary:** the source materializer, safety regression suite and importer reconfiguration are staged in a dedicated current-main draft PR. The sixteen binary WAV payloads are not yet claimed as installed in canonical main. Unity-generated .meta, actual AudioImporter round-trip, PlayMode state transitions, perceptual listening, Android mix/performance and device QA remain open.
