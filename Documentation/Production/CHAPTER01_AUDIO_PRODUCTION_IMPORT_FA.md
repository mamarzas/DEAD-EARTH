# Chapter 01 Audio Production and Runtime Import

**Project:** DEAD-EARTH  
**Target:** Unity 6000.7.1f1 / URP 17.7 / Android  
**Base inspected:** `2256388bcea2be97db8485880ece72ff723577e1`  
**Scope:** Red Bay one-shot SFX, player breathing/heartbeat, and two Chapter 01 score beds.

## Runtime baseline

The project already contains the shared `DeadEarthAudioDirector`, 17 semantic audio buses, pooled spatial voices, radio filtering, distance attenuation, acoustic occlusion and DSP-time fades. `NeuroBodyAudio` drives player breathing and heartbeat from fatigue, movement, stress, health, aiming and submersion.

The canonical manifest contains **137 unique audio events** at a 48 kHz delivery target. At the inspected base commit, 129 referenced audio files are present and these eight are missing:

| Manifest ID | Resource path | Bus | State |
|---|---|---|---|
| `et_echo_trace_pulse` | `SFX/Generated/DE_EchoTrace_Pulse` | ECHO_TRACE | Existing verified-pack installer |
| `et_radio_carrier_lost` | `SFX/Generated/DE_Radio_CarrierLost` | ECHO_TRACE | Existing verified-pack installer |
| `et_three_impulse` | `SFX/Generated/DE_ThreeImpulse_Signal` | ECHO_TRACE | Existing verified-pack installer |
| `int_evidence_seal` | `SFX/Generated/DE_Evidence_Seal` | INTERACTION | Existing verified-pack installer |
| `m_quarantine_gate` | `SFX/Generated/DE_Quarantine_Gate` | MACHINERY | Existing verified-pack installer |
| `m_relay_power_on` | `SFX/Generated/DE_Relay_PowerOn` | MACHINERY | Existing verified-pack installer |
| `mus_blacktide_pressure` | `Music/Blacktide_Pressure` | MUSIC | Generated candidate selected; binary import pending |
| `mus_three_impulses` | `Music/Three_Impulses` | MUSIC | Generated candidate selected; binary import pending |

Do not count the two music entries as installed until their downloaded files exist at the manifest paths and Unity import validation passes.

## One-command Editor entry point

This branch adds:

- `Assets/Editor/Chapter01AudioProductionInstaller.cs`
- `Assets/Editor/Chapter01AudioProductionInstaller.cs.meta`

Unity menu:

`DEAD-EARTH → Audio → Install Chapter 01 Audio Packs`

This calls the two existing package installers:

1. `RedBayGeneratedSfxInstaller.Install()` — six event-specific interaction/machinery/radio one-shots.
2. `PhysiologicalAudioPackInstaller.Install()` — 12 breathing/gasp/exertion clips and four heart-rate loops.

Validation menu:

`DEAD-EARTH → Audio → Validate Chapter 01 Audio Packs`

This calls both existing validation routines. They write their own JSON reports:

- `Documentation/Production/Reports/RedBayGeneratedSfxInstallReport.json`
- `Documentation/Production/Reports/PhysiologicalAudioInstallReport.json`

The installers download their pinned archives from their embedded HTTPS URLs, verify allow-listed content and SHA-256 values, check PCM metadata and durations, configure Unity import settings, and protect unrelated existing assets. The Red Bay installer only offers replacement for recognized procedural mono fallback signatures; unknown mismatches are preserved and treated as errors.

## Red Bay SFX authoring targets

The six one-shots represent:

- Echo Trace single diagnostic pulse
- Three-impulse evidence signal
- VHF carrier loss
- Evidence pouch tamper seal
- Quarantine sliding gate
- Coastal relay power-on

The supplied master package is described as WAV PCM16, stereo, 48 kHz, approximately 4.0002 s, with a 200 ms final fade. Documented mastering targets range from -21.7 to -16.5 LUFS integrated and -7.1 to -2.0 dBFS true peak. These are the package's reported measurements, not a new independent measurement in this branch.

## Player physiology

The existing installer has 16 checksum-pinned assets and an expected 48 kHz mono PCM24 source profile. Heartbeat loop targets are 75, 105, 135 and 165 BPM. The pinned clip durations in the installer correspond to **12 beats (three bars in 4/4)**:

`duration = 12 × 60 / BPM`

Examples: `12 × 60 / 75 = 9.6 s`; `12 × 60 / 105 ≈ 6.857143 s`; `12 × 60 / 135 ≈ 5.333333 s`; `12 × 60 / 165 ≈ 4.363636 s`. The installer's checksum-pinned durations and embedded manifest remain authoritative.

## Generated Chapter 01 music candidates

Two instrumental tracks were generated specifically for Red Bay / Blacktide use, then auditioned and measured:

| Role | Selected Suno clip | Duration | Measured tempo/key | Listening decision |
|---|---|---:|---|---|
| Three Impulses | `8b725997-d6d4-42aa-8526-e1c0bec0cf5a` | 59.56 s | 74.8 BPM, 4/4, A♭ minor | Preferred of two takes; no voice/clipping heard; -14.9 LUFS estimate, peak about -0.5 dBFS. Ending decays, so not a seamless loop without edit/crossfade. |
| Blacktide Pressure | `2759af7c-89d2-4430-8aeb-dce0b7170309` | 58.76 s | 75 BPM, 4/4, A♭ minor | Preferred of two takes; no voice/clipping heard; -15.0 LUFS estimate, peak about -2.3 dBFS. The ending sounds plausibly joinable to the opening, but phase-matched seamless looping is not verified. |

The model's actual instruments differ somewhat from the prompt intention, and the measured key differs from the requested key. The runtime content must be judged by the delivered audio, not by the text prompt. These recordings have not yet been downloaded into the Unity repository in this branch. WAV download is unavailable on the current Suno plan; MP3 download requires explicit use of two download credits. Do not bypass the credit gate.

Recommended import targets remain the exact manifest resource paths. Before enabling loops, create and audition a real loop edit or verify crossfade boundaries in the final WAV/OGG; the prompt's loop instruction alone is not proof of a seamless loop. Use 48 kHz PCM for the mastering source and Unity Vorbis for compressed runtime delivery, with preserved sample rate and mono-compatible low end.

## Corrective music pass: distinct modes, gradual envelopes and runtime timing

The earlier Suno extensions are **superseded**. They improved the fade at the end, but retained an abrupt-feeling opening and the same tonal/tempo family. They are not the current production candidates.

Two replacement cues were authored note-by-note, rendered as sample-based orchestral/electronic arrangements, mastered to 48 kHz stereo PCM24, and encoded as 48 kHz stereo OGG Vorbis q7. Each has a long encoded intro envelope and a separate final fade; neither clip loops.

| Cue | Musical identity | Runtime duration | Encoded fade-in | Encoded fade-out | Role |
|---|---|---:|---:|---:|---|
| Three Impulses | D Dorian, 68 BPM, 5/4 | 88.235 s | 15.5 s | 14.0 s | Title/menu investigation and analogue evidence motif |
| Blacktide Pressure | F-sharp Phrygian, 96 BPM, 7/8 grouped 4+3 | 87.500 s | 13.5 s | 14.0 s | Quiet but oppressive Blacktide threat in Echo Trace |

The musical identity is deliberately separated on multiple axes: tonic/mode, tempo, meter, groove, register, orchestration and motif. D Dorian uses restrained piano/cello/strings and a sparse three-impact vibraphone signal. F-sharp Phrygian uses low contrabass/cello, a semitone Phrygian tension figure, synth strings and sparse industrial/percussive punctuation. They do not share a reference audio or generation seed.

### Fixed game playback schedule

The manifest now controls loop, startDelaySeconds and transitionSeconds for these cue IDs. DeadEarthAudioDirector reads those fields, uses AudioSource.PlayScheduled against AudioSettings.dspTime, and crossfades with an equal-power envelope. A FieldAudio session token makes repeated Score() calls idempotent so a completed one-shot cannot unexpectedly restart every frame.

| Cue ID | Trigger | DSP start delay | Runtime transition | Loop |
|---|---|---:|---:|---|
| mus_three_impulses | TitleConsole.Draw opens title/menu score | 0.85 s | 9.0 s | No |
| mus_blacktide_pressure | QuietLanding.Trace() opens after scanner/evidence cue | 0.85 s | 9.0 s | No |

The source assets already contain their 13.5–15.5 s fades, so the runtime crossfade is a separate scene-transition envelope, not a substitute for the authored opening. When a subsequent cue is requested, the outgoing cue is crossfaded by the new request; the one-shot also reaches its own encoded fade-to-silence if no transition occurs. Neither music asset is loopable and the manifest now explicitly prevents looping.

Until the production OGG files are imported, the manifest routes these two events to the existing `mus_menu` and `mus_suspense` resources. These are temporary compatibility fallbacks only; they preserve audible playback but are not substitutes for the approved final score assets.

### Binary asset delivery and verification

The two ready-to-import OGG files and lossless WAV masters are in the separately delivered DEAD_EARTH_Chapter01_Music_Rework.zip package. The manifest resolves paths relative to `Assets/Resources/Audio/`; therefore copy the two OGG files into:

- Assets/Resources/Audio/Music/Three_Impulses.ogg
- Assets/Resources/Audio/Music/Blacktide_Pressure.ogg

The package also contains the authored cue schedule, SHA-256 checksums, measured OGG container metadata, source rendering script and Persian production notes. Integrated loudness is calibrated to approximately -20.0 LUFS per cue. Measured true peak is -7.91 dBTP for Three Impulses and -7.64 dBTP for Blacktide Pressure; sample peaks are approximately -8.03 and -7.67 dBFS respectively. The first and last 0.5-second RMS windows are close to digital silence, with a gradual monotonic envelope across the intro/outro. The exact values and file hashes are in production_report.json.

**Production limitation:** these are original note-level compositions rendered through the installed TimGM6mb SoundFont using FluidSynth. They are controlled, distinct sample-based score cues—not a claim of bespoke live orchestral recording or final AAA mastering. They still require target-project audition, Android device listening and final mix sign-off.

## Required Unity-side QA gate

This source change supplies a menu wrapper only. To complete the asset import locally:

1. Open the canonical Unity project in Unity 6000.7.1f1 with network access.
2. Run `DEAD-EARTH → Audio → Install Chapter 01 Audio Packs`.
3. If the Red Bay installer asks to replace the six recognized procedural fallbacks, review the displayed list and choose the intended action.
4. Run `DEAD-EARTH → Audio → Validate Chapter 01 Audio Packs`.
5. Inspect both JSON reports and confirm all 22 package clips have valid Resource paths, checksums, durations, channel counts and importer settings.
6. Add the two selected music files at the manifest paths only after download, loudness/headroom review, loop-boundary edit and checksum registration.
7. Run the repository audio validator, Unity EditMode/PlayMode checks, then Android ARM64 IL2CPP profiling and device listening tests.

No Unity Editor compile, asset import, PlayMode test, Android build or hardware listening test was run by this GitHub-only change. Do not mark those gates green until executed.
