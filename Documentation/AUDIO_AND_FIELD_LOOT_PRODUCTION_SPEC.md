# DEAD-EARTH Audio and Field Loot Production Specification

**Scope:** runtime audio routing, acoustic AI hearing, audio content mapping, field-loot placement and pickup presentation.  
**Unity target:** 6000.7.1f1.  
**Asset policy:** this change does not modify models, meshes, textures, materials, prefabs, scenes or GUIDs. The loot catalogue is a production-ready authoring contract; its placements are not yet spawned by the scene runtime.

## 1. What already exists in code

The project already has a substantial audio foundation, not an empty audio folder:

- `DeadEarthAudioDirector`: persistent audio service, semantic buses, pooled 3D voices, 2D UI/radio/dialogue, music and ambience crossfades, distance attenuation, acoustic obstruction filtering and clip-tail fades.
- `AudioAcousticPropagation`: three offset non-allocating raycasts; up to two blockers per ray; per-surface transmission and low-pass response.
- `AudioAcousticSurface`: authorable material transmission and spectral absorption.
- `CharacterAudioEmitter`: shared spatial sound API for characters.
- `NeuroBodyAudio`: breath and heartbeat state changes driven by stress, fatigue, health, movement, aiming and submersion.
- `EnemyCombatBrain`: subscribes to perception/combat noise buses and evaluates the same acoustic geometry before investigating. Hearing is gameplay AI, not microphone capture or speech recognition.

**Confirmed integration defect:** the director's default manifest path is `Audio/DEAD-EARTH_AUDIO/audio_manifest`, but no manifest existed in Resources. Therefore ID-based lookups silently failed into legacy fallbacks, while the NeuroBodyAudio companion-library lookups remained unavailable. This change adds a canonical manifest for the audio clips that are actually present under `Assets/Resources/Audio`. It does not invent or fabricate missing breathing, heartbeat, Foley or enemy-voice recordings.

## 2. Audio routing and mix targets

All values below are authoring targets, not claims that every source recording has already been loudness-normalized. Normalize source files offline; never compensate for badly mastered clips by arbitrarily raising runtime volume.

| Layer | Bus | Typical linear gain before bus | Spatial range | Spectral target / treatment | Timing |
|---|---|---:|---:|---|---|
| Player breath | PLAYER_BODY | 0.12-0.30 | listener-local | 120 Hz HPF only if rumble; retain 2-5 kHz breath detail | 80-180 ms state crossfade |
| Heartbeat | PLAYER_BODY | 0.08-0.23 | listener-local | 45-140 Hz body thump; avoid sub-35 Hz mobile rumble | 250-500 ms layer transition |
| Crouch footstep | FOOTSTEPS | 0.34 base | 18 m player / 42 m NPC | surface-dependent; far cutoff 1.4-1.65 kHz | event on foot plant |
| Walk / run step | FOOTSTEPS | 0.64 / 0.82 | 18 m / 42 m | distance and occlusion low-pass | animation contact, not Update timer |
| Sprint / hard landing | FOOTSTEPS | 1.05 | 18 m / 42 m | strong low-mid transient; no artificial bass boost | contact frame; landing 30-70 ms transient |
| Rifle / pistol | WEAPONS | 1.0 | 300 m / 200 m design cap | distance low-pass toward 1.15 kHz; weapon profile tail 120 ms | muzzle event; distant reflection may be separate authored layer |
| Impact | IMPACTS | 1.0 | 110-120 m | far cutoff ~950 Hz; profile tail 100 ms | collision/hit event |
| Interaction | INTERACTION | 0.7-1.0 | 28-30 m | far cutoff ~1.45 kHz | hand contact / latch release |
| Dialogue | DIALOGUE | 1.0 | 40-45 m | intelligibility priority; do not apply weapon/impact tail | subtitle and voice start from same event |
| Radio | RADIO | 1.0 | 2D | HPF 320 Hz + LPF 3.3 kHz; radio distortion belongs to radio path only | 40-120 ms squelch lead/tail if authored |
| Environment | WEATHER / WATER / NATURE | 0.25-0.7 | 2D bed or authored 3D emitter | broad stereo bed; avoid stacking identical loops | 2.5-6 s equal-power crossfade |
| Music | MUSIC | 1.0 bus ceiling | 2D | preserve master dynamics; duck under dialogue/combat | 2.5-4 s crossfade |

### Frequency is not sample rate

The manifest records 48 kHz as the preferred project delivery sample rate. The runtime low-pass values are filter cutoffs, not a promise that every sound has a fixed frequency. Source EQ, loudness normalization and spectral shaping must be measured from the real recordings. Do not hard-EQ every gunshot or footstep to one frequency.

### Loudness and headroom

- Author SFX to a consistent perceptual loudness by category; keep transient peaks below -1 dBTP in the mastered source.
- Aim dialogue around -16 to -18 LUFS integrated per line; radio lines can be slightly narrower but should remain intelligible.
- Keep music roughly 6-10 dB below dialogue during story lines through side-chain ducking, with a 120-250 ms attack and 500-900 ms release.
- Master bus must retain at least 3 dB true-peak headroom before platform encode. Runtime bus sliders remain user controls, not loudness normalization.
- No sound should become inaudible merely because a pool is full: priority-steal the quietest/oldest low-priority voice; never steal active dialogue or critical objective cues.

## 3. Acoustic AI hearing

The existing enemy hearing path already consumes noise events and calls `AudioAcousticPropagation.Evaluate`. The intended detection model is:

`receivedLevel = sourceLevelDb - distanceLossDb + 20*log10(transmission) - environmentMaskingDb`

Then compare against per-enemy threshold, adjusted by hearing profile, alert state, weather and movement. Keep this in gameplay units (relative dB) unless all emitters have calibrated SPL measurements; do not pretend arbitrary Unity AudioSource volume is a physical decibel meter.

Recommended stimulus authoring:
- suppressed shot: 82-105 relative dB, directional, 90-180 m open-ground design range;
- unsuppressed rifle: 118-132 relative dB, 250-350 m open-ground design range;
- pistol: 108-122 relative dB, 150-220 m;
- sprint footfall: 62-78 relative dB, 12-22 m;
- crouch footfall: 38-52 relative dB, 2-6 m;
- hard landing / metal impact: 85-105 relative dB, 35-90 m;
- thrown distraction: use its own source position and material impact type, never teleport the AI's perceived origin.

These are game-design starting ranges, not measured firearm SPL. Detection must be probabilistic near threshold, accumulate confidence over repeated events, decay over time, and publish uncertainty to squadmates. A heard noise creates an investigate point, not omniscient player tracking. Occlusion, foliage, rain, wind, caves and water must change detection independently of the rendered mix. Add authored AudioAcousticSurface values to level colliders during Unity integration.

## 4. Pickup design language and physical scale

The new `Assets/Resources/Campaign/LootPlacementCatalog.json` defines stable pickup IDs, exact local X/Z coordinates, item archetypes, dimensions, mass, concealment, risk, reward intent and animation family for the two authored Chapter 01 layouts (01-02 and 01-03).

Scale is in metres. Dimensions are the outer pickup/container bounds, not a claim about a final mesh's exact topology. Model silhouette must read at 3-6 m without glowing arcade outlines.

| Archetype | Outer dimensions (W/H/D) | Mass | Visual construction | Pickup pose |
|---|---:|---:|---|---|
| Trauma pouch | 0.34 x 0.16 x 0.24 m | 0.85 kg | olive 500D nylon, rigid insert, worn stitching, faded cross, red pull tab | crouch, left hand stabilizes, right hand unclips and lifts |
| Rifle magazine | 0.12 x 0.055 x 0.08 m | 0.36 kg | dark polymer, brass witness window, dust cap | quick pinch grip, wrist turns to inspect |
| Signal flares | 0.19 x 0.035 x 0.035 m each | 0.36 kg pair | red painted metal, white batch stencil, foil seal | thumb and forefinger, sleeve stow |
| Evidence recorder | 0.13 x 0.045 x 0.09 m | 0.22 kg | rubberized polymer, scratched aluminum, amber LED, tamper seal | careful two-finger lift, brief evidence inspection |

No placeholder cube is to be promoted as a final AAA prop. The existing primitive medkit is a greybox fallback only; replace it with an authored asset when the asset pass is ready.

## 5. Loot placement logic

- Loot is placed where its previous owner plausibly left it: medic kit near casualty cover, magazine at a workbench or patrol pouch, flare at an emergency canister, evidence recorder with a sealed document tin.
- Do not place rewards directly on objective markers, inside navmesh choke points, on patrol spline centerlines or in the extraction trigger.
- Maintain at least 8 m from patrol routes, 5 m from objective interactables and 12 m between optional pickups unless the encounter deliberately makes a shared cache.
- A high-risk pickup must be optional and must not gate mission completion.
- Do not use glowing beams or floating spinning loot. Visibility comes from silhouette, contrast, light catching a worn edge and contextual placement.
- Stable IDs are permanent save keys. Collected items must stay collected after checkpoint reload and mission re-entry.
- Inventory must register item definitions before restore/add. Unknown items must be reported and preserved for migration rather than silently discarded.

## 6. Pickup animation and interaction timing

Animation clips are authored targets for the rig/animation pass. The current generic embodiment cue is 0.62 s and is not sufficient for every object class.

| Phase | Small item / magazine | Medical pouch | Evidence |
|---|---:|---:|---:|
| Approach / settle | 0.08 s | 0.12 s | 0.15 s |
| Reach | 0.12 s | 0.20 s | 0.24 s |
| Contact / grip | 0.08 s | 0.12 s | 0.16 s |
| Lift / inspect | 0.10 s | 0.22 s | 0.55 s |
| Stow / release | 0.12 s | 0.20 s | 0.18 s |
| Total target | 0.50 s | 0.86 s | 1.28 s |

Required animation events: `PickupContact` (inventory transaction), `PickupLift` (prop detach/visibility), `PickupStow` (hand release), `PickupComplete` (input unlock). The save/inventory transaction must be atomic and idempotent; if animation is interrupted after contact, the pickup remains committed and the prop must not duplicate. If interrupted before contact, it remains in the world. Use hand IK only when the target rig exposes valid hand bones; otherwise use the authored fallback pose without snapping.

## 7. Integration boundary / outstanding work

This commit supplies the missing manifest and a validated loot authoring catalogue/specification. It does **not** claim that loot catalogue entries are currently instantiated into scenes: the current mission layout runtime only consumes props, targets and enemies, and the scene builder duplicates a template scene. A follow-up runtime integration must add a typed loot DTO, deterministic placement resolver, item-definition registration, pooled visual prefab mapping, save-state hydration and animation event transaction. That work must be tested in Unity EditMode/PlayMode with the actual player rig and scene navmesh before being called complete.

Likewise, the audio manifest maps only clips that exist in the repository. The companion AudioForge library referenced by NeuroBodyAudio is not present in the repository, so physiological breathing/heartbeat clips, surface-specific foley banks, enemy profile voice performances and weapon-specific multi-layer recordings remain content dependencies.
