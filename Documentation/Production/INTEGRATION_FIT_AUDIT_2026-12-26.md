# DEAD-EARTH — Integration Fit Audit

**Audit date:** 2026-12-26  
**Repository:** `mamarzas/DEAD-EARTH`  
**Baseline:** `main` at `4190bc6e3dc7d91c0864d125450f82fae1cf370d`  
**Unity pin:** `6000.7.1f1`  
**Scope:** canonical root Unity project, current PR integration, audio resource resolution, Chapter 01 encounter data, static CI and remaining runtime/device gates.

## Executive result

The repository has a coherent canonical Unity root and the most recent main-branch static CI run is green. This audit found two concrete integration mismatches that could cause misleading production status or silent runtime events:

1. Eight entries in the audio manifest did not resolve to an imported audio payload. The six Red Bay story SFX are covered by a checksum-verified Unity Editor installer, but that installer had not been run on the committed tree. The two replacement music OGG files were documented as delivered separately and were also not present in the repository. Because the runtime director returned immediately when a resource was missing, the title and Blacktide score requests could remain silent.
2. Chapter 01 encounter content had grown to 17 patrol-presence entries, while the README and enemy audit still reported 10. The count was also easy to misread as 17 distinct enemy character families; the 17 placements still use only two runtime model keys: `Sentry` and `Warden`.

The corrective branch adds explicit one-hop audio fallbacks, makes static CI reject unresolved manifest events, adds an EditMode resource-resolution regression test, and synchronizes the current enemy-presence count in the top-level and enemy inventory documentation.

## 1. Audio manifest and runtime routing

### Baseline evidence

The manifest contains 137 unique event IDs. A path-by-path comparison of every `resourcesPath` against the canonical `Assets/Resources/Audio/` tree found 129 direct resources and eight missing payloads:

| Event ID | Missing target | Temporary fallback |
|---|---|---|
| `mus_three_impulses` | `Music/Three_Impulses` | `mus_menu` |
| `mus_blacktide_pressure` | `Music/Blacktide_Pressure` | `mus_suspense` |
| `et_echo_trace_pulse` | `SFX/Generated/DE_EchoTrace_Pulse` | `et_search` |
| `et_radio_carrier_lost` | `SFX/Generated/DE_Radio_CarrierLost` | `et_interf` |
| `et_three_impulse` | `SFX/Generated/DE_ThreeImpulse_Signal` | `sfx_radio` |
| `int_evidence_seal` | `SFX/Generated/DE_Evidence_Seal` | `ui_evidence` |
| `m_quarantine_gate` | `SFX/Generated/DE_Quarantine_Gate` | `sfx_crash` |
| `m_relay_power_on` | `SFX/Generated/DE_Relay_PowerOn` | `et_search` |

The fallback assignments are explicitly marked in `audio_manifest.json`. The runtime loads the intended production path first; only when it is absent does it load the declared fallback, cache the result, and emit a once-per-ID warning. The fallback resolver is one-hop by design, avoiding recursive/cyclic audio aliases.

The music fallback clips retain the requested cue's own manifest metadata. In particular, both Chapter 01 replacement scores remain non-looping with their 0.85 s DSP start delay and 9 s equal-power scene transition. The fallback does not silently change the intended score scheduling policy.

### CI and regression coverage

- `scripts/validate_repo.py` now validates every manifest entry against a real `.ogg`/`.wav` resource, or against an explicit one-hop fallback whose payload exists.
- It checks the approved fallback mapping for all eight currently absent resources.
- `AssetBatchContractTests` verifies the same resolution contract through Unity's `Resources.Load<AudioClip>` path.
- When the checksum-verified Red Bay SFX installer and the separate replacement score files are imported, the real production resource takes precedence automatically; no code or manifest rewrite is required.

The fallbacks preserve playback continuity only. They are intentionally temporary and are not an audio-quality sign-off.

### Resource path correction

The loader resolves manifest resources with `Resources.Load<AudioClip>("Audio/" + resourcesPath)`. Therefore music OGG files must be placed under:

- `Assets/Resources/Audio/Music/Three_Impulses.ogg`
- `Assets/Resources/Audio/Music/Blacktide_Pressure.ogg`

The previous music handoff note pointed to a nested `DEAD-EARTH_AUDIO/Music` folder, which did not match the manifest loader. The production note has been corrected.

## 2. Chapter 01 encounter count

The current `Landing.json` contains 17 authored enemy patrol-presence entries. The PlayMode integration test `Mission0101EncounterTableCoversEveryAuthoredLandingPatrolExactlyOnce` asserts all 17 are uniquely mapped by `Mission0101EncounterRules`. The 17 entries use only two model keys and are not 17 distinct enemy character models.

The README and `Documentation/ENEMY_MODEL_AUDIT.md` now describe this as 17 patrol presences and retain the correct two-family model inventory. This distinguishes encounter density from character roster breadth.

## 3. Current source and CI status

### Green static evidence

The latest main-branch Actions run examined for this audit is run `51899057309` on commit `4190bc6e`. Its repository-invariant/readiness job passed the Causal World Memory contracts, Python test suites, enemy and character inventory audits, campaign/scene/world validators, audio/loot validators, Unity structure/GUID audit and repository readiness gate.

### Explicitly not verified

The same run skipped the gated Unity validation job. It is not evidence of:

- Unity package resolution or clean import
- C# Runtime/Editor compilation
- EditMode or PlayMode test execution
- Android ARM64 IL2CPP APK/AAB generation
- Android install, lifecycle, save/load, rendering, audio or thermal behavior on a physical device

The canonical root still lacks Unity-generated `Packages/packages-lock.json` and `ProjectSettings/ProjectSettings.asset`. They must be generated and reviewed by the pinned Unity Editor; they must not be fabricated by hand.

## 4. Remaining production gaps

| Priority | Gap | Current evidence | Required acceptance |
|---|---|---|---|
| P0 | Native Unity reproducibility | Generated package lock/settings absent | Open canonical root in Unity 6000.7.1f1, resolve packages, commit Editor-generated files and retain clean-import/compiler logs |
| P0 | Unity regression execution | EditMode/PlayMode suites exist but latest CI skipped Unity runner | Execute all EditMode/PlayMode tests on a licensed runner and retain XML/log artifacts |
| P0 | Android/device verification | No verified Android build or device profile in the inspected evidence | Build ARM64 IL2CPP; test low/mid-tier devices; record P50/P95/P99 frame times, memory, GC, audio, thermal and lifecycle |
| P0 | Campaign vertical slice | 01-01 to 01-03 are the active gameplay route; later missions remain greybox/blockout | Complete repeated end-to-end progression, death/recovery, save/restart and mission transitions |
| P1 | Production audio payloads | Six SFX and two replacement score files are not installed in the canonical tree; physiology pack remains a separate 16-clip install | Run both checksum installers; copy the replacement score at the corrected Resources paths; inspect reports and perform human listening QA |
| P1 | Enemy roster breadth | 17 authored patrol placements, two runtime model families | Add characters only after licensed source, rig, animation, LOD, prefab, runtime and device acceptance |
| P1 | Generated world/material output | Editor builders exist; their complete generated scene output and device look are not proven by static CI | Build in Unity; inspect collision/NavMesh/visuals/streaming and test on target Android devices |

## 5. Boundaries

This audit is based on GitHub repository content and recorded Actions evidence. It does not claim that Unity was launched or that any Editor or device test was run during this audit. Static CI is useful and necessary, but it does not replace native Unity execution.

The change set deliberately preserves save IDs, mission/objective IDs, model payloads, stable GUIDs and campaign progression ownership. No historical nested Unity tree or archive was merged into the canonical root.
