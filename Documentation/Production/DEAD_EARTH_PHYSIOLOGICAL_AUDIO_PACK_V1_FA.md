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

## وضعیت materialization در Repository — ۲۹ دسامبر ۲۰۲۶

۱۶ WAV این بسته اکنون در مسیرهای دقیق PLAYER/BREATHING/ و PLAYER/HEARTBEAT/ قرار دارند. در اجرای نهایی CI، هر ۱۶ فایل موجود با checksum، mono PCM24، نرخ 48 kHz و مدت قراردادی تطبیق داشتند؛ گزارش idempotence نتیجهٔ installed=0, alreadyCurrent=16 را ثبت کرد.

یک اصلاح ضروری در Unity Editor installer نیز انجام شد: اگر WAVها از قبل توسط materializer در Repository باشند، شاخهٔ «همهٔ فایل‌ها موجودند» اکنون ابتدا AssetDatabase.Refresh، سپس ConfigureImporters() و دوباره Refresh را اجرا می‌کند و بعد ValidateImportedAssets() را صدا می‌زند. بنابراین نصب اولیهٔ Editor نباید به‌خاطر وجود فایل‌های پیش‌ماده‌سازی‌شده، تنظیمات AudioImporter را رد کند.

Workflow مشترک فصل اول در run موفق 52436135072 گزارش PASS ساخت. در همان اجرا، شش SFX بستهٔ Red Bay هم وارد شدند. audio_manifest.json اکنون 137 شناسه دارد؛ 135 فایل صوتی موجودند و دو فایل Editor-generated دیگر هنوز باقی‌اند.

### مرز تأیید Unity

WAVها در Git و Resources آماده‌اند، اما Unity Editor به این ChatGPT session متصل نیست. بنابراین Unity .meta، import واقعی AudioClip، تنظیمات AudioImporter، اجرای state transitionها و crossfadeها در Play Mode، listening QA و Android device mix/performance هنوز تأیید نشده‌اند.

Audit ساختار پروژه در همین وضعیت 72 payload را برای تولید/بازبینی .meta توسط Unity Editor گزارش می‌کند. همچنین Packages/packages-lock.json و ProjectSettings/ProjectSettings.asset باید توسط Unity 6000.7.1f1 ساخته شوند؛ هیچ‌کدام نباید دستی جعل شوند. این دو مانع باعث می‌شوند Unity Tests و Android build هنوز Ready اعلام نشوند.

این فایل‌ها و materializer فقط prototype source را وارد می‌کنند؛ تأیید نهایی هنری/شنیداری و جایگزینی با ضبط actor/performance نهایی، در صورت نیاز Lore و کارگردانی صوتی، همچنان QA جداگانه می‌خواهد.
