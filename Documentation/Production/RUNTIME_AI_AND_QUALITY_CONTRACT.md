# DEAD-EARTH — Runtime, Enemy AI & Quality Implementation Contract

Status: target contract; Chapter 01 implementation is in review branch and remains pending Unity runtime validation  
Unity: 6000.7.1f1; Android; URP; offline single-player  
Important: this document defines target contracts. It does not claim that scenes, packages, assets or runtime systems have been implemented.

## 1. Architecture rules

- Preserve one authoritative owner for each runtime responsibility. Audit the existing 33 C# scripts before adding a new manager or replacing code.
- Prefer cohesive feature modules and composition over global singletons.
- Use ScriptableObjects for authored immutable definitions (weapon tuning, enemy archetypes, difficulty, UI tokens, audio cues); runtime state remains in runtime components/services and serializable save data.
- Use explicit state machines for player, weapon and enemy high-level modes. Use small behavior tasks/utility scoring for tactical choice only where it improves behavior.
- Keep presentation separate from game state. HUD reads events/state snapshots; it does not own gameplay truth.
- Keep campaign, save, Echo Trace and trust choice deterministic and offline.
- Do not add DOTS/ECS, multiplayer, cloud backend, Addressables or third-party architecture frameworks without profiling evidence and a separate decision.
- No dependency versions are guessed. Unity Editor 6000.7.1f1 must generate and commit the exact package lock.

## 2. Application lifecycle / first launch

Expected state flow:
ColdStart → ValidateLocalProfile → LoadSettings → ResolveSaveSlot → BootMenu → Title → MainMenu → (NewGame | Continue) → Briefing → AsyncLoadChapter01 → InitializeChapter → Gameplay.

Interruption flow:
Gameplay → AppFocusLost / ApplicationPause → ReleaseAllInput → PauseSimulation → FlushSafeCheckpoint → Background.  
On resume: validate save, restore input context, return to pause screen or resume only after explicit user action.

Rules:
- New Game must not silently overwrite the only existing save.
- Save writes are versioned, atomic where feasible, and recover from interrupted writes.
- Loading has timeout/error UI and a return-to-menu path; never strand the player on an infinite spinner.
- Scene bootstrap must not instantiate duplicate services.
- Boot/Menu/Chapter01/Pause are logical screens/scenes only after actual Editor-created scenes and Build Settings are validated.

## 3. Enemy AI: BLACKTIDE patrol

### High-level state machine
Patrol → Suspicious → Investigate → Search → Combat → Suppressed / Disengage → ReturnToPatrol; Death is terminal.

**Perception inputs**
- Visual: distance, field-of-view dot, occlusion/line-of-sight, target movement and lighting modifier (only if implemented).
- Audio: footstep, gunshot, impact, radio, environmental noise; each stimulus has position, loudness class and timestamp.
- Damage: immediate threat direction and attacker/last known position.
- Squad communication: bounded alert packet with source, location, confidence and expiry. Do not grant every enemy omniscient knowledge of player position.

**Perception quality**
- Detection builds over time; do not instantly acquire through foliage/solid walls.
- Detection decays when line of sight is broken; last-known position persists with confidence decay.
- Hearing uses stimulus radius and obstruction/attenuation, not a global event that alerts the entire map.
- Suspicion should be telegraphed with posture, head turn, short radio cue and optional awareness icon.

### Tactical decision layer
Use a compact utility score to choose among authored tactical actions:
- HoldCover
- MoveToCover
- FlankLastKnownPosition
- SuppressKnownPosition
- InvestigateStimulus
- Reposition
- RetreatToBuddy
- ResumePatrol

Score inputs: exposure, distance to player/last-known position, cover quality, squad spacing, weapon range, health, suppression, route reachability and recent action cooldown. Apply hysteresis and minimum action duration to prevent rapid action oscillation.

### Behavior tree task boundaries
A small behavior tree can sequence:
- ValidateTargetOrStimulus
- SelectTacticalGoal
- RequestNavPath
- MoveWithStuckDetection
- FaceThreat
- AimAndFireIfAuthorized
- ReportToSquad
- ReevaluateAfterCooldown

Do not build a generic behavior-tree framework if the existing state-machine code can express the slice cleanly. The state machine owns lifecycle; task selection owns bounded tactical intent.

### Navigation and combat rules
- NavMeshAgent handles navigation only; animation/locomotion integration must have one clear owner.
- Use cover points/volumes authored into the level; avoid arbitrary path destinations inside obstacles.
- Detect stuck agents by low displacement over a time window; attempt one repath, then bounded fallback to last valid position.
- Fire only when target confidence, range, line of sight, weapon cooldown and muzzle clearance pass.
- Bullets/impacts use deterministic damage and hit ownership; no damage through walls.
- Burst lengths, reload windows and aim delays are authored per archetype.
- Enemies must not track player through walls or rotate instantly.
- Avoid full-map synchronized flanking; squad tactics need staggered response and cooldowns.
- Death disables perception/weapon actions immediately, then plays authored death presentation and despawns/pools only after completion.

### Difficulty behavior
- Story: longer reaction, lower burst pressure, more generous detection decay.
- Standard: baseline tactical behavior.
- Tactical: shorter reaction and stronger use of cover, but still readable and fair.
- Difficulty must not change narrative trust choice or remove the stealth route.

## 4. BLACKTIDE Scout prompt for animation / behavior authoring

Use this as the behavioral prompt for animation generation, motion reference and QA:

"Act as a senior AAA third-person tactical game animation director and gameplay AI designer. Author a grounded coastal patrol operator for DEAD-EARTH. The operator is trained but not superhuman. Every action must communicate intent to a player at a phone screen's viewing distance. Keep weapon handling physically plausible, weight shifts grounded, foot plants stable, head and torso scanning independently, and gear motion secondary but restrained. Produce distinct readable clips for relaxed patrol, alert patrol, suspicious head/torso turn, cautious investigation, short search sweep, taking cover, cover peek, controlled aim, short burst fire, reload, suppressed flinch, wounded retreat, radio report, lost-target return and death. Keep the approved character identity, uniform materials, shoulder radio, coiled cable, plate carrier, pouches and weapon attachment points consistent. Avoid theatrical gestures, exaggerated recoil, instant 180-degree spins, sprinting while aiming, skating feet, clipping hands, floating magazines, impossible reloads, excessive idle motion and motion that hides the weapon silhouette. Clips should be loopable where appropriate, named consistently, root-motion policy explicit, and retargetable to the shared Unity Humanoid rig."

## 5. Combat and player input contracts

- One input router maps touch, gamepad and editor keyboard to semantic actions.
- Every touch pointer has exclusive ownership; movement, look, aim, fire and UI cannot steal each other's pointer.
- Held actions release on pointer cancel/up, focus loss, application pause, modal open, scene unload and device interruption.
- Separate camera look from character movement; strafe-oriented movement while aiming, free locomotion when not aiming.
- Camera collision, shoulder swap, aim FOV and sensitivity must be data-driven and clamped.
- Weapon states: Ready, Aiming, Firing, Reloading, Empty, Disabled. Transitions are explicit and tested.
- Fire cadence is weapon-authored; input spam cannot bypass cooldown.
- Damage, hit marker and kill confirmation are separate events; HUD never calculates damage.
- Object pool projectiles, impact VFX, audio emitters and transient HUD notices where profiling justifies it.
- No per-frame allocations in hot paths; avoid LINQ/string formatting in Update/FixedUpdate.

## 6. Save, Echo Trace and trust choice

- Save data includes schema version, campaign progress, checkpoint id, selected difficulty, settings reference/version, Echo Trace completion/evidence ids and trust choice result.
- Save writes are idempotent and safe if repeated.
- Echo Trace states: Dormant → Available → Listening → Paused/Cancelled → EvidenceCaptured → Completed. Replaying must not duplicate evidence or rewards.
- Echo Trace cancel/focus-loss behavior must release audio/input ownership and leave a recoverable state.
- Trust choice is untimed, explicit and persistent. Store a stable choice id, not localized display text.
- The choice must alter one named later dialogue/support event; do not merely change a cosmetic toast.
- Checkpoint restart restores the same authored state and never duplicates collected evidence or rewards.
- Cold-launch recovery must be tested separately from in-session scene reload.

## 7. Performance and visual quality

- Initial Android target: stable 30 FPS baseline on a defined mid-range device; 60 FPS only on devices/presets that sustain it. Do not promise performance before profiling.
- Quality tiers: Performance / Balanced / Quality, with device-aware defaults.
- Budget by measured GPU/CPU frame time, draw calls, overdraw, texture memory, shader variants, audio voices and scene memory.
- Use LODs, occlusion, instancing, pooled effects and material reuse selectively.
- Limit real-time shadows, transparent particles, expensive post effects and unique material instances.
- Keep UI Canvas rebuilds bounded; split static and dynamic UI where profiling indicates rebuild cost.
- Loading should be asynchronous with explicit error recovery; local content must remain available offline.
- Record device model, Android version, build SHA, quality preset, scene, soak duration, memory and frame-time percentiles for QA.

## 8. Test matrix

### EditMode
- Settings serialization, defaults, clamping and migration.
- Weapon fire cadence, reload state transitions and ammo invariants.
- Enemy state transition guards and utility score determinism.
- Save schema versioning, atomic write recovery and idempotent evidence/choice.
- Touch pointer ownership state machine independent of Unity Input callbacks.

### PlayMode
- Boot → title → new game → Chapter01.
- Continue from valid save and recover from invalid/corrupt save.
- Pause/resume, app pause/focus loss, no stuck input.
- Aim/fire/reload/interact pointer isolation.
- Enemy sight/hearing/occlusion/last-known-position decay.
- Enemy cover path failure and stuck recovery.
- Echo Trace cancel/replay/complete without duplicate evidence.
- Trust choice persists and changes named downstream dialogue/support.
- Checkpoint reload and cold-launch recovery.

### Device QA
- Install/launch/offline mode.
- Safe area and aspect ratio.
- Touch cancellation and multitouch.
- Pause/resume, incoming call/background, screen lock/unlock.
- Sustained frame time and thermal behavior.
- Memory after repeated scene reloads.
- Audio focus and Bluetooth/headphone interruption.
- Text size, subtitles, reduced motion and color assist.

## 9. External engineering references

- Unity Third Person Shooter sample: official reference for camera, aim and weapon integration boundaries.
- mangelsr/ThirdPerson: state-machine, Cinemachine and Input System organization.
- if-rizaldi/survival-shooter-project: ScriptableObject data and reducing Update work; README reports Android UI sizing and pause-button defects, so explicitly test both.
- Yrcrb/Unity-ARPG-Combat-Demo: behavior-tree priority and pooling patterns; treat its singleton/event-bus choices as examples, not defaults.
- Mishalbhasim/Zone-Zero: mobile controls and NavMesh AI in a third-person arena prototype; work-in-progress only.

No source project code or art is copied into DEAD-EARTH. Reuse concepts only after checking current Unity 6.7 compatibility and licensing.

## 10. Definition of ready

A subsystem is not "done" because a C# file exists. Ready means:
- runtime owner and public contract identified;
- code audited against existing services;
- scene/prefab references assigned in Unity Editor;
- no missing scripts or serialization warnings;
- tests pass in Unity;
- behavior observed in Play Mode;
- Android build installs and launches on named device;
- performance and input evidence recorded;
- documentation and asset provenance updated.
