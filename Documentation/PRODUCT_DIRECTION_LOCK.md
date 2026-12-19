# DEAD-EARTH — Product Direction Lock (2026)

**Approved direction:** offline, single-player, third-person cinematic tactical action / survival shooter for Android. This supersedes the exploration-only direction previously recorded here. Echo Trace remains the signature narrative-investigation system, now integrated with combat, squad trust and mission decisions.

## Product promise
You are Ajax, a special-operations operative deployed to a storm-isolated island after a military operation collapses. Guided over radio by Cypher, Ajax must survive hostile patrols, locate Dr. Eldraski and uncover why command signals and battlefield identities cannot be trusted. Combat is deliberate and readable; stealth, traversal, investigation and Echo Trace create alternatives and context rather than replacing the action identity.

## Core pillars
1. **Cinematic third-person action:** responsive movement, aiming, firing, reload, cover-aware encounters and authored set-pieces; every combat space must communicate threats, cover and exits clearly on a phone.
2. **Squad under pressure:** Shadow, Medix and Blaze have distinct battlefield roles, readable status and authored trust moments. Squad commands remain small, contextual and optional for the first slice.
3. **Echo Trace / پژواک:** discover signal residue → scan/tune → reconstruct a short authored event → compare it with physical evidence → add a journal record → reveal a tactical clue, route or dialogue interpretation. It must never interrupt combat without player control or fabricate an unavoidable instruction.
4. **Meaningful choices:** trust, evidence and survivor outcomes persist and affect later dialogue, mission support and ending; no opaque morality meter.
5. **Mobile-first control:** separate movement/look touch ownership, generous aim/fire/reload/interact targets, adjustable sensitivity, left-handed layout, safe-area-aware HUD and scalable subtitles.
6. **Offline integrity:** campaign, AI, save, dialogue and progression work without login, network or runtime AI.

## Canonical cast and story
- **Ajax:** playable special-operations operative; capable but not invulnerable.
- **Cypher:** radio commander / mission support; useful but not automatically trustworthy.
- **Shadow:** reconnaissance and stealth specialist; possible betrayal must be foreshadowed by evidence, not a random twist.
- **Medix:** combat medic; supports recovery and survivor decisions.
- **Blaze:** assault / breaching specialist; direct, high-pressure field support.
- **Dr. Eldraski:** scientist whose research connects the island incident to the central conspiracy.
- **General Crow / Dr. Marlowe:** antagonist identity is intentionally unresolved in this lock; narrative production must choose one canonical principal antagonist and document the other role before scripting final scenes.

## Vertical slice — Chapter 01: The Quiet Landing (target 15–20 min)
1. **Cinematic insertion (0–2 min):** helicopter approach through storm, radio exchange with Cypher, signal anomaly, crash / forced landing. Keep player agency in short controllable beats; all long camera sequences skippable on replay.
2. **Survival tutorial (2–5):** Ajax reaches shore, recovers kit and learns movement, camera, contextual interaction, pickup and basic health feedback.
3. **First contact (5–9):** one readable patrol encounter teaches aim, fire, reload, cover and disengagement. Optional flank or stealth route avoids making a single combat tactic mandatory.
4. **Echo Trace (9–12):** scan damaged radio / crash evidence; reconstructed transmission contradicts Cypher's briefing and points toward the forest.
5. **Squad / survivor beat (12–16):** locate one injured ally or survivor; Medix-style triage and one untimed trust choice establish consequences.
6. **Exit pressure (16–20):** short forest escape with a bounded enemy search, one optional cache and a checkpoint / chapter hook.

## MVP scope (must stay small)
- One polished coastal-to-forest mission slice; one playable character (Ajax).
- One primary firearm (AR) and one sidearm only if both can be fully supported; no weapon progression tree in MVP.
- Two basic enemy archetypes at most: patrol rifleman and a heavier / alert variant, with clear telegraphs and fair detection.
- Basic health, reload, ammo, checkpoint, pause, save/load, objective and subtitle systems.
- One Echo Trace interaction, one meaningful choice, one short radio exchange and one exit sequence.
- Touch controls and Android performance are first-class requirements.

## Deferred until after slice validation
Full five-chapter campaign, complete squad command system, multiple weapon classes, thermal optics, grenade variants, elaborate boss fights, branching cinematic endings, shrinking safe-zone mechanics and extensive side missions. Do not promise these as implemented by a documentation change.

## Campaign arc (high-level)
1. **The Quiet Landing:** crash, first contact, initial signal contradiction.
2. **The Fog Line:** forest patrols, squad reunification, Shadow's unexplained absence.
3. **Black Site:** infiltration of the research facility and Dr. Eldraski's rescue.
4. **Broken Command:** Cypher's account is challenged; betrayal and antagonist reveal.
5. **Last Signal:** final choice concerning the evidence, survivors and the island's fate.

Ending variables should be explicit and player-readable: evidence recovered, squad trust, and survivor outcome.

## Combat and encounter fairness
- Enemies telegraph detection and attacks; no instant hitscan damage without readable feedback.
- Every mandatory encounter has viable cover, retreat or flank affordances; stealth may fail forward into combat rather than hard-fail the mission.
- Avoid spawning enemies behind the camera or inside the player's safe space.
- Aim assist is configurable; touch controls must not require pixel-perfect headshots.
- Health / ammo feedback must be legible without obscuring threats; damage, reload and low-ammo states need audio + visual cues.
- Grenades, thermal optics, heavy gunners and robots are later-phase systems, not MVP assumptions.

## Echo Trace rules
- Echo Trace is an authored clue system, not real-time generative AI.
- Scanner states: Idle → Detecting → Tuning → Stabilized → Reconstructed → Archived; cancel, pause and scene exit safely restore control.
- It may reveal enemy routes, false radio orders or environmental history, but must never silently change mission objectives.
- Reconstructed content has subtitle / visual equivalents and can be replayed from journal.

## Technical direction
- One owner each for app flow, input, camera, combat, health, save, inventory, quests and dialogue.
- One authoritative damage pipeline; avoid duplicate health/damage ownership across player, enemy and UI.
- Separate world input from scanner, pause and dialogue input; pointer ownership releases on cancel, focus loss and disable.
- AI uses explicit states, perception ranges, cooldowns and deterministic alert transitions; avoid per-frame allocations.
- Versioned save includes checkpoint, health, ammo, weapon IDs, objective flags, evidence IDs, squad trust, survivor outcomes and settings.
- Atomic writes and backup recovery; idempotent mission/evidence completion.
- Pool repeated transient effects; profile before adding expensive post-processing, ragdolls or dynamic shadows.

## Combat prototype disposition
Earlier combat prototype code may exist in the repository. Treat it as unverified source, not automatically production-ready. Preserve reusable movement/camera/input foundations. Before wiring or removing WeaponController, EnemyCombatBrain, HealthComponent, DamageInfo, weapon data or HUD, inspect all code references and serialized scene/prefab dependencies in the complete Unity project. No blind deletion or blind activation.

## Project integrity and release gates
The repository has previously been documented as a partial Unity source tree. Confirm actual contents before changing that assessment. Required P0 gates: complete Unity project and pinned Editor/packages; zero compile/missing-script errors; EditMode tests for save/combat data/mission progression; PlayMode tests for input ownership, combat, AI, checkpoint and app lifecycle; Android install/launch; real-device touch, thermal, memory and frame-time profiling.
30 FPS sustained on an agreed mid-range Android device is a target until measured. Never claim a bug-free build or device performance without evidence.

## Production order
Direction/cast lock → inspect Unity project and combat foundations → input/camera/combat contracts → one enemy + one weapon greybox → first mission flow → Echo Trace + journal → checkpoint/save → squad trust beat → art/audio → localization/accessibility → tests/build/device QA.

## Inspiration principles (never copy assets, layouts or story)
The Last of Us: human stakes and environmental storytelling. Metal Gear Solid V: readable tactical spaces and player-authored approaches. Resident Evil 4: encounter pacing and resource pressure. Uncharted: controllable cinematic set-pieces. Use principles only; all characters, levels, dialogue and visual identity remain original.
