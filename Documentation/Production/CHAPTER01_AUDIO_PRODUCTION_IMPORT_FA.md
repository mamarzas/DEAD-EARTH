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

## Definitive ending revisions (2026-12-25)

The original two score beds had an unresolved sustained chord and an ambient fade, with no decisive cadence. Both were extended from their original source and joined into full-length revisions. Two endings per cue were generated; the selected variants were listened to, and the complete joined tracks were checked again.

| Cue | Final joined clip | Duration | Measured tempo / key | Ending QA |
|---|---|---:|---|---|
| Three Impulses | `74705be5-1be5-4f34-857b-f8af91687f5a` | 67.24 s | 73.7 BPM, 4/4, A♭ minor | 9/10; decisive resolved finish, smooth decay to silence; no vocal, clipping or sudden transient reported. |
| Blacktide Pressure | `b39a7481-538a-452f-b27f-947e2e328155` | 59.96 s | 75 BPM, 4/4, A♭ minor | 9/10; decisive resolved finish, graceful decay; no vocal, clipping or sudden transient reported. |

The accepted Three Impulses ending is extension take `5f378318-9074-4447-8800-ddb547d4724f`; the accepted Blacktide ending is `0177971e-1d83-4026-870e-8cff8edec055`. The rejected Three Impulses take `24ae3994-53ba-4e16-84e5-19fba355a5c9` retained unresolved harmony (6/10). The alternate Blacktide take `571c19d5-5f99-451d-8d93-912f5a0690f1` also passed ending QA but was not selected.

These are now complete one-shot / scene-ending music cues, **not seamless gameplay loops**. Their final endings were independently listened to; the analysis model reports the timings and key above. This is not a substitute for a mastered PCM/WAV export, LUFS/true-peak metering, spectral review, or Unity/device playback. The joined audio is in the Suno library and has not yet been downloaded or imported into the repository.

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
