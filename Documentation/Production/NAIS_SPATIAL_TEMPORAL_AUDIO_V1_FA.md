# NAIS Spatial/Temporal Audio Integration — v1

Date: 2026-12-29.

## Runtime ownership
`FieldActor / WeaponController → NaisTemporalAudioScheduler → DeadEarthAudioDirector` existing pooled 3D voices → existing acoustic propagation → Unity DSP. No parallel Director, mixer, listener, or enemy hearing stream is added. Player and enemy footfall events use mapped anatomical feet and publish once through `PerceptionNoiseBus` into canonical `AcousticStimulusBus`. The previous direct player-step noise is removed. `CombatNoiseBus` remains for independent combat/landing cues. `NeuroBodyAudio` remains sole owner of breath/heartbeat.

## Temporal and physiological reload model
Gameplay duration is rounded to centiseconds: `Q_0.01(T)=round(100T)/100`. Existing reload penalty is preserved:
`T_reload=Q_0.01(T_weapon×(1+0.55I_R+0.28I_L+0.14F_m+0.24F_s))`.
This one computed duration drives the reload coroutine and animation speed. For Animation and Animator, the reload cue target is predicted from normalized clip phase 0.02 and the actual clip playback rate, then scheduled against double-precision `AudioSettings.dspTime`.

Absolute DSP timestamps are not rounded to 10ms because this could schedule an event earlier than its requested sample. A safety lead is applied using the current output sample rate and DSP buffer size (minimum 10ms and approximately 1.5–2.5 buffers). Device/OS output latency remains unmeasured.

## Spatial foot contact
Existing stride cadence remains the event cadence source; each event alternates semantic LeftFoot/RightFoot mappings with quadruped front/hind fallback. The same contact point now drives FieldAudio foley placement and material raycast; the ray originates above the supplied contact instead of actor root. The AI hearing radius is selected from crouch/walk/sprint calibration or a bounded speed-derived enemy radius. Imported clips are not claimed to contain heel/toe authored events; a later animation-clip authoring pass can replace cadence without changing the bus architecture.

## Pool scheduling
NAIS uses the canonical Director manifest cache and existing world pool. Pending scheduled voices are reserved so the existing pool allocator cannot recycle them before the DSP start. Cancellation still validates source, clip and owner.

## Asset boundary
The current manifest exposes general `sfx_reload` / `w_r_rel` cues only. There are no separate mapped assets for magazine release, extraction, insertion, bolt manipulation or lock. Those phase-specific mechanics require authored audio and clip/rig marker validation; the implementation does not invent these files. Current `WeaponController.TryFire` is hitscan with a tracer, not a ballistic projectile entity, so projectile Doppler/flyby/Mach-cone events are intentionally deferred.

## Validation boundary
Added Python source-contract tests cover the integration edges. These are not Unity runtime tests. Unity semantic compilation, EditMode/PlayMode, Android IL2CPP, real DSP/output-loopback timing and representative humanoid/quad rig listening QA remain mandatory for production sign-off.
