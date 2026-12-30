# BLACKTIDE — Adaptive Enemy Intelligence V2 (BAI-01–04)

**Status:** BAI-01 through BAI-04 source changes are integrated on the feature branch. EditMode regression tests are authored. Unity compilation, EditMode/PlayMode execution, NavMesh encounter behavior, Android IL2CPP and physical-device profiling remain **unverified**.  
**Target:** Unity 6000.7.1f1, URP 17.7, Android, offline single-player.  
**Scope:** existing BLACKTIDE enemies in Chapter 01 missions 01-01, 01-02 and 01-03. No campaign canon, mission/objective IDs, authored roster, save schema or network behavior is changed.

## 1. Architectural contract

The work extends the current deterministic hybrid AI rather than replacing it:

- `EnemyCombatBrain` remains the runtime owner and retains the FSM Patrol → Suspicious → Investigate → Search → Engage → Dead.
- `EnemyAgentMemory` remains the bounded evidence/provenance store.
- `EnemyBeliefState` remains the per-enemy probabilistic location estimate.
- `EnemySquadCoordinator` remains the only delayed squad/commander communication path.
- `EnemyTacticalUtility` remains the deterministic feasible-action selector with hysteresis.
- `NavMeshAgent`, sampled positions and complete paths remain authoritative for movement.
- Direct visual contact and the existing LOS/attack gates remain authoritative for aim and fire.

No runtime LLM, online service, neural package, second brain, new CampaignDirector, hidden player-transform query, world-ledger omniscience or save migration is added. The new models are actor-local and transient.

## 2. BAI-01 — Probabilistic belief and uncertainty-aware search

For each actor, the current belief is an isotropic Gaussian in horizontal XZ:

`p(x,z) = Normal(μ, P I₂)`

where `μ` is the estimated horizontal mean and `P` is per-axis variance in m². Existing visual, audio, damage, squad and command observations enter with channel-specific measurement uncertainty and confidence decay. Velocity prediction is capped cumulatively to 1.25 s from the last reliable direct observation; uncertainty continues to grow after motion extrapolation stops.

For an isotropic 2D Gaussian, the 95% radial uncertainty is:

`r95 = sqrt(-2 ln(0.05)) sqrt(P) ≈ 2.44774683 sqrt(P)`

This is a geometric uncertainty region, not a calibrated hit or detection probability.

Search uses deterministic radial CDF quantiles and a golden-angle sequence. The existing `NavMesh.SamplePosition`, `CalculatePath` and `PathComplete` checks must accept every destination before movement.

## 3. BAI-02 — Player movement-pattern memory

### Information boundary

`EnemyPlayerPatternMemory` learns only from spaced target positions consumed inside the existing `hasVisualContact` branch. Audio locations, damage positions, squad reports, extrapolated beliefs and hidden transforms cannot train the model.

For consecutive direct displacement directions `uₖ₋₁` and `uₖ`, signed turn is:

`θₖ = atan2(cross(uₖ₋₁,uₖ), dot(uₖ₋₁,uₖ))`

Only turns from 14° to 118° with sufficient travel are counted. The evidence weight is:

`wₖ = clamp(|θₖ| / 45°, 0.35, 1.25)`

Left/right evidence decays with a 90-second half-life and is bounded to eight effective units. A Beta prior `Beta(2,2)` prevents a single turn from becoming a strong personality. A directional preference is exposed only after at least three effective turn observations and a posterior side probability of at least 0.68.

The resulting direction rotates the search angular samples softly toward the observed likely continuation. It does **not** move the belief mean, shrink covariance, increase confidence, change search radius or bypass NavMesh. The bias is bounded to at most 22% of the angular interpolation.

This is a local behavioral prior, not player prediction or omniscient tracking.

## 4. BAI-03 — Expected information gain for tactical viewpoints

The current belief's per-axis variance is `P`. An observing viewpoint is modeled with per-axis measurement variance `R = σ²`. For an isotropic 2D Gaussian, expected differential-entropy reduction after a successful observation is:

`ΔH = ln(1 + P/R)` nats.

The runtime weights this by estimated detection probability `q(d)`, which decreases smoothly with viewpoint distance and is attenuated when the line to the belief mean is blocked:

`EIG = clamp(q(d) × ln(1 + P/R), 0, 1.5)`

The candidate viewpoint inputs are the already evaluated cover-peek, flank and advance destinations. They are generated from the last-known belief, not from the live player Transform. Candidate reachability and path completion still come from the existing NavMesh checks. The score bonus is:

`InformationBonus = 0.18 × clamp(EIG, 0, 1.5)`

The bonus can break a close tactical tie in favor of a viewpoint that is expected to reduce uncertainty. It cannot make an unavailable cover/flank option feasible, authorize a shot, or override the existing engagement/LOS rules. The value is an engineering utility estimate, not a claim of empirically calibrated sensing probability.

## 5. BAI-04 — Actor-local causal cue calibration

`EnemyCausalMemory` is a small per-agent model of whether a heard acoustic cue class has historically been followed by a directly observed target in the cue region.

Five existing stimulus classes are calibrated independently: Generic, Footstep, Landing, Weapon and Impact. At most six unresolved cues are held per actor for up to 12 seconds. Repeated nearby emissions from the same source and class are coalesced. Other BLACKTIDE agents' emissions remain valid tactical stimuli but are excluded from this player's acoustic-pattern calibration.

A later direct visual observation can corroborate at most one nearest pending cue when the location and time agree. A negative outcome is even more constrained: only a complete traversal of all authored search points may register a weak miss, and only pending cues inside the searched region and within the age window are eligible. A timeout, low-confidence early exit, unreachable NavMesh point or unrelated search region is **not** treated as evidence that the cue was false.

Each cue class starts with `Beta(2,2)`, uses a 90-second evidence half-life and holds no more than eight effective outcome units. Its resulting scale is bounded to [0.75, 1.10] and adjusts only the confidence of a subsequent acoustic cue of that class before it enters the existing belief/evidence path.

This is not a world-cause query. Enemies never read `WorldMemoryLedger`, `WorldConsequenceRuntime` or campaign truth to learn hidden outcomes. Causal calibration accepts a cue only when its source hierarchy resolves to the actual player actor (`ThirdPersonExplorer`); a world prop, environmental emitter, null/unknown source or friendly BLACKTIDE actor can still produce a tactical stimulus and be investigated, but cannot train the player's acoustic signature. The model then learns only from the player's directly sourced audio that this actor actually heard, plus that actor's own direct visual/search outcomes. It is transient and does not change saves.

## 6. Tactical integration

The tactical score remains deterministic and bounded. Cover, flank and advance can receive an information-gain bonus only when a corresponding candidate viewpoint has been evaluated. Existing role, risk tolerance, health, suppression, intel-confidence and feasibility rules remain. The existing switch margin continues to provide hysteresis.

Information gain is never a substitute for:
- visual contact for accurate attack;
- the existing first-hit/LOS resolution;
- the NavMesh reachability and complete-path gates;
- valid delayed squad intel;
- current actor health and retreat feasibility.

## 7. Lifecycle and performance constraints

- Per-agent memories are created with the actor and are not serialized.
- `SetTarget` resets target-specific belief, pattern and causal memory.
- Returning to patrol discards unresolved pending cues but retains learned per-kind outcomes for the same target/encounter.
- Search miss evidence is added only after the configured search-point sequence is exhausted.
- Pattern observations are sampled only on the existing perception cadence (currently about 9 Hz), not every rendered frame.
- Each causal memory uses three small fixed arrays for five classes and a fixed six-entry pending-cue buffer.
- Information gain evaluates only the small set of already generated tactical candidates; no scene-wide query, new raycast fan or allocation-heavy collection is introduced.
- No new third-party dependency, online call, save field or player-facing UI is added.

These are structural bounds, not measured CPU/GC/FPS results.

## 8. Regression coverage

Authored EditMode coverage includes:
- BAI-01 belief fusion, uncertainty, time ordering, prediction horizon, deterministic search and reset;
- BAI-02 direct-observation turn preference, mixed turns, long-gap handling, invalid samples and reset;
- BAI-03 entropy monotonicity, measurement precision, detection probability, range/occlusion and finite inputs;
- BAI-04 neutral prior, direct visual corroboration, completed-search miss, spatial mismatch, bounded cue storage and coalescing;
- tactical scoring influence, feasibility preservation and non-finite information values;
- a belief-search test confirming directional bias changes angle but not radial probability distance.

The 48 targeted EditMode test methods are authored across five fixtures (12 belief, 5 pattern, 6 information-utility, 7 causal-memory and 18 tactical-utility/search integration cases). They are authored, not yet executed in Unity.

## 9. Validation state and gates

| Gate | State |
|---|---|
| Source integration and read-back | Implemented on feature/blacktide-adaptive-intelligence-v2; PR #147 is open as draft |
| Roslyn syntax CI | PASS — Roslyn parsed 180 C# source files on commit 763c65874142d20865f99fb5fea28167b958677b (Unity CI run #1642) |
| Python static contract suites | PASS — 13 CausalWorldMemory tests, 238 repository tests and 6 route-graph tests |
| Repository data audits | PASS — enemy roster, character catalogue, campaign scripts, audio/loot manifests, mission layouts, world scale and Unity structure checks |
| Repository readiness gate | BLOCKED by existing project state — QuietLanding stable-objective-ID contract, missing Packages/packages-lock.json and missing Editor-generated ProjectSettings/ProjectSettings.asset |
| Unity structure warnings | 508 .meta files / 508 unique GUIDs / 0 duplicate GUIDs; 48 imported payloads still lack .meta files and require Editor review |
| Unity 6000.7.1f1 compilation | Not run |
| Unity 6000.7.1f1 compilation | Not run |
| EditMode suite | Not run |
| PlayMode / three Chapter 01 encounter scenarios | Not run |
| NavMesh/physics sensory-fairness review | Not run |
| Android IL2CPP development build | Not run |
| Device CPU, GC, memory and thermal profiling | Not run |

Do not mark BAI-01–04 production-ready until the Unity, encounter and Android gates are complete. Latest evidence is Unity CI run #1642 on commit 763c65874142d20865f99fb5fea28167b958677b: all 13 + 238 + 6 Python static suites passed, the repository data audits passed and Roslyn parsed all 180 C# files. The final scripts/validate_repo.py readiness gate still fails on the pre-existing QuietLanding stable-ID contract plus the absent Editor-generated package lock and project settings. The source-only static audit uses a pointer-only LFS checkout for this branch; it cannot verify external binary payload contents. The Unity EditMode/PlayMode runner was skipped, so none of the 48 new/extended NUnit tests have executed. No Unity semantic compilation, NavMesh runtime, Android IL2CPP or physical-device performance result is claimed.

## 10. Canon and compatibility

No Chapter 01 roster/profile identity, encounter spawn, campaign scene, mission/objective ID, authored story branch, CampaignDirector ownership, world-memory schema, save format, weapon damage, attack cadence or difficulty scaling is intentionally changed. No previously non-canon dialogue is promoted to campaign canon.
