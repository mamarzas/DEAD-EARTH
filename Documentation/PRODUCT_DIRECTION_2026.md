# DEAD-EARTH — Product Direction Lock (2026)

**Decision for review:** the approved playable target is an offline, single-player, third-person cinematic exploration/adventure for Android—not a shooter. The merged combat prototype in PR #5 is a historical source artifact, not approved gameplay scope.

## Product promise
A lone field operative reaches a storm-isolated island to find a missing research team and understand a repeating emergency signal. The island is a physical mystery. Players read weather, sound, landmarks, damaged infrastructure, human traces and reconstructed memories; solve environmental puzzles; help survivors; and make choices that change later dialogue and the ending.

**Pillars**
1. Curiosity before combat: tension through isolation, weather, uncertainty and environmental hazards; no player firearms, enemy combat or PvP.
2. Echo Trace / پژواک: find signal residue → tune a handheld recorder → reconstruct an authored memory → compare it with physical evidence → add a journal fact → unlock a route or dialogue interpretation.
3. Human-scale story: survivors have needs, conflicting accounts and remembered consequences.
4. Fair exploration: puzzles teach their visual language before testing it; no tiny hit targets or timed irreversible choices.
5. Offline integrity: all narrative, audio, saves and progression work without login, network or runtime AI.
6. Mobile-first craft: generous touch targets, safe-area-aware UI, low-cost rendering and graceful thermal fallback.

## Vertical slice — Chapter 01: The Quiet Coast (15–20 min)
| Time | Beat | Player does | New mechanic / payoff |
|---|---|---|---|
| 0–1 | Cold open | Press Start; storm audio over black; distant beacon emerges | Establish tone; skip on replay |
| 1–3 | Arrival | Walk from damaged landing site to shelter, follow a cable and warm light | Teach movement/camera/contextual interaction organically |
| 3–5 | Evidence | Inspect a field recorder and marked photograph | Journal; physical fact vs testimony |
| 5–7 | First Echo Trace | Tune a simple two-band signal indoors | Teach signature system safely |
| 7–10 | Relay puzzle | Find fuse, trace cable, reroute power around flooded junction | Environmental reasoning and optional safer route |
| 10–13 | Survivor | Meet injured radio technician; share medical pack, ask about signal, or inspect log first | Untimed choice changes trust and later dialogue |
| 13–16 | Weather escalation | Choose cliff path or maintenance tunnel as wind and visibility change | Two viable routes; distinct optional evidence |
| 16–18 | Climax | Activate relay; reconstructed signal reveals a second voice contradicting official log | Mystery escalation, not a boss fight |
| 18–20 | Resolution | Return to shelter, review evidence, autosave; inland lights answer the signal | Chapter summary and next-chapter hook |

Acceptance: every objective is touch-completable; both routes complete; puzzle state survives save/load; Echo Trace supports cancel/retry/replay without duplicate rewards; no softlock after app pause or scene exit; Persian RTL and English fallback are tested with long strings.

## Five-chapter arc
1. The Quiet Coast — arrival, first survivor, first trace, relay activation.
2. The Green Silence — forest maintenance lines, overlapping memories, weather station, staged evacuation discovery.
3. The Drowned Array — half-submerged research complex, power routing, bounded air-pocket hazard, archive choice.
4. The Long Night — storm blackout, sound/light navigation, missing team's final hours, deliberate signal loop revealed.
5. The Last Transmission — inland transmitter, contradictory evidence, human truth, choice of what message leaves the island.

Endings use visible, understandable variables: evidence completeness, survivor trust and archive preserved. Avoid hidden morality points.

## Non-combat unlocks
- Ch.1: field recorder, journal, basic tuning, flashlight.
- Ch.2: directional antenna (trace detection range), annotated field map.
- Ch.3: insulated gloves, portable power bridge (new interaction affordances).
- Ch.4: acoustic filter (separates layered channels), emergency flare for light/navigation only.
- Ch.5: full-spectrum recorder, optional alternate memory interpretation and replayable epilogue.
Upgrades improve access/clarity, never gate mandatory puzzles behind grind.

## Difficulty
Story / Standard / Expert alter clue density, signal noise and hazard windows—not enemy HP or touch precision. Story gives stronger landmarks and optional hints; Expert reduces explicit prompts but preserves accessibility equivalents.

## Art & audio
Rain-dark basalt, salt-stained concrete, wet pine, oxidized metal, old safety paint, distant relay mast, deep sea fog. Slate/blue-grey and desaturated green; signal-cyan only for Echo Trace; warm amber for human shelter. Avoid generic neon sci-fi and copied franchise layouts. Sound is navigational information; every critical cue has a visual/subtitle equivalent.

## Technical direction
- One owner each for app flow, input, save, inventory, quests and dialogue.
- EchoTraceController states: Idle → Detecting → Tuning → Stabilized → Reconstructed → Archived; cancellation safely returns to Idle.
- Puzzle logic is data-driven, not scene-name string branching.
- Versioned save validates chapter/checkpoint, puzzle flags, evidence IDs, survivor flags, settings and trace IDs.
- Atomic writes; preserve a known-good backup until the new primary is verified.
- Symmetric event subscribe/unsubscribe; no static event leaks or duplicate listeners.
- Pool only repeated transient effects; do not prematurely jobify trivial logic.
- Bake lighting; use LOD/culling/compressed textures/bounded particles; profile before post-processing.
- Never claim 60fps, low memory or multi-hour battery without physical-device measurements.

## Combat prototype disposition
PR #5 was merged into main before the current no-combat direction was locked. Combat scripts remain in source but are **not approved scope**. Do not wire WeaponController, EnemyCombatBrain, HealthComponent, DamageInfo, weapon definitions or combat HUD into the new slice. Do not delete files blindly: search all code, scene/prefab references and serialized dependencies in the complete Unity project first; then isolate/remove in a reviewed change with compile/migration checks. Retain movement, camera, interaction, dialogue, journal, save and Echo Trace foundations.

## Release gates
P0: complete Unity project supplied (Assets, Packages/manifest, ProjectSettings, scenes, meta); pinned Editor/packages; zero compile/missing-script errors; EditMode save/inventory/puzzle/journal tests; PlayMode app lifecycle/interaction/scene/save tests; Android install/launch; real-device touch/safe-area/thermal/frame-time profiling.
P1: all Chapter 1 branches, Persian RTL and subtitle accessibility, reduced motion, no critical crash/save corruption/softlock in repeatable 30-minute soak.

## Production order
Product/architecture lock → Chapter 1 greybox → input/camera/interaction/save contract → Echo Trace + journal → survivor branch → art/audio → localization/accessibility → tests/build/device QA → Chapter 2.

## Inspiration principles (never copy assets, layouts or story)
The Last of Us: environmental storytelling and human stakes. Firewatch: dialogue-led character development and landscape navigation. INSIDE: visual teaching and authored puzzle pacing. Outer Wilds: curiosity and knowledge as progression. Journey: minimal UI and emotional sound/space.
