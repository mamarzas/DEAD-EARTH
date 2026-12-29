# DEAD-EARTH — Weapon Mechanical Animation / Audio Synchronization

Date: 2026-12-30  
Scope: P1 Red Bay / Audio — dedicated magazine and bolt/slide Foley, imported mesh-node motion, DSP-clock event scheduling, and calibration gates.

## Production intent and ownership

The six campaign weapon IDs and their gameplay balance remain authoritative. The mechanical pass is additive to the existing WeaponController, FieldActor, DeadEarthAudioDirector, NaisTemporalAudioScheduler, and the existing audio manifest/resource pipeline. It does not create another AudioManager, mixer, listener, weapon controller, or AI hearing path.

The new runtime is attached to the weapon visual root during WeaponController.BindVisuals. It discovers only real independent geometry nodes in the imported model, measures their bounds, derives travel from the model dimensions, and returns all nodes to their authored local pose when the reload completes or is interrupted.

Dedicated mechanical Foley is synthesized deterministically at runtime as short mono AudioClips at AudioSettings.outputSampleRate. It uses damped resonant modes, band-limited noise, short contact transients, a DC blocker and a bounded peak normalization. The generated clips are cached by stable weapon ID, cue kind and sample rate. They are original procedural game Foley, not claimed to be authentic field recordings.
 
Firing uses the same real bolt/slide node. Each accepted shot applies a bounded impulse to a critically-damped second-order spring with angular natural frequency \`ωₙ = 70 rad/s\` (≈11.14 Hz); the impulse displaces the assembly rearward and returns it to its authored rest pose without taking transform ownership from the Animator, hand IK, or the actor root. The spring kernel is analytic and frame-rate independent:

```
x(t) = (x0 + (v0 + ωx0)t)e^(-ωt)
v(t) = (v0 - ω(v0 + ωx0)t)e^(-ωt)
```

The shot impulse is capped, the normalized stroke is clamped to [0,1], and the firing driver is suspended while a reload timeline owns the bolt. The shot produces two additional short one-shots: bolt rear at +0.006 s and bolt return at +0.038 s on the NAIS DSP clock. The scheduler first selects the safe DSP base (`max(source event DSP time, current DSP time + device lead)`) and then applies each marker offset, so a large audio buffer cannot collapse both events onto the same timestamp; the 32 ms separation is retained. These use separate short resonant profiles rather than reusing the slower reload cues. A fixed 12-slot voice table prevents unbounded allocation during automatic fire and allows scheduled transient voices to be cancelled on teardown.

The weapon root also receives a camera/movement inertial response. Planar acceleration from `ThirdPersonExplorer.PlanarVelocity` and camera angular velocity create bounded local targets; a closed-form critically-damped spring drives translation and rotation offsets. The rest pose is captured after authored weapon calibration, and the original recoil remains a separately composed term. Internal magazine/bolt child transforms stay owned by `WeaponMechanicsAudioRuntime`.


## Imported weapon geometry contract

| Stable ID | Moving magazine node | Moving bolt/slide node | Notes |
| --- | --- | --- | --- |
| K9 | magazine | slide | Slide is treated as the bolt assembly. |
| AR4 | magazine | bolt | charging_handle is animated with the bolt carrier. |
| SentinelAR | magazine | bolt | Independent magazine and bolt nodes. |
| ViperSMG | magazine | bolt | charging_handle follows bolt travel. |
| Breach12 | none | bolt | The audited mesh has no detachable magazine node; no magazine animation or false magazine Foley is emitted. |
| Longwatch | magazine | bolt | Independent bolt and magazine nodes. |

Node binding is by normalized exact aliases, not broad substring guessing. If an imported model lacks a part, that part's transform and corresponding sound events are omitted. Breach12's current asset does not represent its tubular feed system as a removable magazine; a later asset-authoring pass is required before individual shell loading can be visually represented.

## Shared normalized reload timeline

Gameplay duration remains the single source of truth:

T_r = Q_0.01(T_weapon × (1 + 0.55 I_R + 0.28 I_L + 0.14 F_m + 0.24 F_s))

where I_R and I_L are normalized arm-injury signals, F_m is muscle fatigue and F_s is survival fatigue. Q_0.01(t)=round(100t)/100 keeps the existing centisecond gameplay timing. Legacy Animation and Mecanim both use this same duration to set playback speed, and both report their measured normalized phase back to the mechanical runtime.

The normalized mechanical phase is φ ∈ [0,1]:

| Phase | Mechanical event |
| ---: | --- |
| 0.105 | Magazine catch / latch release |
| 0.130–0.250 | Magazine moves down and clears the well |
| 0.235 | Magazine removal Foley |
| 0.250–0.580 | Magazine held clear |
| 0.580–0.700 | Magazine seats back into the well |
| 0.655 | Magazine seating Foley |
| 0.780–0.855 | Bolt/slide moves rearward |
| 0.815 | Bolt rearward Foley |
| 0.880–0.950 | Bolt/slide returns forward |
| 0.925 | Bolt return / lock Foley |

The pose envelopes use cubic smoothstep:

S(u)=3u²−2u³, u=clamp((φ−a)/(b−a),0,1)

Magazine offset is 0 at rest, rises smoothly to 1 from 0.13–0.25, holds through 0.58, then returns smoothly to 0 by 0.70. Bolt offset rises from 0.78–0.855, holds briefly, and returns by 0.95. All values are clamped to [0,1], so frame-rate spikes cannot overshoot the authored travel.

Geometry travel is dimension-derived. Renderer world bounds are projected onto the local movement axis:

L_p = 2(|a_x|e_x + |a_y|e_y + |a_z|e_z)

d_mag = clamp(0.28 L_p, 0.018 m, 0.052 m)

d_bolt = clamp(0.22 L_p, 0.008 m, 0.031 m)

The world displacement is converted through the moving node's parent transform before it is applied in local space. This makes the initial motion scale-aware rather than assuming every imported weapon uses the same dimensions.

## DSP event scheduling

The event target is predicted from animation phase velocity:

r_φ = Δφ / Δt_DSP

t_cue = t_DSP + (φ_cue − φ) / r_φ

The scheduler derives a safe scheduling lead from the actual output device configuration:

T_buffer = N_buffer / f_s

T_lead = max(0.010 s, T_buffer × clamp(0.5 N_buffers, 1.5, 2.5))

Cues enter the existing pooled director up to 250ms before their predicted markers, rather than waiting until the last buffer window. This gives the phase tracker time to revise a future target if the animation speed changes. A pending voice is cancelled and rescheduled when its predicted marker shifts by more than 12ms while a full DSP lead remains. If the animation frame arrives after the marker, the existing scheduler moves the request to its safe DSP lead rather than calling frame-timed AudioSource.Play(). The phase feed is used by both the pose and the audio, avoiding two independently advancing reload clocks. NaisAudioTelemetry also records successful cue submissions, schedule replans, marker-crossing overshoot and submission failures. These counters complement the director's frame-observed voice-start lateness; they include phase overshoot plus any delay imposed by the buffer-safe scheduling lead. Neither metric is a hardware loopback measurement.

When no authored Reload animation exists, the same timeline math falls back to the gameplay reload clock. Pausing the game therefore does not advance the fallback pose. The generic sfx_reload cue remains a fallback only for visual assets without a usable mechanical node.

## Procedural Foley design

Each weapon ID has a distinct resonant base profile. Each event is a separate short sound:

- Magazine latch: compact high-frequency steel latch transient.
- Magazine removal: damped polymer/metal scrape with one terminal contact.
- Magazine seating: firmer two-contact insertion transient with a short polymer body resonance.
- Bolt rear: metallic sliding transient with a restrained spring/body resonance.
- Bolt return: sharper lock/return click with a short high-frequency tail.

For sample index n, the synthesis core is:

x[n] = Σ_k A_k exp(-n/(f_s τ_k)) sin(2π f_k n/f_s + θ_k) + g(t)η[n]

y[n] = x[n] - x[n-1] + 0.995 y[n-1]

The result is peak-normalized to 0.70 (approximately -3.1 dBFS) and clamped below full scale. Seeds are stable, so the same ID/cue/sample-rate produces the same event across repeated sessions. Clips are mono and use the current output sample rate; spatial placement and occlusion remain the responsibility of the existing director and scene acoustic surfaces.

## Red Bay mix / playback path

Mechanical events use the existing PLAYER_FOLEY bus, the existing AudioSoundProfile.Interaction, and the existing pooled DSP voice path. Their source is attached spatially to the weapon root, with 0.20 m minimum distance and 11.5 m maximum distance. No duplicate enemy-hearing event is emitted for a reload; these are player-handling foley cues, not gunfire stimuli.

The existing Red Bay world/AudioAcousticSurface transmission and low-pass path remains authoritative. No new environment loop or second reverb stack is introduced.

## GitHub/tool/package evaluation

Reviewed the project-level integration and current candidate packages rather than importing a competing audio engine. The project already has a pooled 3D voice owner, DSP scheduling, audio buses, manifest loading, and acoustic propagation. A second manager or event framework would duplicate ownership and create ordering/pool contention.

External references examined:
- Unity Native Audio Plugin SDK (MIT) is a useful future route for platform-native DSP effects, sample-based processing and metering, but the SDK examples are not a ready-made Android binary; a native library must be built and packaged per target platform.
- Clatter was not selected: its repository is alpha and its Hippocratic licence is not a standard permissive production dependency.
- CsoundUnity was not selected: the current use case needs a handful of deterministic short Foley one-shots, not a second embedded synthesis engine and its platform deployment surface.
- DSPGraph was not selected because it is not a stable supported production dependency for this project.
- A separate Unity audio-engine package was not selected because it would create another audio manager/pool alongside DeadEarthAudioDirector.

The selected implementation is native C# synthesis feeding the existing runtime. No third-party package or new native binary is added.

## License-free production-source validation

`Tools/WeaponMechanicsHarness` links the exact production `WeaponMechanicsTimelineMath.cs`, `WeaponMechanicCue.cs`, and `WeaponMechanicFoleySynthesizer.cs` files into a .NET 8 runner. It checks 100,001 full-phase positions for both magazine and bolt, 80,000 additional eject/seat and bolt-rearward/return monotonicity samples, 100,001 SmoothStep samples, and analytic critical-damping response under impulse, changing target and non-finite-input conditions. It then generates and validates all 42 weapon/cue combinations at 22.05, 44.1, 48 and 96 kHz (168 waveform cases), including the two new firing-cycle transients. It checks deterministic sample identity, finite PCM, peak normalization, DC bias and RMS bounds without requiring a Unity license or substituting a duplicate test implementation.

The Unity EditMode suite separately loads all six imported weapon Resources prefabs, validates actual bound nodes and projected travel, drives magazine/bolt/charging-handle transforms through the reload pose function, exercises the shot impulse on each real imported bolt and an automatic-fire burst, verifies spring return and rest-pose cancellation, reads the generated AudioClip samples, and verifies the device-derived DSP lead. Those Unity tests still require the pinned Unity Editor and imported LFS payloads.

## Completion, fallback and mechanical hierarchy corrections

- At the end of a reload, already-reserved DSP voices are allowed to finish. The runtime submits only cues that genuinely missed/rejected their marker and have no reserved voice; it no longer cancels valid cues merely because their buffer-safe DSP onset lies a few milliseconds after the gameplay coroutine completes.
- A pool rejection is counted and retried with bounded backoff while the animation is active. At the final completion boundary, any still-missed cue is submitted once through the same pooled scheduler and its actual safe-lead delay is recorded.
- If an imported charging-handle node is nested under the bolt node, or the bolt is nested under the handle node, only the parent assembly is translated. This prevents a double displacement of child geometry.
- Breach12 has no detachable-magazine mesh in the audited GLB. It receives bolt motion and bolt Foley, while the existing broad reload cue is retained because there is no complete magazine-plus-bolt mechanical sequence to replace it. The five other weapon models suppress the broad cue only when both magazine and bolt geometry are bound.

## Validation and release boundary

This change adds:
- Executable EditMode tests for magazine/bolt timeline bounds and interpolation monotonicity.
- Python source contracts for both Animation and Animator phase feeds, scheduler ownership, actual geometry-node guards, sample-rate-aware deterministic synthesis and the absence of a duplicate audio engine.
- The documentation and source include explicit omissions for Breach12's missing magazine mesh.

Static/Python/Roslyn checks do not prove the actual visual deformation or audible timbre. Production sign-off still requires Unity 6000.7.1f1 import/compilation, EditMode and PlayMode execution, in-editor audition, sample-loopback/DSP timing capture, and Android IL2CPP/device QA at representative device buffer settings. Those checks must be run before promoting or merging the change.
