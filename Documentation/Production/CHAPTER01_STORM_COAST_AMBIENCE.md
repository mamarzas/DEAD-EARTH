# Chapter 01 — Storm Coast Ambience

Two original instrumental candidates were generated with Suno v6-mini and filed in the private DEAD-EARTH Suno workspace.

| Candidate | Duration | BPM / key | Intended in-game window | Source |
|---|---:|---|---|---|
| A — Morning Coast | 60.00 s | 74.8 / D minor | Morning, normalized world time 0.28–0.48 | https://suno.com/song/71293bee-776d-4f6d-b618-b15d99538a2e |
| B — Late Coast | 54.36 s | 65.6 / C minor | Later day, normalized world time 0.62–0.82 | https://suno.com/song/71db2208-7900-4bdf-a80e-ad7a9dbcf8f6 |

## Brief
Cold storm-battered northern coast after a crash; distant surf and wind, sparse bowed-metal drones, restrained low strings, muted sub-bass and a damaged-radio tonal motif. No vocals, no heroic trailer swells, and no strong percussion groove.

## Runtime integration
- `Chapter01AmbienceDirector` schedules candidate A in the morning window and candidate B in the later-day window using `DayNightCycle.TimeOfDay`.
- Each bed plays once per in-game day and is intentionally non-looping.
- The director fades in over 2 seconds and fades the final 7 seconds to silence. The fade is performed by the runtime AudioSource envelope, so the player never hears a hard file-end cutoff.
- The director reads `GameSettingsService.Current.ambienceVolume`; master volume remains controlled by the existing settings service.
- Inspector wiring required: one AudioSource, the Chapter 01 DayNightCycle, and the two imported AudioClips. Do not attach this director to Ajax or alter Ajax assets.

## Source and approval status
- Both Suno generations are complete and private.
- Suno currently reports 7 download credits remaining. Each MP3 export requires one credit; no download was authorized or performed in this pass.
- Therefore the runtime director and schedule are committed as integration code, but the actual MP3 files are not yet in the repository and the AudioClip fields remain to be assigned after the user approves the two-credit export.
- No human listening approval, final loudness normalization, Android loop/streaming test, Unity import, or device QA is claimed.

## Acceptance gates
1. Authorize the two MP3 exports (one Suno download credit per candidate), then inspect and process both files.
2. Import both as Unity AudioClips with Android-appropriate compression/load settings.
3. Assign the clips and DayNightCycle in the Chapter 01 scene.
4. Verify the 2-second fade-in, 7-second tail fade, morning/later-day scheduling, pause behavior, and ambience-volume setting in Unity.
5. Check clipping, perceived loudness, masking against wind/radio/dialogue, memory footprint and playback on Android.
