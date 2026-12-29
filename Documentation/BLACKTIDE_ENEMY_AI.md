# BLACKTIDE — Chapter 01 Living Enemy Intelligence

**Status:** the existing deterministic squad AI plus BAI-01–04 adaptive intelligence are source-integrated on feature/blacktide-adaptive-intelligence-v2 (draft PR #147). The 48 BAI-focused EditMode test methods are authored but not executed. Static Python contract suites and Roslyn syntax parsing pass; the repository readiness gate reports existing project blockers. Unity compilation, Play Mode, NavMesh and Android/device validation remain unverified.  
**Target:** Unity 6000.7.1f1, URP, Android, offline single-player.  
**Canonical scope:** Chapter 01 missions 01-01, 01-02 and 01-03. The design preserves the existing Dead Earth / Red Bay / Eldraski narrative and does not add the previously improvised Harlan/Neda plot as canon.

## Production result

- 50 authored BLACKTIDE enemy appearances across three playable missions: 17 / 17 / 16.
- 50 unique bilingual runtime profiles, each keyed by the same stable ID as its spawn entry.
- 20 BLACKTIDE role/visual archetypes, plus 7 SURVIVORS and 7 INFECTED definitions in the 34-entry character catalog.
- Seven operational units and eight tactical squads; the coastal observation unit has two separately identified squads.
- The current runtime still uses the existing Sentry and Warden model families. The 20 archetypes are not 20 newly generated, rigged or imported models. No new voice recordings are claimed.

The 50 are chapter-wide authored presences, not 50 fully simulated agents running simultaneously. Existing QuietLanding suspension and NavMesh path stopping remain the distance/performance gate.

## Architecture decision

The implementation extends the existing deterministic hybrid AI. It does not add a second brain, neural inference, runtime LLM, cloud dependency, third-party AI package or network service.

1. Existing FSM owns lifecycle: Patrol → Suspicious → Investigate → Search → Engage → Dead.
2. Perception remains evidence-based and imperfect.
3. EnemyAgentMemory stores bounded, provenance-aware evidence.
4. EnemySquadCoordinator delivers delayed local reports and commander-only command relays.
5. EnemyTacticalUtility scores only currently feasible actions and incorporates profile risk tolerance.
6. Patrol routine pauses use existing Look/Listen animation states; no new animation clips are fabricated.

Suppression and wounded condition are overlays, not new top-level FSM states: damage sets a short suppression window and the existing FieldActor animation bridge requests Hit; the wounded flag derives from current health.

## Individual evidence memory

Each EnemyCombatBrain owns one EnemyAgentMemory with a hard capacity of eight records. Records store:
- transmission/evidence kind and original source evidence kind;
- observed world position and confidence;
- source profile ID and source runtime ID;
- observation time and expiry time;
- whether the record came through a command relay.

Evidence channels are Visual, Audio, Damage, SquadReport, CommandRelay and Environment. Confidence decays exponentially:

C(t) = C0 × exp(-lambda_kind × (t - t0))

Initial decay coefficients are tuning defaults, not measured probabilities:
- Visual: 0.055
- Audio: 0.22
- Damage: 0.13
- SquadReport: 0.19
- CommandRelay: 0.29
- Environment: 0.16

Expired or near-zero records are pruned every 0.5 seconds. Repeated evidence from the same source, channel and nearby position merges into one record; repeated radio packets do not become multiple independent witnesses. When full, the weakest decayed record is evicted.

The memory stores evidence, not a player Transform. An expired or spatially unrelated record cannot be promoted back into a valid target location by the legacy confidence scalar.

## Squad and command intelligence

Each profile now supplies squadId, commandGroupId, isCommander, knowledgeTier and relationshipGroup.

Seven operational units:
- Coastal Observation — 6
- Forest Trackers — 7
- Deep Recon — 6
- Perimeter Security — 8
- Blacksite Garrison — 9
- Rapid Response — 7
- River Interdiction — 7

The Coastal Observation unit uses two tactical squads, so the runtime data has eight distinct squad IDs.

### Local squad reports
- Same-squad recipients only.
- Default communication range: 34 m.
- Delivery delay: 0.10 s + distance × 0.014.
- Default report lifetime: 6.5 s.
- Maximum 8 pending messages per recipient; maximum 96 messages in the coordinator.
- Same-origin/same-kind reports coalesce; one observer is not counted as several witnesses.

### Command relay
- Only a registered commander can relay.
- Relay recipients must also be commanders in the same commandGroupId.
- Ordinary members do not receive command-wide reports.
- A relay preserves the original source ID/profile and source evidence kind.
- A command relay is terminal and cannot be relayed again.
- Default relay delay: 0.48 s + distance × 0.018.
- Default confidence multiplier: 0.78.

These values are initial deterministic tuning defaults. They require encounter tuning after the deferred Unity QA stage.

## Personality and decision-making

Profiles include bounded values for vigilanceScale, patienceScale, memoryScale, listeningScale, communicationBias, riskTolerance, teamTrust and routinePauseMin/routinePauseMax.

Runtime clamps prevent extreme values. Vigilance changes detection build time; patience and memory change evidence persistence; listening changes hearing sensitivity; communication bias changes report cadence; teamTrust adjusts how strongly an agent weights incoming intel; riskTolerance shifts the relative utility of cover, flank, advance and retreat.

The tactical selector remains deterministic. Risk tolerance changes scores but cannot make an unavailable cover, flank or retreat destination feasible.

## Patrol life and suppression

At a patrol waypoint, the agent stops for a deterministic per-profile/per-waypoint interval derived from its stable profile ID and patrol index. The profile selects an existing Look or Listen clip based on routineStyle. Initial profile pauses range from 1.15 to 2.85 seconds.

This provides a low-cost rhythm change without inventing animations. Drinking, talking in pairs, repairing equipment or complex object interactions are not claimed as runtime-complete because their clips and event hooks are not present in the current actor adapter.

Damage applies a 0.62-second suppression overlay and exposes a wounded condition when health falls below 65%. FieldActor routes suppression to the existing Hit action.

## Narrative and roster contract

The 20 BLACKTIDE archetypes are role/visual templates, not a promise of 20 unique meshes:
BT-01 Scout; BT-02 Rifleman; BT-03 Lookout; BT-04 Patrol Lead; BT-05 Heavy Guard; BT-06 Flanker; BT-07 Field Medic; BT-08 Radio Technician; BT-09 Rain Patrol; BT-10 Night Patrol; BT-11 Veteran; BT-12 Breacher; BT-13 Signal Interceptor; BT-14 Breach Specialist; BT-15 Tracker; BT-16 Detention Warden; BT-17 Communications Officer; BT-18 Dock Enforcer; BT-19 Purge Liaison; BT-20 Evidence Custodian.

The 50 runtime profiles add individual names, call signs, bilingual biographies/tasks/callouts, unit membership, commander status and behavioral tuning. The long-form character arcs remain in the Persian Character Dossier and the Chapter 01 Encounter Bible.

BLACKTIDE remains human. INFECTED is a separate family; a corrupted soldier is not silently added to human patrols.

## Asset and audio truth

- Runtime model families currently referenced: Sentry and Warden.
- 20 BLACKTIDE archetypes and 34 total archetype definitions are data/design entries.
- BT-19 and BT-20 have detailed character-generation prompts; no new 3D models were generated in this pass.
- Rig, skin weights, UVs, PBR maps, deformation, LOD, prefab wiring and Android memory acceptance remain pending for new models.
- Bilingual callout strings exist in the profiles. New voice recordings, radio foley, weapon sounds or music have not been generated in this pass.

Character art remains grounded southern-Caspian coastal-collapse realism: natural pores, skin microtexture, subtle redness, spots and asymmetry; no plastic retouching; salt bloom, wet fabric, mud, abrasion, repaired seams and oxidized fasteners.

## Regression coverage added

- EnemyAgentMemoryTests: bounded capacity, source merge, channel decay, provenance preservation, expiry pruning and spatial radius.
- EnemySquadCoordinatorTests: same-source report coalescing, bounded queue, commander-only relay and no command-wide intel for ordinary members.
- EnemyTacticalUtilityTests: role utility, risk tolerance, feasibility, suppression and hysteresis.
- EnemyCharacterProfileTests: 50 unique bilingual profiles, required identity/behavior fields and bounded tuning.
- CharacterArchetypeCatalogTests: 34 unique definitions and exact 20/7/7 faction distribution.
- Python static audits: 50 spawn/profile mapping, 17/17/16 mission counts, 20 BLACKTIDE archetypes, and runtime model-family inventory.

Tests have been authored but Unity EditMode tests have not been run.

## Deferred validation boundary

Do not run these during the asset-production phase:
- Unity Editor compilation and prefab/scene validation;
- Play Mode and runtime encounter observation;
- NavMesh bake/validation and physics runtime;
- Android build, device FPS/memory/thermal profiling;
- visual QA and animation deformation review inside Unity.

Those are final integration gates. Repository JSON/Python static validation is allowed now. No claim of Unity-verified or device-verified behavior is made.


## BAI-01 — belief-driven investigation and search

The implementation extends the existing EnemyCombatBrain; it does not add a second enemy brain, runtime LLM, cloud dependency or save owner.

- EnemyBeliefState maintains a bounded 2D XZ Gaussian belief, damped horizontal velocity, confidence and uncertainty.
- Visual, audio, damage, same-squad and command-relay observations enter with channel-specific measurement noise and confidence decay.
- Prediction is capped to 1.25 seconds; positional variance grows while confidence decays.
- A 95% radial uncertainty estimate drives deterministic radial-quantile search points. The existing NavMesh.SamplePosition, CalculatePath and PathComplete gates remain authoritative.
- Direct visual contact still owns precise aiming and firing. Belief estimates are used for investigation and search after visual contact is lost.
- Belief is transient and resets on target reassignment / return to patrol; no save schema change is introduced.

Detailed equations, sensor assumptions, runtime flow, mobile budgets and acceptance criteria:
[Documentation/BLACKTIDE_ADAPTIVE_INTELLIGENCE_V1_FA.md](BLACKTIDE_ADAPTIVE_INTELLIGENCE_V1_FA.md).

**Validation boundary:** source and EditMode tests are present on the feature branch. Tests have not been run in Unity. PlayMode, NavMesh, Android IL2CPP, device performance and sensory fairness remain open gates.


## BAI-02–04 — adaptive pattern, information and causal reasoning

- **BAI-02 — Player Behavior Pattern Memory:** a per-enemy bounded Beta evidence model learns left/right turning tendency only from spaced direct-visual position samples. A qualified preference subtly biases the angular ordering of later search points; it cannot move the belief mean, alter uncertainty or bypass NavMesh.
- **BAI-03 — Expected Information Gain:** cover-peek, flank and advance viewpoints receive a bounded `q × ln(1 + P/R)` nats estimate from the last-known belief. The score favors a feasible position expected to reduce uncertainty without authorizing fire or inventing a reachable action.
- **BAI-04 — Causal Cue Calibration:** each enemy locally links heard acoustic cue classes to subsequent direct visual confirmation or a completed bounded search miss. The memory is transient, six-pending-cue bounded and never reads the global WorldMemoryLedger or campaign hidden state.

Detailed equations, Bayesian priors, buffer limits, cue resolution windows, lifecycle and test gates:
[Documentation/BLACKTIDE_ADAPTIVE_INTELLIGENCE_V2_FA.md](BLACKTIDE_ADAPTIVE_INTELLIGENCE_V2_FA.md).

**Validation boundary:** source and regression tests are authored on the branch. They have not been executed in Unity. The last observed Unity CI run failed before tests/compilation because Git LFS objects referenced by the checkout returned HTTP 404. Unity EditMode/PlayMode, NavMesh, Android IL2CPP, sensory fairness and physical-device performance remain open gates.

## Latest automated validation evidence

Unity CI run #1642 on commit 763c65874142d20865f99fb5fea28167b958677b produced the following results:

- **PASS:** 13 CausalWorldMemory reference-model tests.
- **PASS:** 238 repository Python regression/contract tests.
- **PASS:** 6 Route Graph contract tests.
- **PASS:** enemy roster and profile mapping, 34-entry character catalogue, campaign director scripts, audio/loot catalogues, physiological audio contract, cinematic manifest, mission scene/layout data, world scale and Unity structure audits.
- **PASS:** Roslyn syntax parser across 180 C# files.
- **PASS with warnings:** Unity structure audit found 508 .meta files with 508 unique GUIDs and zero duplicates, but 48 imported payloads still require Unity-generated/reviewed metadata.
- **BLOCKED:** the final repository-readiness gate detects a pre-existing QuietLanding requirement to use stable objective IDs instead of array positions, plus missing Editor-generated Packages/packages-lock.json and ProjectSettings/ProjectSettings.asset.
- **NOT RUN:** Unity Editor semantic compilation, the 48 BAI EditMode tests, PlayMode encounter tests, NavMesh runtime QA, Android IL2CPP and device profiling.

The CI source-only checkout intentionally skips external LFS hydration for this C#-only branch. The Unity player-validation job remains a full project/LFS checkout and was skipped because the repository-readiness job did not pass. These static results do not imply that binary asset payloads or Unity runtime behavior were verified.
