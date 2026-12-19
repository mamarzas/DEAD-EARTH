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
- The fade envelope is driven by `AudioSettings.dspTime`, not frame delta.
- Fade-in is 2 seconds. Tail fade begins exactly 7 seconds before the encoded clip end and reaches digital silence 1 second before the encoded end (a 6-second fade for clips longer than 7 seconds). AudioSource is stopped at that silence point; the last encoded second is never played.
- If a clip is shorter than the fade lead, the envelope safely clamps to the available duration.
- The director reads `GameSettingsService.Current.ambienceVolume`.
- Inspector wiring required: one AudioSource, the Chapter 01 DayNightCycle, and the two imported AudioClips. Do not attach this director to Ajax or alter Ajax assets.

## Source and approval status
- Both Suno generations were previously confirmed complete.
- In this pass, candidate B could still be retrieved from Suno; candidate A returned `audio not found` / `invalid_asset`. A fresh MP3 URL was obtained for B, but the execution environment could not fetch the signed S3 URL (network DNS unavailable), so no binary audio file was imported or committed.
- No Suno download credit was spent by the failed retrieval/download attempt.
- The Unity runtime fade code and this handoff document are committed. The MP3s are not yet in the repository and AudioClip fields remain unassigned.
- No Unity Editor compile, scene wiring, Play Mode, Android build, listening approval, loudness normalization, or device QA is claimed.

## Acceptance gates
1. Restore/export candidate A and export candidate B as MP3s, then place both files in `Assets/Audio/Ambience/Chapter01/`.
2. Inspect both files and verify duration/codec; process any source-level tail if needed (runtime envelope already guarantees the final second is silent).
3. Import both as Unity AudioClips with Android-appropriate compression/load settings.
4. Assign the clips and DayNightCycle in the Chapter 01 scene.
5. Verify the 2-second fade-in, fade beginning at T-7s, digital silence by T-1s, schedule windows, pause behavior, and ambience-volume setting in Unity.
6. Check clipping, perceived loudness, masking against wind/radio/dialogue, memory footprint and playback on Android.
