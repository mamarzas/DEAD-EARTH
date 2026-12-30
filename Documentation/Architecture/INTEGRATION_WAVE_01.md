
# Architecture Stabilization & Integration Wave 01

**Canonical repository:** mamarzas/DEAD-EARTH  
**Main baseline inspected:** 8bd300ce4e820e8289189c1c4bcaa73e933ab5c0  
**Baseline commit time:** 2026-12-30 04:28:09 UTC  
**Unity pin:** 6000.7.1f1  
**Target:** offline single-player Android, URP  
**Status:** architecture contract and CI guard authored on a clean branch from the inspected main baseline; Unity Editor validation and feature-branch reconciliation are separate gates.

## 1. Architecture decision

Use a **modular monolith with explicit system ownership**. Do not replace the existing game with DOTS, a general-purpose dependency-injection framework, a second event bus, or a new campaign/save runtime.

The repository already has four useful assembly boundaries:

- **DeadEarth.Runtime:** runtime C# and gameplay code.
- **DeadEarth.Editor:** Editor-only tooling; references Runtime and the URP runtime assembly.
- **DeadEarth.EditTests:** Editor-only test assembly; may test Runtime and Editor tooling.
- **DeadEarth.PlayTests:** runtime-facing tests; must not reference Editor or EditMode tests.

The source contract at OWNERSHIP_CONTRACT.json records 13 canonical domain owners. The important rule is one owner per authoritative responsibility, not one class per feature. Helpers, data models and presentation adapters remain allowed; they must not become competing authorities.

### Dependency direction

~~~text
                    Unity / URP APIs
                          ↑
                  DeadEarth.Runtime
                    ↑           ↑
        DeadEarth.Editor       DeadEarth.PlayTests
          (Editor only)       (runtime-facing)
               ↑
       DeadEarth.EditTests
          (Editor only)
~~~

Runtime has no reference to Editor or either test assembly. Editor tooling cannot depend on tests. EditMode tests may reference Editor tooling. PlayMode tests stay on the runtime-facing side. Both test assemblies remain excluded from automatic production reference discovery.

### Canonical owners guarded by CI

| Domain | Authoritative owner | Rule preserved |
|---|---|---|
| Application flow | GameFlowController | Scene transitions, game phase, pause and time-scale ownership stay singular. |
| Settings | GameSettingsService | One versioned settings and settings-persistence owner. |
| Input | MobileInputService | Device input is routed through one canonical service. |
| Player movement | ThirdPersonExplorer | One root-translation owner via CharacterController. |
| Actor actions | FieldActor | Actor action/state routing remains centralized. |
| Body embodiment | ActorEmbodiment | One additive procedural embodiment layer; it does not own root motion. |
| Weapons | WeaponController | One authority for firing, ammo, reload and damage execution. |
| Enemy tactics | EnemyCombatBrain | Per-enemy perception and tactical state ownership stays canonical. |
| Campaign | CampaignDirector | One mission/objective/choice/evidence/ending progression owner. |
| Save/load | AdventureSaveSystem | One local persistence and schema-migration owner. |
| World consequences | WorldConsequenceRuntime | One runtime application path for world consequences. |
| Chapter 01 world | LandingIsland | Existing bounded sector streaming remains the world assembly owner. |
| Audio | DeadEarthAudioDirector | One semantic bus, spatial voice pool and DSP presentation owner. |

The validator checks each owner is declared exactly once in runtime source, in its canonical file and namespace. It also checks the Assembly Definition graph and duplicate assembly names. It is intentionally a static repository guard, not a Unity compiler or proof that a scene wires the owner at runtime.

## 2. Modern GitHub reference research

These repositories were inspected as architecture references. Their code is not copied into DEAD-EARTH.

### Unity official Game Programming Patterns sample

Repository: https://github.com/Unity-Technologies/game-programming-patterns-demo

Useful ideas documented by Unity include Observer, State, pooling, MVC/MVP, Factory and Command patterns. These reinforce the project's existing event-driven feedback, explicit game-flow state, object pooling and separated UI/presentation. The correct action is to keep applying these patterns where they simplify a concrete dependency, not to wrap every method in another abstraction.

### Core-Game — modern Unity 6 mobile/WebGL template

Repository: https://github.com/CoderGamester/Core-Game

The inspected README pins Unity 6000.6.6f1, URP and .NET Standard 2.1, and describes constructor injection, commands, messages, statecharts, presenter-based UI and Addressables. It is a useful reference for future isolated features and lifecycle discipline. It is not a drop-in replacement for this project: DEAD-EARTH already has GameFlowController, CampaignDirector, AdventureSaveSystem, MobileInputService and DeadEarthAudioDirector as canonical owners. Adding the template's packages now would duplicate some responsibilities and enlarge the migration surface.

### Unity DOTS / Entities official samples

Repository: https://github.com/Unity-Technologies/EntityComponentSystemSamples

The inspected samples target Unity 6.2 and the Entities 1.4 package family, demonstrating Entities, Jobs, Burst, Mathematics, Physics and Graphics. This is a credible performance tool for measured high-volume homogeneous simulation (for example, very large crowds or large-scale environmental agents). It is not a reason to migrate the authored humanoid actor, mission progression, save/load, combat state machines or UI wholesale. DEAD-EARTH is offline and single-player; multiplayer Netcode samples do not solve a current project requirement.

### Adoption decision

- **Adopt now:** assembly boundaries, explicit ownership, deterministic seams, bounded processing, testable domain math, observer/state/command/pooling patterns where already useful.
- **Defer pending measurements:** DOTS/Entities/Burst for a specifically profiled high-volume subsystem; Addressables if memory/build/streaming measurements require it; a DI container only if constructor composition becomes a concrete pain point.
- **Do not add now:** Netcode, cloud services, a second save/campaign system, another event bus, a second audio director, or wholesale architecture-template dependencies.

No package was added or upgraded by this architecture wave.

## 3. Pull request dependency and reconciliation map

Snapshot is based on GitHub PR metadata, compare results and file-level comparisons taken against main commit 8bd300ce4e820e8289189c1c4bcaa73e933ab5c0. “Ahead/behind” is commit-graph distance from GitHub compare, not a judgment that every source change is independently useful.

| PR | Workstream | Branch relationship to inspected main | Integration decision |
|---|---|---:|---|
| #147 | BLACKTIDE adaptive enemy intelligence | 17 ahead / 280 behind; diverged | Rebase/recreate onto current main, preserve the bounded BAI-01–04 behavior and tests, then resolve current EnemyCombatBrain/utility overlaps. Do not merge the stale branch directly. |
| #181 | BLACKTIDE BAI-01–04 refreshed integration | Based on current main 8bd300ce; 33 changed files | Draft PR #181 ports BAI source/test content onto the current mainline, preserves the existing EnemyCombatBrain owner, and adds a stricter player-owned acoustic-source gate. It passes repository static CI and Roslyn syntax; Unity semantic compile/EditMode/PlayMode/NavMesh and Android/device gates remain unverified. |
| #156 | Physiological breathing/heartbeat payload — original source PR | 46 ahead / 153 behind; diverged | **Source-only materializer portion reconciled by refreshed PR #184.** Keep #156 as a source reference; do not merge its mixed 24-WAV SFX/score work wholesale. The actual 16 WAV binaries remain a separate materialization/import gate. |
| #184 | Physiological WAV materializer, symlink-safe current-main port | Based on current main d0ab4c24; 6 ahead / 0 behind; 4 changed files | Draft PR #184 ports the 16-clip checksum/PCM24 materializer, 10 fixture tests, idempotent AudioImporter configuration and production documentation. Repository CI passes (338 Python tests, 24 route tests, Roslyn 192 files); Unity Editor/Android is skipped. Actual WAVs are not yet committed by this source-only PR. |
| #160 | Red Bay terrain morphology | 27 ahead / 153 behind; diverged | **Superseded in substantial part by merged #168.** Current main and the #160 branch have byte-identical RedBayTerrainMorphology.cs, morphology JSON, Python reference and the two principal reference test files. Current main's builder/audit/world-builder tests have evolved, so do not merge #160 wholesale. Re-audit any small behavior present only in its divergent revisions before closing/retargeting that PR. |
| #162 | Ajax production animation | 109 ahead / 153 behind; diverged | Its head is an ancestor of integration branch #165. Preserve it as the source workstream; do not merge it separately on top of #165. Reconcile current-main changes to actor and weapon owners during the new integration pass. |
| #163 | NAIS spatial-temporal audio | 7 ahead / 153 behind; diverged | Its head is also an ancestor of #165. Keep one audio director and one timing scheduler. Do not merge it separately on top of #165. |
| #165 | Ajax + NAIS combined integration | 317 ahead / 153 behind; diverged | It contains the #162 and #163 ancestry plus further integration work. Treat it as the primary integration evidence set, not as a ready-to-merge branch. Reconcile its 111-file diff against current main and validate actor/weapon/audio ownership. |
| #170 | NAIS + weapon asset integration | 32 ahead / 144 behind; diverged | Sibling of #165 from a common base at the #163 head. It contains unique weapon model/definition/import work but overlaps #165 in audio, WeaponController, FieldActor, movement and field data. Port only reviewed weapon-asset deltas onto the refreshed combined integration branch; do not merge the 80-file branch wholesale. |
| #161 | Cloud Unity workstation refresh | 47 ahead / 153 behind; diverged | Separate infrastructure workstream; no dependency for the runtime ownership contract. Review only after checking its unique runner/resource value against current Actions. |
| #178 | Transactional Red Bay CC0 installer | 45 ahead / 1 behind; diverged, reported mergeable at snapshot | Recent asset-pipeline work; keep separate from runtime architecture. Review its asset provenance, rollback and import gates on its own PR. Do not let it silently change gameplay ownership. |
| #168 | Red Bay morphology/ecology/PBR consolidation | merged | Canonical main source for its 80-file Red Bay consolidation. |
| #24 | Full uploaded archive layout | 748 changed files, 50k+ additions; not mergeable | Do not overlay/merge wholesale. Root project is canonical; staged and nested project copies are not runtime roots. |
| #136 | Unity CI / LFS isolation | 40 commits on an older base, not mergeable | Verify each useful workflow change against the current main workflow before considering any small transplant. |

### Proven ancestry and overlap

- GitHub compare identifies #162 head 06655695ad525f7eed55060cc9a3666c9ec1ebb7 as the merge base of #165 and #163 head c2f9cd5d98de4b8f1f3668bcb413c02ea7f4c25d as the merge base of #170 versus #165. This supports the ancestry/sibling relationship above.
- #165 and #170 both edit DeadEarthAudioDirector.cs, WeaponController.cs, FieldActor.cs, ThirdPersonExplorer.cs and FieldData.cs. These are explicit conflict hotspots and must be reconciled by semantic owner, not file-copy order.
- #168's merged tree already contains the Red Bay morphology contract and core evaluator that also appear in #160. The merged builder/audit code is not identical to #160's divergent versions; current main is the authoritative side to preserve.

## 4. Ordered integration waves

### Wave 0 — baseline and guard (this branch)

1. Start from the inspected current main commit.
2. Add the source-of-truth ownership registry.
3. Add a deterministic static validator for assembly references and owner uniqueness/path/namespace.
4. Add regression tests for invalid dependency directions, missing/duplicate owners and global-namespace owners.
5. Run the new validator and Python tests in GitHub Actions on this branch.

Acceptance: the contract is present and the candidate's repository CI is green. This does not claim Unity semantic compilation or PlayMode success.

### Wave 1 — independent runtime feature reconciliation

1. Review #181 (refreshed BLACKTIDE BAI-01–04) as the current-main AI integration candidate; keep original #147 as a source reference.
2. Review #184 for the isolated physiological WAV materializer and importer fix; keep original #156 as a source reference. Materialize the real 16 masters and run the pinned Unity import/listening gates separately.
3. Compare each exact diff against the owner contract and existing runtime changes.
4. Run targeted reference tests and full repository static suite on each candidate.
5. Combine only after each source branch has a clean, reviewable diff and no duplicate owner.

### Wave 2 — Ajax + NAIS integration

1. Recreate an integration branch from current main.
2. Port #162 then #163 by semantic commit/file selection, preserving the ancestor relationship represented by #165.
3. Resolve the 5 shared Runtime hotspots using one explicit owner each.
4. Port only the reviewed, unique weapon-asset delta from #170.
5. Keep candidate Ajax prefab protected; preserve existing player-prefab identity/GUIDs and current save/campaign owners.
6. Run animation/audio mathematical harnesses and repository suites; keep Editor/device gates visibly pending.

### Wave 3 — content and workstation branches

Review #157/#178 and #161 independently against current main. No environmental or tooling feature should be merged merely because it makes a CI job green; each needs its own asset/source evidence and bounded rollback.

### Merge policy

No force push, no bulk merge, no automatic PR close and no direct write to main in this wave. Each new integration candidate must be based on a current main SHA, have its changed-file set and conflict hotspots reviewed, pass repository-level CI, and retain separate Unity compile/EditMode/PlayMode/Android/device gates. PR merge remains a separate owner decision after those checks.

## 5. CI contract and limitations

Run from the repository root:

~~~bash
python scripts/audit_architecture_contract.py
python -m unittest discover -s scripts/tests -p "test_*.py" -v
python scripts/validate_repo.py
dotnet run --configuration Release --project Tools/CSharpSyntaxGate/CSharpSyntaxGate.csproj -- .
~~~

The first command validates the ownership/assembly manifest. The test command proves the Python contract behavior and repository regression suite. The static repository validator and Roslyn syntax gate remain source-level checks only.

At this baseline, Packages/packages-lock.json and ProjectSettings/ProjectSettings.asset are absent. Unity Editor 6000.7.1f1 import/semantic compilation, EditMode/PlayMode execution, Android ARM64 IL2CPP build and physical-device profiling are therefore not evidenced by this architecture wave. Do not infer them from a green static job.

## 6. Reference links

- Unity patterns: https://github.com/Unity-Technologies/game-programming-patterns-demo
- Core-Game template: https://github.com/CoderGamester/Core-Game
- Unity DOTS samples: https://github.com/Unity-Technologies/EntityComponentSystemSamples
- DEAD-EARTH canonical repository: https://github.com/mamarzas/DEAD-EARTH


## Update — current-main BLACKTIDE reconciliation

PR #181 (`integration/blacktide-bai-mainline-2026-12-30`) has been created as a separate draft from the same current-main baseline. It replaces the unsafe direct merge of stale #147 with a 33-file reviewed port. The refreshed branch includes the four BAI models, search completion rules, EnemyCombatBrain/EnemyTacticalUtility integration, EditMode fixtures, Persian specs and a new source-provenance guard. The guard prevents environmental/world-interactable sounds from training player acoustic behavior while preserving their normal tactical investigation effect. Current PR #181 CI evidence: repository static job success (332 Python tests and 24 route-graph tests), Roslyn syntax success (204 C# files, syntax only), and Unity/Android validation skipped. See https://github.com/mamarzas/DEAD-EARTH/pull/181.


## Current-main synchronization and CI evidence — 2026-12-30

The canonical main head advanced after the first feature branches were created. Both architecture candidates have now been synchronized with the latest mainline through explicit two-parent merge commits; no force update was used.

- Current main: `d0ab4c24a0b71203a211e2bf87aeb891eb6f0b09`.
- PR #180 branch head: `6daa77eb7c4f4670c97b18564293d0e4c5dfc65a`; merge base equals current main; 15 commits ahead / 0 behind; 7 changed files; GitHub reports mergeable.
- PR #181 branch head: `74f897e656e5e1110e3d78e99ddeb034e38ef5c3`; merge base equals current main; 39 commits ahead / 0 behind; 33 changed files; GitHub reports mergeable.

### Exact-head validation

**PR #180 — Unity CI run 52681702674**
- Repository invariants/readiness: success.
- Architecture contract validator: PASS.
- Architecture-specific Python suite: 13 tests passed.
- Full repository Python suite: 340 tests passed.
- Route graph suite: 24 tests passed.
- Roslyn syntax: PASS, 192 C# files parsed; syntax only.
- Encounter policy harness: 333 assertions passed.
- Mobile runtime budget harness: 22 assertions passed.
- Gated Unity Editor tests / Android build: skipped.

**PR #181 — Unity CI run 52681716959**
- Repository invariants/readiness: success.
- BAI acoustic source-ownership Python checks: all 3 passed.
- Full repository Python suite: 332 tests passed.
- Route graph suite: 24 tests passed.
- Roslyn syntax: PASS, 204 C# files parsed; syntax only.
- Encounter policy harness: 333 assertions passed.
- Mobile runtime budget harness: 22 assertions passed.
- Gated Unity Editor tests / Android build: skipped.

A separate physiology-model CI job on the #181 branch also completed successfully (run 52681716929). This is a source/model compile harness, not Unity Editor semantic compilation or physiological audio listening QA.

The Unity jobs remain skipped because generated project state/package lock and licensed Editor/device validation have not been established. These successful checks are repository/static evidence only. Both PRs remain **Draft** and unmerged.


### Update — physiological audio materializer reconciliation

The source-only portion of original PR #156 has been selectively ported in current-main PR #184 (`integration/physiological-audio-mainline-2026-12-30`). This keeps the materializer for exactly sixteen checksum-pinned player breathing/heartbeat clips, its synthetic archive tests, and the Editor idempotence fix that configures AudioImporter settings when the files already exist. PR #184 intentionally excludes Red Bay SFX/score cue assets and excludes the 16 binary WAV payloads at this stage.

PR #184 exact-head CI evidence (head `ec0b8a346bcb7c8e087ff22d2667ee42587685ae`, run [#52682203088](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52682203088)): repository/readiness PASS, 338 Python tests passed, 24 route graph tests passed, Roslyn syntax PASS (192 C# files), encounter/mobile policy harnesses PASS (333/22 assertions). Unity Editor/Android validation was skipped. The materializer test suite includes the 16-file synthetic archive path and symlink escape protection. The external source archive and real payloads have not yet been materialized in this PR.
