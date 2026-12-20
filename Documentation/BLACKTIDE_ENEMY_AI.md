# BLACKTIDE — Chapter 01 Enemy AI

Status: implementation in a review branch; Unity runtime validation is pending.
Target: Unity 6000.7.1f1, URP, Android, offline single-player.

## Design decision

The enemy system uses a deterministic hybrid rather than a neural network, runtime LLM, or a full GOAP/HTN planner:

- A finite-state machine owns the lifecycle: Patrol → Suspicious → Investigate → Search → Engage → Dead.
- Evidence-based perception builds awareness over time and remembers a confidence-weighted last-known position.
- A small utility selector chooses the next tactical action from available evidence and reachable options.
- A scene-local coordinator distributes delayed, expiring intel and prevents multiple agents from claiming the same cover point.
- NavMesh queries discover reachable cover, flank and reposition points. Failed movement is detected and bounded.

This is appropriate for the first 15–20 minute playable slice: predictable to debug, inexpensive enough for Android, fully offline and legible to players. It deliberately avoids a third-party AI package, copied repository code, network service or model inference dependency.

## What's new in the implementation

### 1. Perception that behaves like an imperfect human observer

- Visual detection checks range, field of view and the first non-self physics hit.
- Awareness builds across several observation ticks instead of instantly locking on.
- Detection responds to distance and the player's crouch state.
- Suspicion decays when visual evidence disappears.
- Lost visual contact transitions into investigation of a short-horizon, velocity-predicted last-known position projected back onto the NavMesh, then a short deterministic search.
- Player footsteps use the existing movement noise bus (crouch 2 m, walk 7 m, sprint 15 m), with one stimulus per actual step; landings add an 8 m cue or 13 m for a hard fall. Weapon fire uses the weapon's authored noise radius. All stimuli are range checked and attenuated by obstruction.
- Damage supplies a directional clue rather than magically revealing the player to every enemy. Target velocity is estimated only from recent direct observations and capped before a brief loss-of-sight prediction.
- A saturated non-allocating raycast buffer fails closed: the enemy does not treat an ambiguous ray as a confirmed sight or firing lane.

### 2. Fire-team awareness without omniscience

EnemySquadCoordinator is scoped to the Chapter 01 runtime object. The patrol ID prefix (for example beach, station or river) defines a local fire team. Roles are assigned within each team (Anchor, Flanker, Support, Reserve; Warden is Heavy), so the first enemy on the entire island does not become the only Flanker. Intel is shared only inside that team as short delayed reports containing position, confidence and expiry.

Recipients do not receive the player's Transform or continuously updated live position. Reports arrive after a short distance-based delay and their confidence expires. This lets a nearby guard investigate a colleague's last report without making the whole island instantly aware.

Cover reservations and a separation penalty reduce multiple enemies stacking on one point. Claims expire and are released when the owning agent dies or is removed.

### 3. Tactical choices

EnemyTacticalUtility scores only actions that have passed their availability checks:

- Hold and fire: maintain a useful line and weapon range.
- Move to cover: use a NavMesh-reachable point that blocks the known threat lane but has a plausible peek lane.
- Flank: the Flanker role may seek a reachable lateral angle, avoiding close ally positions. A committed cover/flank route is not discarded merely because the maneuver temporarily blocks the enemy's direct sight; it finishes against last-known evidence.
- Advance: close distance when the preferred engagement range is not reached.
- Retreat: low-health enemies may break contact and seek distance or cover.

A short decision interval and a minimum movement commitment prevent action flicker. Navigation is still owned by NavMeshAgent; this layer only selects a tactical destination. QuietLanding suspends distant/locked brains and their NavMesh paths; reactivation resets the perception clock so disabled time cannot create an instant detection.

### 4. Combat fairness

- Shot wind-up remains visible and audible.
- A shot is revalidated against live line of sight immediately before damage.
- Hitscan damage still uses the existing IDamageable / DamageInfo pipeline.
- The enemy cannot deliberately damage the player through a wall.
- Difficulty continues to scale perception, reaction and damage from the existing settings service.
- Existing Alerted, Pan, Searching, SetTarget, Configure and Shot integration points are retained for the HUD, spatial audio and runtime actor.

## Performance and scope

The hot path uses cached raycast/collider arrays and a cached NavMeshPath. Tactical search is sampled on a slower decision tick, not performed as an unbounded per-frame search. Squad data is local, bounded by the Chapter 01 encounter and expires. There is no ML inference, cloud call, online dependency or third-party package.

This is a focused vertical-slice upgrade, not a claim that every future enemy archetype, animation, squad command or boss behavior is complete. Further complexity should be earned by profiling and encounter-specific QA.

## Tests added

EnemyTacticalUtilityTests covers cover preference under fire, Flanker selection, low-health retreat, unavailable action rejection, deterministic scoring and role assignment per authored patrol group. Existing repository invariants continue to require Search, bounded raycasts, difficulty integration and spatial audio hooks.

## Validation still required

The source changes and tests in this branch have not been compiled in Unity Editor 6000.7.1f1. EditMode/PlayMode tests, baked-NavMesh encounter observation, Android build, touch playtest, frame-time profiling and device soak must be completed before the branch is considered production-ready.

A practical Unity QA pass must include: two enemies seeing the player at different times; noise behind hard cover; losing sight while moving; one enemy taking cover while another flanks; a stuck or unreachable destination; death during a squad report; pause/resume during combat; and the same encounter on Story, Standard and Tactical difficulty.
