# DEAD-EARTH — Integrated remediation and acceptance status

**Updated:** 2026-12-28  
**Canonical repository:** `mamarzas/DEAD-EARTH`  
**Canonical project:** repository-root Unity project  
**Pinned editor:** Unity 6000.7.1f1  
**Remediation branch:** `fix/ci-lfs-isolation-2026-12-28`  
**Pull request:** #136 — Decouple Unity CI from quarantined Git LFS assets  
**Audited base commit:** `15134df08dfc5cd297affd42e7a76525e047892a`  
**Latest statically validated PR head:** `65ceb28ea516937817d500229d5370755353bfc6`

This record separates repository/source fixes from Unity Editor, binary-source and physical-device acceptance. A static pass, a source file, a design record or a generated scene file is not treated as runtime acceptance.

## 1. Confirmed root causes

### Runtime CI was incorrectly coupled to quarantined LFS intake

The main-branch CI run `52203677962` stopped during checkout before running repository tests or C# parsing. GitHub Actions attempted to hydrate 29 external source packages under `AssetStaging/SourceAssets`; the Git LFS endpoint returned HTTP 404 for the referenced objects.

That directory is explicitly a non-runtime quarantine. Its packages must not be a prerequisite for compiling or validating the canonical Unity project. The four runtime enemy payloads and other canonical model bytes under `Assets/Resources/Models/` are tracked Git blobs, not those external LFS objects.

### Mission target behavior still depended on parallel array positions

`QuietLanding` used an active target index to select a parallel GameObject list. The runtime contract validator already required mission-specific logic to be driven by stable objective IDs. The source and test assumptions were inconsistent, and the index-based model binding was fragile when mission data is reordered or expanded.

### Production gates were reported separately from source completion

The root project has source systems and authored data, but the pinned Unity-generated package lock and project settings are absent. Therefore the gated Unity/Android workflow cannot execute. This is a genuine project reproducibility/acceptance blocker, not a reason to synthesize those files by hand.

## 2. Changes implemented on the remediation branch

1. **Separated runtime CI from quarantined LFS.** The repository workflow checks out without blanket LFS hydration, then selectively runs `git lfs pull --include="Assets/**"`. The C# syntax job uses no LFS at all. The separate forensic workflow also hydrates `Assets/**` before scanning, then attempts the external quarantine independently. Future `.glb`, `.fbx` or `.bytes` runtime imports therefore remain supported by the root `.gitattributes` policy without making the quarantined intake a prerequisite.
2. **Added an LFS quarantine-boundary validator.** `Tools/AssetForensics/lfs_pointer_inventory.py` validates pointer syntax and enforces that LFS pointer files remain under `AssetStaging/SourceAssets/`. It is read-only and never fabricates, rewrites or removes payloads.
3. **Made forensic intake failures diagnosable.** The separate asset-forensic workflow inventories pointer IDs before trying one explicit hydration. If the original objects are still missing, it preserves the inventory report as an artifact and fails explicitly after the report upload. It does not silently convert missing assets into success.
4. **Added regression coverage.** Standard-library tests cover valid and malformed LFS pointers, quarantine enforcement and hydrated-payload checks. CI assertions now verify the runtime/LFS separation rather than requiring the old, unsafe `lfs: true` checkout behavior.
5. **Validated mission objective records before world startup.** The active mission's target set is rejected before map creation if it contains null records, blank/duplicate IDs, blank model keys, repeated campaign objective IDs or missing mappings from a campaign objective ID to a scene target. Invalid mission data returns safely to the menu instead of allowing later systems to dereference partial target arrays. The spawn loop also retains per-record guards, so an unavailable runtime model cannot create an orphaned objective entry.
6. **Added EditMode regression coverage for objective validation.** Tests exercise all 15 canonical mission fallback datasets and explicitly reject null, duplicate, blank-ID, model-less, unmapped and duplicate campaign objective records.
7. **Refactored mission target lookup to stable IDs.** `QuietLanding` now maps objective IDs to their spawned GameObjects, resolves the active objective by the canonical `CampaignMission.objectiveIds` order, and builds objective visibility from the campaign's stable IDs. Range checks, relay distance and interaction focus use ID lookups rather than matching entries in two parallel arrays.
8. **Updated the Red Bay regression contract.** Tests now assert ground-resolved player spawning and stable-ID objective lookup rather than stale positional assumptions.
9. **Corrected the Red Bay SFX installer checksum.** The `DE_Quarantine_Gate.wav` SHA-256 literal was 62 characters and did not match the archive. It is now the correct 64-character digest, independently checked against the archive checksum list and package manifest. A regression test parses all six installer specs, checks their SHA-256 values and verifies each ID/path/bus against the runtime audio manifest.
10. **Documented the boundary and release gates.** The README links this report; no release-readiness claim is inferred from source presence.

## 3. Verification actually completed

GitHub Actions run [52223367764](https://github.com/mamarzas/DEAD-EARTH/actions/runs/52223367764), on PR head `dcfbfbe7280ba86a5c200b350b3f2a6cb579c644`, completed with:

| Check | Result | Interpretation |
|---|---|---|
| LFS pointer quarantine inventory | PASS | No LFS pointers were found outside the allowed quarantine |
| Causal World Memory reference tests | PASS | Static/reference-model checks only |
| Enemy asset audit tests | PASS | Authored inventory and repository contracts pass |
| Route graph / Tools tests | PASS | Includes the LFS pointer inventory and stable-ID mission target tests |
| Objective startup validator | Source + EditMode tests added | All 15 fallback mission datasets are covered by a Unity EditMode regression test, including direct resource-path checks for each fallback model; malformed target data cases are explicitly tested in source but Unity has not executed the tests yet |
| Installer checksum regression | PASS | Confirms all six Red Bay SFX SHA-256 literals are 64-character hashes matching the pinned source master manifest |
| 50 Chapter 01 enemy-presence/profile audit | PASS | Authored data is internally consistent; it does not mean 50 unique models |
| 34-character design catalogue audit | PASS | Catalogue consistency only; it does not mean models are generated |
| Campaign director script validation | PASS | Authored campaign data and dialogue contracts pass |
| Audio manifest / loot catalogue validation | PASS | Manifest and catalogue contracts pass; does not prove listening QA |
| Physiological audio contract validation | PASS | 16 pinned asset definitions and runtime keys are consistent; actual Unity Resources installation is separate |
| Cinematic asset manifest validation | PASS | Specifications are valid; listed not-generated/not-imported assets remain unproduced |
| 15 mission scene/layout validation | PASS | Scene files, registrations, layouts and IDs pass static validation; not proof of final playable levels |
| Campaign world-scale validation | PASS | Authored world profiles and coordinate mappings pass static validation |
| Unity structure/GUID audit | PASS | 500 metadata files, 500 unique GUIDs, zero duplicate GUIDs, zero missing core metadata, 16 build-scene entries and zero unresolved script GUIDs |
| Repository invariant/readiness validation | PASS | Static checks pass; readiness outputs still report Unity and Android as not ready |
| Roslyn C# syntax validation | PASS | Syntax parsing only; not Unity semantic compilation |
| Unity EditMode/PlayMode and Android build job | SKIPPED by workflow trigger gate | This job runs only after a manual `workflow_dispatch` with `run_unity_validation=true`. It also requires a configured `UNITY_LICENSE`; ordinary PR validation does not execute Unity. Editor-generated lock/settings remain absent and have not yet been bootstrapped. |

The structural audit also reports **48 importable payload files without `.meta` files**. These must be imported by Unity 6000.7.1f1 so that Unity generates metadata, then reviewed and committed. The static audit does not invent GUIDs.

## 4. Asset source recovery — new verification

The canonical physiological-audio source archive referenced by the project manifest and existing Unity installer is reachable from its declared source. I downloaded it in an isolated tool environment and independently checked all 16 WAV files against the repository's pinned SHA-256 manifest.

Verified:
- archive download: HTTP 200; 9,873,948 bytes;
- 16 of 16 expected WAV payloads found;
- all 16 SHA-256 values match the checked-in manifest;
- all 16 are mono, 48 kHz, signed 24-bit PCM;
- all durations match the manifest;
- heartbeat loops preserve the authored 12-beat timing at 75, 105, 135 and 165 BPM.

**Additional waveform check:** all seven loop beds have matching zero-valued first/last samples in the PCM masters; the simple sample-boundary discontinuity check flagged zero possible loop clicks across all 16 clips. Measured sample peaks range from -17.75 to -7.25 dBFS, and absolute DC offsets remain below 0.001 full scale. This is a numerical preflight, not a listening test.

**Important boundary:** this validates the original source archive and payloads, not their installation in the Unity project. The existing menu command `DEAD-EARTH → Audio → Install Chapter 01 Audio Packs` runs both the six Red Bay generated SFX pack installer and the 16-clip physiology installer; the dedicated physiology command `DEAD-EARTH → Audio → Install Physiological Audio Pack v1` is also available. These perform checksum-guarded download, import and post-import validation inside Unity. The static CI report still shows the runtime payload at **0/16 installed** because the Editor installer has not run in this project checkout. Listening QA and Android playback/spatialization checks also remain open.

### Red Bay one-shot SFX masters

The original Red Bay SFX archive referenced by `RedBayGeneratedSfxInstaller.cs` was downloaded and independently verified after fixing the installer digest.

Verified:
- archive download: HTTP 200; 6,716,756 bytes;
- six of six installer entries are present;
- all six SHA-256 values now match the corrected Unity installer, archive `SHA256SUMS.txt` and package manifest;
- all six are stereo, 48 kHz, signed 16-bit PCM;
- all six match the declared duration of 4.000229 s (within the installer tolerance);
- the package manifest's `truePeakDbfs` values meet its stated ceiling.

The checksum fix is important: before the repair, the Red Bay pack installer would deterministically reject the Quarantine Gate master even though the archive and manifest contained the correct file. The regression test now prevents this from recurring.

**Important boundary:** these WAVs have only been verified as source masters. They have not yet been imported into `Assets/Resources/Audio/SFX/Generated` by Unity, and no listening/mix/Play Mode/Android playback result is claimed.

## 5. Remaining blockers and content production

| Domain | Verified repository state | Work still required |
|---|---|---|
| Git LFS intake | 29 package pointers remain in `AssetStaging/SourceAssets/`; the referenced objects previously returned HTTP 404 | Recover the exact original payloads from their authoritative source/backup, verify against `AssetStaging/SHA256SUMS.txt`, rerun the forensic audit. Do not generate substitutes or delete the quarantine |
| Unity reproducibility | `Packages/manifest.json` and editor version pin exist | Open with Unity 6000.7.1f1; resolve packages and commit Editor-generated `Packages/packages-lock.json` and `ProjectSettings/ProjectSettings.asset` |
| Unity import metadata | 48 importable payloads lack `.meta` | Let the pinned Editor create metadata; inspect GUID stability and commit the generated files |
| Unity runtime QA | CI currently only proves static invariants and C# syntax | Clean import, semantic compilation, EditMode, PlayMode, scene generation and test-result artifacts from Unity Editor |
| Red Bay world | Builders, terrain profiles, PBR generation, weather, sector streaming and navigation code exist | Execute the Chapter 01 world installer in Unity; inspect terrain, coast, foliage, buildings, collisions and baked NavMesh; play all three Chapter 01 missions |
| Enemy models | 50 encounter entries and 50 profiles; two runtime families: Sentry and Warden | Production target audit expects five shared model families: three more are absent. The 34-entry character catalogue remains design data; 33 models are not generated and one candidate needs review. Each new model requires provenance, licence, rig, animation, prefab and device QA |
| Campaign environments | 5 chapters / 15 mission records; 15 mission scenes registered | Only Chapter 01 is the wired playable chapter; later scene files are template-derived blockouts/data-driven layouts, not fourteen finished bespoke environments |
| World Memory | First Echo Trace discovery slice records a bounded event and provenance-linked player observation | Actor perception and memory, evidence-family inference, competing hypotheses, uncertainty decay, regional consequences and full medical-incident wiring |
| Main audio | Audio event manifest and runtime routing exist; static validator reports 129 files present and 8 Editor-generated files pending | Generate/import the eight manifest-driven assets through the approved Editor pipeline, then perform listening, mix, transition, spatialization and device QA |
| Physiological audio | Exact 16-file source archive and checksums independently verified; installer exists | Run the Unity Editor installer; validate imported Resources, state transitions and playback on target devices |
| Red Bay SFX | Exact six-file source archive and hashes verified; malformed Quarantine Gate checksum fixed in PR #136 | Run the Unity Editor installer and validator; perform listening/mix, gameplay trigger, Play Mode and Android playback QA |
| Cinematic / animation | Cinematic asset manifest is structurally valid | The ten scoped cinematic asset specifications remain marked not generated/imported; author, stage and validate the actual assets |
| Android | Build configuration and workflow source exist | Configure Unity license and prerequisites; build ARM64 IL2CPP; test lifecycle, save/load, input, audio, thermal behavior, memory and frame times on physical devices |

## 6. Required execution order

1. Keep the CI/LFS separation change isolated in PR #136 until the Unity-side semantic compile and affected PlayMode tests can be run on the pinned Editor.
2. Restore the exact 29 external LFS objects and verify their SHA-256 manifest; keep intake quarantined until each individual package passes provenance, licence and technical review.
3. Open the root project in Unity 6000.7.1f1, resolve packages, generate the package lock and project settings, and allow Unity to generate missing asset metadata.
4. Run the existing physiological-audio installer and approved audio asset-generation/install steps; retain their reports and perform listening QA.
5. Execute the Red Bay Editor builder, inspect its generated audit, then run all three Chapter 01 missions in Play Mode.
6. Configure the GitHub Actions `UNITY_LICENSE` secret, then manually dispatch the **Unity CI** workflow with `run_unity_validation=true`. The job will selectively hydrate `Assets/**`, open the project in Unity 6000.7.1f1 (allowing Editor/Package Manager bootstrap of missing lock/settings), and execute EditMode/PlayMode tests. Retain the exact commit, Editor logs and test artifacts.
7. After Unity tests pass, let the same gated workflow build Android ARM64 IL2CPP; then profile at least one minimum-supported and one mid-tier physical device.
8. Only after these gates pass, promote reviewed/licensed character and environment assets, finish later-chapter environments, cinematic/animation work and final production QA.

## 7. Completion rule

The PR has repaired the CI/LFS coupling and made the repository's static validation pass. It also removes fragile positional objective-to-model binding from `QuietLanding`, rejects malformed/duplicate objective spawns, and fixes the Red Bay SFX installer's malformed digest. The 16 physiology masters and six Red Bay SFX masters are now confirmed recoverable and checksum-correct.

This does **not** mean all project work is complete. The original LFS intake objects have not been restored, the 16 physiological WAVs and six Red Bay SFX masters have not yet been installed by Unity, the 48 missing metadata files remain for Editor import, the package lock and project settings are absent, and Unity/Android runtime acceptance has not run. Later campaign content, additional enemy models, the complete World Memory simulation and cinematic asset production remain open. No “AAA complete”, “release-ready” or “Android-ready” claim is justified until the corresponding Editor and device evidence exists.
