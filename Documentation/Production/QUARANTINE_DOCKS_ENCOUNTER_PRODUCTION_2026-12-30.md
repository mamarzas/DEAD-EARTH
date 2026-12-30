# Quarantine Docks Encounter Production Specification — Revision 3

**Project:** DEAD-EARTH / BLACKTIDE Coastal Quarantine Operation  
**Unity:** 6000.7.1f1 / URP  
**Scenario:** qd-encounter-lab-v3  
**Status:** Source implementation and static contracts merged into canonical `main`; Unity Editor/PlayMode and Android device gates remain unverified.

## Design direction

The Encounter Lab is a standalone tactical rehearsal environment, not a new campaign mission. Its visual-only Blockout is copied to a dedicated scene by the Editor builder. The main campaign mission catalog, canonical 02-02 narrative, save schema and Build Settings remain untouched.

The environment is staged around three operational spaces: the western service insertion lane, the central industrial processing yard and the riverside extraction route. The player first disrupts the communications relay, then releases the detainee; that confirmed action raises the BLACKTIDE perimeter alert and dispatches a reserve wave to contest the river approach. If the player remains exposed long enough to sustain a 66/100 alert for 3.00 continuous seconds during the perimeter hold, a second two-actor interdiction cell closes the western and eastern lateral escape routes.

## Versioned scenario

Canonical Resource: Assets/Resources/Encounters/QuarantineDocksEncounterLab.json

World-space points are authored in metres; the scenario parser rejects unsupported schema versions, non-finite points, duplicate profile/patrol/wave IDs, unassigned profiles, unsupported model families, inconsistent squad/command groups and an invalid commander count.

| Point | X | Y | Z | Function |
|---|---:|---:|---:|---|
| Player insertion | 0 | 0 | -76 | Western service approach |
| Signal relay | 0 | 0 | 41 | First sabotage objective |
| Detainee | -14 | 0 | 51 | Second objective / reinforcement trigger |
| Extraction | 0 | 0 | 68 | Riverside extraction |

### Wave 1 — initial perimeter (4 actors)

| Profile | Model | Tactical role | Patrol ID |
|---|---|---|---|
| Dockwatch Lead | Sentry | Commander / anchor | qd-encounter-lab-01 |
| Pier Flanker | Sentry | Lateral flanker | qd-encounter-lab-02 |
| Iron Warden | Warden | Heavy suppression anchor | qd-encounter-lab-03 |
| North Listener | Sentry | Acoustic support / overwatch | qd-encounter-lab-04 |

### Wave 2 — detainee-release response (2 actors)

| Profile | Model | Tactical role | Patrol ID |
|---|---|---|---|
| Breakwater Reserve | Sentry | Measured reserve advance | qd-encounter-lab-05 |
| River Gate | Sentry | Riverside defensive anchor | qd-encounter-lab-06 |

### Wave 3 — sustained high-alert interdiction (2 actors)

The additional wave is not a timer-only ambush. It is gated by a real tactical signal: the player must have released the detainee (phase 2), the alert meter must remain at or above 66/100 continuously for 3.00 seconds, and all scenario/NavMesh/profile checks must have passed. A drop below threshold resets the hold; disconnected spikes cannot accumulate. The timer uses unscaled time so pausing or slow-motion does not change the required 3-second real-time confirmation window.

| Profile | Model | Tactical role | Patrol ID | Lateral entry |
|---|---|---|---|---|
| Dockside Interdiction | Sentry | High-risk west-lane flanker | qd-encounter-lab-07 | West outer approach |
| Channel Breacher | Warden | Heavy east-channel denial | qd-encounter-lab-08 | East riverside approach |

Both join the existing `qd-perimeter` / `quarantine-ops` tactical network; they do not create an alternate squad AI. The director uses the existing profile, perception, squad-intel, cover-claim and NavMeshAgent systems.

Every hostile receives its own EnemyCharacterProfile, but all eight profiles share squadId=qd-perimeter and commandGroupId=quarantine-ops. Only Dockwatch Lead is the commander. Patrol IDs remain unique so the existing patrol-clear bookkeeping is not conflated with squad identity; sandbox actors have campaign persistence disabled.

## Encounter state machine

INSERTION → DISABLE RELAY → RELEASE DETAINEE → PERIMETER HOLD → [conditional sustained-alert interdiction] → EXTRACTION → COMPLETE

The initial wave triggers once on scenario start. The reserve wave triggers once after detainee release. During phase 2, the conditional interdiction wave can trigger once only after the alert remains ≥66/100 for 3.00 continuous seconds; any dip below 66 resets the hold. All three wave IDs are committed only after their actors initialize successfully. The extraction marker stays unavailable until every spawned hostile actor is dead. The Encounter Lab never calls CampaignDirector progression or commits the Campaign Save.

### Alert model

The alert meter is a bounded operational signal, not a substitute for AI perception or evidence:

A(t + Δt) = clamp(A(t) + G(event) - 0.55Δt, 0, 100)

| Existing squad callout | Gain |
|---|---:|
| Suspicion | +4 |
| Contact | +16 |
| Wounded | +7 |
| Lost | +2 |

Relay disruption establishes a minimum alert of 18%; detainee release raises it to at least 42%. The actual EnemyCombatBrain continues to drive target belief, sight, acoustic evidence, search and cover; the meter is only the player-facing encounter state readout.

## Navigation preflight

The Editor builder creates collision only for static MeshFilters that do not already have a Collider, collects collider geometry, bakes a humanoid NavMesh and validates non-empty triangulation. Runtime preflight runs before any player/enemy actors are spawned and verifies:
- insertion → relay,
- relay → detainee,
- detainee → extraction,
- every hostile spawn → patrol endpoint,
- NavMesh samples for all spawn and patrol coordinates in every wave.

A missing or disconnected route fails closed with the offending scenario/wave/patrol identifier. Runtime does not silently teleport an actor to a guessed point.

## Character-content admission

The main base-family catalogue has 10 existing character families: Airman, Blaze, Crow, Cypher, Eldraski, Marlowe, Medix, Sentry, Shadow and Warden. The six new payloads are Mobile render tiers of existing identities, not six new unique base families.

| Metric | Full-detail aggregate | Mobile aggregate | Reduction |
|---|---:|---:|---:|
| Vertices | 119,406 | 50,052 | 58.1% |
| Payload bytes | 6,095,880 | 3,030,888 | 50.3% |

The six imported payloads preserve 18 animation clips / 216 animation channels and original LFS / .meta identities. The custom GLB admission tool parses the exact subset used by FieldModels.Read: GLB header/chunk bounds, finite float views, node connectivity, per-node geometry, animation channels, key times and binary animation values. It compares each full/Mobile pair and refuses unresolved LFS pointers.

FieldModels selects CharacterMobile.bytes on Android/iOS when the user selects the Performance preset or when the runtime budget governor requests a Mobile tier for subsequent spawns. Missing Mobile payloads fall back to the full-detail family. Already spawned actors are not destructively hot-swapped.

## Mobile runtime budget

The reference target is 30 FPS:

T_frame = 1000 / 30 = 33.333 ms

The governor keeps a preallocated rolling window (120 CPU samples, 120 GPU samples) and records p50/p95/p99 frame-time percentiles. It samples Android thermal status only where API 29+ exposes the PowerManager method. Unsupported data is NOT_AVAILABLE, never zero. CPU and GPU sources are evaluated independently: valid GPU timing remains usable when CPU timing is unavailable, and vice versa. Recovery requires at least one valid timing source and requires every available source to remain below the recovery threshold; missing, duplicate, non-finite or unsupported samples are not substituted with zero.

- Pressure: CPU or GPU p95 > 90% of the target frame budget, or Android thermal state Severe+.
- Degradation hold: 5 seconds; ordinary pressure degrades one tier.
- Critical thermal: a two-tier emergency drop.
- Recovery: at least one valid CPU/GPU timing source exists; every available source has p95 < 68% of frame budget and thermal state is safe for 30 seconds; recover one tier.
- Tier effects: LOD bias scales 1.00 / 0.86 / 0.72 / 0.56; shadow distance 1.00 / 0.86 / 0.70 / 0.50; shadows disable only at emergency tier 3.
- User GraphicsPreset and target FPS are not overwritten. Original QualitySettings values are restored when the governor is disabled.
- Runtime report path: Application.persistentDataPath/DEAD-EARTH/mobile-runtime-budget.json.

The Android TextureImporter audit records source dimensions, Android maxTextureSize, effective Android dimensions, explicit platform format and mipmap policy. RGBA32 and ASTC storage estimates sum actual base/mipmap levels; ASTC edge blocks are rounded per mip. Automatic/unoverridden formats remain unknown.

## Runbook

1. Open Unity 6000.7.1f1.
2. Generate the visual Quarantine Docks source scene with the existing Blockout builder.
3. Run DEAD-EARTH → Maps → Generate Chapter 02 - Quarantine Docks Encounter Lab.
4. Open Assets/Scenes/Chapter02_QuarantineDocks_EncounterLab.unity.
5. Enter Play Mode and validate insertion, all complete routes, individual profile identity/shared squad registration, sight/acoustic investigation, reserve dispatch after detainee release, sustained high-alert interdiction after 66/100 for 3.00 seconds, alert-drop reset, transactional failure cleanup, objective gating, death/respawn, touch control and extraction.
6. On target Android devices, create Development/IL2CPP builds and capture at least 10 minutes of identical encounter play. Record CPU/GPU p50/p95/p99, device/SoC/OS/resolution/API/Gfx backend, thermal state, graphics memory, sustained FPS, character count and test route/camera.
7. Do not sign off production readiness until Unity Editor/EditMode/PlayMode and named-device Android evidence are recorded against the same main commit and asset set.

## External dependencies

No new Unity package was installed. Built-in Unity AI Navigation remains in use, the project's custom .bytes loader remains the runtime path for these six Mobile payloads, and glTFast remains the existing path for native imported GLB prefabs. The current native navigation/AI systems already cover the encounter's requirements; replacing them with third-party frameworks would duplicate state and widen integration risk.


## Static validation record — 2026-12-30

Main commit `05d1475184319be973fe634ac9f41e2c1b338d4e` passed the repository static gate (310 Python tests), Roslyn syntax parsing (192 C# files), the linked-source encounter policy harness (333 assertions) and the linked-source mobile telemetry policy harness (14 assertions). The gated Unity/Android job was skipped: `Packages/packages-lock.json` and `ProjectSettings/ProjectSettings.asset` are absent, and no licensed Unity Editor/device run was available. These results validate repository contracts and the two isolated C# policy sources; they do not prove Unity semantic compilation, scene generation, NavMesh bake, PlayMode interaction or physical-device performance.
