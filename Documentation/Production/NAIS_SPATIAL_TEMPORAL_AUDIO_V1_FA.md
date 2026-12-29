# NAIS Spatial/Temporal Audio Integration — v1.1

Date: 2026-12-29. Scope: deeper runtime integration of DSP scheduling, footstep contact physics, material acoustics, source ownership and telemetry.

## Ownership and signal flow

`FieldActor / WeaponController → NaisTemporalAudioScheduler → DeadEarthAudioDirector` existing pooled voices → acoustic propagation → Unity DSP. No parallel Director, mixer, listener, or AI hearing stream is introduced. Footstep events enter the canonical `PerceptionNoiseBus → AcousticStimulusBus` path once. `NeuroBodyAudio` remains sole owner of authored breathing and heartbeat playback.

## Physical foot contact

The previous timer-triggered actor event no longer blindly uses the character root as its footstep position. `NaisFootContactSampler` samples semantic foot transforms with a small NonAlloc sphere cast, rejects actor-owned colliders, trigger volumes and steep/non-walkable slopes, then chooses the foot closest to a valid floor contact. Humanoid rigs sample the left/right pair; quadrupeds evaluate all four front/hind paw slots so rear-leg contacts are not discarded. If a valid foot rig exists but neither foot is inside the contact envelope, the step is suppressed rather than emitting an airborne impact. Player timer events are also gated by `CharacterController.isGrounded`. Their cadence is derived from the gait's effective stride length divided by current planar speed, then bounded by the authored interval envelope to prevent implausible high/low cadence. Rigs without mapped semantic feet retain the root-relative compatibility path.

The contact point used for Foley placement, surface lookup and enemy hearing is now the same physical hit point. The NonAlloc buffer is main-thread-only and has a fixed capacity; saturation/crowded geometry remains a runtime QA case.

## Physical surface acoustics

`AudioAcousticSurface` now optionally carries a footstep surface ID and loudness multiplier without changing its original obstacle transmission/low-pass fields. When no override is authored, the sampler resolves sand, snow, mud, foliage, wood, metal, concrete, stone, water, industrial and soil from the collider/material metadata. The current surface multipliers are deterministic initial gameplay coefficients, not measured SPL calibration values. They scale both foley gain and the AI hearing radius; final calibration requires representative in-game listening and enemy-detection tests.

## Existing audio bank correction

The repository manifest contains the actual four-take banks `sfx_dune1..4`, `sfx_brush1..4`, `sfx_shale1..4`, `sfx_plank1..4` and `sfx_wash1..4`; it does not contain the `foley_<surface>_<movement>` IDs that the first lookup attempts. Footstep resolution now falls through to the real manifest IDs before any direct `Resources.Load` compatibility path. The manifest/Director cache therefore owns the normal runtime path.


## Physiology-driven gait and acoustic energy

The existing deterministic `ActorPhysiologySnapshot` now modulates gait and acoustic output; no duplicate physiology simulation was added. Effective stride length is bounded from normalized carried load, fatigue, leg injury and balance deficit. The same snapshot modifies the relative Foley energy and enemy-hearing radius.

The relative kinetic-energy proxy is:
`E_ratio=(1+0.28L)(1-0.18F)(1-0.06I)(1+0.12B_d)`,
where `L` is carried load, `F` muscle fatigue, `I` maximum normalized leg injury and `B_d=1-balance). The amplitude-like scale is `sqrt(E_ratio)`, reflecting the square-root relation between acoustic pressure amplitude and intensity under comparable impedance and duration. This is a bounded relative gameplay model, not calibrated biomechanics or measured SPL. The coefficients must be tuned from captured contact/loopback data before being treated as physical calibration.

## Contact telemetry

`NaisAudioTelemetry.Current` additionally reports foot-contact queries, accepted contacts, rejected contacts and saturated NonAlloc buffers. Saturation is important: a full fixed-capacity hit buffer may truncate candidate geometry, so a high saturation rate signals that a particular scene needs a larger capacity or a narrower contact collision mask.

## DSP telemetry

`NaisAudioTelemetry.Current` exposes allocation-free counters for scheduled voices, starts observed, starts not observed within a 250ms grace period, cancellations, pool rejections, and frame-observed start lateness (average/max/last). The observation lateness is sampled when `AudioSource.isPlaying` first becomes visible in `Update`; it is a render-frame-quantized upper bound, not a measurement of exact hardware sample onset or operating-system/device output latency. A short one-shot can finish between render frames and be counted as unobserved, so this counter is diagnostic rather than a hard failure verdict.

## Temporal and physiological reload model

Gameplay durations use centisecond quantization, `T_cs = round(100T)/100`. Existing biomechanical penalty is retained:
`T_reload=Q_0.01(T_weapon×(1+0.55I_R+0.28I_L+0.14F_m+0.24F_s))`.
This one duration drives the reload coroutine and animation speed. The reload cue target is predicted from normalized phase 0.02 of the selected Animation/Animator reload state and scheduled on double-precision `AudioSettings.dspTime`.

Absolute DSP timestamps are not rounded to 10ms. The scheduler adds a lead of at least 10ms or approximately 1.5–2.5 current DSP buffers. Output-device/OS latency remains unmeasured.

## Projectile model boundary

`WeaponController.TryFire` remains hitscan with a tracer, not a moving ballistic projectile. Flyby, Doppler, Mach-cone shockwave and delayed moving-projectile impact remain deferred until Combat owns real projectile entities. The general `sfx_reload` bank also remains the only reload cue; separate magazine/bolt phase SFX need authored assets before use.

## Validation boundary

Added Python source contracts verify the new wiring and actual manifest ID inventory. Roslyn and repository CI are syntax/static evidence only. Unity semantic compilation, EditMode/PlayMode, Android IL2CPP, device audio-loopback timing and audible rig QA remain mandatory for production sign-off.
