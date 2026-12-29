# Ajax + NAIS controlled integration

Date: 2026-12-30  
Unity target: 6000.7.1f1 / URP 17.7.0 / Android / offline  
Integration branch: `integration/ajax-audio-2026-12-30`  
Source PRs: #162 (`06655695ad525f7eed55060cc9a3666c9ec1ebb7`) and #163 (`c2f9cd5d98de4b8f1f3668bcb413c02ea7f4c25d`)  
Integration model: true two-parent Git merge; source PRs remain open Draft.

## Architecture preserved

The integrated chain is `ThirdPersonExplorer / CharacterController → FieldActor → ActorEmbodiment → ActorNeuroMotorSystem`.

Footfalls use `ThirdPersonExplorer.Stepped → FieldActor.OnMovementStepped → NaisFootContactSampler → FieldData.FieldAudio.Footfall → DeadEarthAudioDirector`. The sampled contact is shared by Foley placement, surface lookup and the single `PerceptionNoiseBus.Emit` call. Landing remains a separate event; the existing enemy perception owners remain authoritative.

Reload uses `WeaponController.ReloadRoutine → ReloadStarted → FieldActor animation state → NaisTemporalMath marker prediction → NaisTemporalAudioScheduler → DeadEarthAudioDirector`. One injury/fatigue-adjusted duration, quantized to 0.01 seconds, drives `WaitForSeconds`, `ReloadProgress`, Animator/Legacy Animation playback rate and the predicted 2% animation-phase cue. DSP timestamps remain double-precision absolute `AudioSettings.dspTime` values.

## Conflict resolution

- `FieldActor.cs`: retained Ajax-specific Action mapping, weapon-aware pistol/rifle clip routing, neuromotor reload progress, continuous locomotion playback-rate updates and fire action. Added NAIS physical footstep sampling and phase-scheduled reload audio. Missing/invalid animation states use an immediate safe Foley fallback.
- `ActorEmbodiment.cs`: merged Ajax's neuromotor/AimStability outputs with NAIS semantic foot accessors. No second anatomy or physiology owner was introduced.
- `WeaponController.cs`: retained Ajax reload start timestamp/progress and ballistic AimStability transfer while adopting NAIS centisecond-quantized reload duration, deferred reload sound and canonical DSP scheduling.
- `.github/workflows/unity-ci.yml`: enabled this integration branch in the Editor-validation allowlist. The missing-license gate remains fail-closed.

## Engineering boundaries

- No package or runtime dependency was added.
- `Animator.applyRootMotion` remains disabled. `ThirdPersonExplorer` retains CharacterController movement ownership.
- Footstep loudness and physiology energy coefficients are bounded relative gameplay proxies, not measured SPL calibration or clinical biomechanics.
- `TryPredictOneShotMarkerDspTime` predicts a 2% phase point on a non-looping reload clip without wrapping a passed marker into another cycle. Playback rate is converted into the DSP clock domain, including Time.timeScale and Animator UnscaledTime mode. It is not an authored Animation Event.
- DSP telemetry observed through `AudioSource.isPlaying` is frame-quantized diagnostic evidence, not hardware sample-onset measurement.
- The current content bank still has a generic reload cue; dedicated magazine-removal/insertion and bolt/charging-handle Foley have not been authored.
- Weapon grip markers and support-hand IK remain deferred until genuine calibrated marker transforms are authored on weapon prefabs.
- Ajax source rig remains 24 joints without finger bones; no synthetic finger joints are claimed. Mixed skin/cloth/gear material still blocks safe full-slot SkinSSS assignment.

## Validation boundary

Repository Python contracts, Roslyn syntax and static workflows must run on this merge commit. Unity semantic compilation, EditMode/PlayMode, generated Ajax Humanoid candidate promotion, Android IL2CPP, target-device performance and audio-loopback timing remain hard production gates. The Unity CI workflow deliberately fails its gated promotion stage when `UNITY_LICENSE` is absent.

## Review checklist

1. Confirm a single footstep path produces one acoustic stimulus at the physical contact position.
2. Confirm quadruped all-four-paw sampling and humanoid semantic foot selection.
3. Confirm one quantized reload duration controls weapon gameplay, animation and reload audio phase.
4. Confirm fallback paths retain audible feedback if the expected animation state is missing.
5. Keep original PRs #162 and #163 open Draft until this branch passes licensed Unity/device QA.


## Follow-up hardening — 2026-12-30

A source-level integration audit found an overlapping duplicate Animator branch left by the two-way merge in `FieldActor.Update`. The branch redeclared `animatorState` and contained two competing reload-cue paths. It has been reduced to one authoritative Animator path:
- Ajax locomotion playback remains continuously driven by `CharacterAnimationTuning.CalculatePlaybackRate`.
- Ajax reload playback still derives from the exact `Weapon.ReloadDurationSeconds` transaction.
- NAIS predicts only one reload cue target from the live Reload state and schedules through the existing DSP scheduler.
- Missing/non-Reload states fall back to the earliest scheduler-owned cue rather than leaving `reloadCuePending` stuck.

A second lifecycle gap was closed in `WeaponController`: the exact pooled AudioSource and clip returned by the NAIS scheduler are retained while a reload is pending. Re-equipping/reconfiguring the weapon, disabling the controller, or invalidating the weapon cancels that voice through `NaisTemporalAudioScheduler.Cancel`, which is guarded by expected clip and owner identity. Successful reload completion releases the tracking reference without truncating the natural sound tail.

Regression coverage now includes:
- one Animator-state resolution and one Animator-side DSP phase prediction block;
- preservation of continuously updated Ajax locomotion cadence and shared reload duration;
- cancellation of the owned scheduled reload voice on interruption/reconfigure/disable.

The integration checks are run as part of the repository-wide Python test discovery and the Ajax source-validation workflow. A green run on the latest integration head is required before this section can be treated as validated.


The reload marker predictor was further hardened for non-looping action clips: if the 2% phase has already elapsed, the cue is scheduled at the earliest safe DSP slot rather than one full clip cycle later. The rate conversion accounts for scaled-time versus Animator UnscaledTime modes, so the cue remains phase-aligned when Time.timeScale changes. EditMode coverage now tests before-marker, already-passed, completed-clip, zero-rate, reverse-rate and non-finite cases.


## Executable NAIS temporal-math validation

A .NET 8 validation runner now compiles the exact production `Assets/Scripts/Audio/NaisTemporalMath.cs` file by linked source reference, using only small test-only `Mathf` stubs under `Tools/NaisAudio.Validation`. It executes quantization, finite-input rejection, forward/reverse loop-phase prediction, single-wrap detection, one-shot no-wrap behavior and malformed-clock cases. This adds deterministic executable coverage without adding any runtime package or replacing Unity's own EditMode/PlayMode validation. The Ajax deterministic-math workflow runs both the existing Ajax controller harness and this NAIS temporal-math harness.
