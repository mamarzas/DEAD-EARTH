# DEAD-EARTH — Campaign Narrative & Cinematic Gameplay Blueprint

**Status:** supporting design blueprint; the authoritative five-chapter story is `CAMPAIGN_MASTER_NARRATIVE_FA.md`. This file is not proof of implemented or tested gameplay.  
**Genre:** offline third-person cinematic tactical action / survival shooter.  
**Core question:** when command, memory and identity can be manipulated, who deserves your trust?

## 1. Narrative premise
Ajax, a special-operations operative, is deployed to an isolated island after a military operation collapses. The insertion aircraft goes down during a storm. Cypher, the radio commander, guides Ajax toward Dr. Eldraski, a scientist tied to the island's classified research. As Ajax reunites with squadmates Shadow, Medix and Blaze, evidence suggests that the radio traffic and the official account of the incident cannot be trusted.

Echo Trace is the narrative signature: Ajax scans signal residue, tunes a recording and reconstructs fragments of past events. The fragments are evidence, not infallible truth; players compare them with physical clues, squad testimony and mission records.

## 2. Canonical cast
- **Ajax — protagonist:** special-operations operative, disciplined and resourceful. His arc is about choosing judgment over blind obedience.
- **Cypher — radio commander:** mission support and primary voice link. Helpful in the field, but his omissions become a central question.
- **Shadow — scout:** reconnaissance, observation and stealth specialist. His possible betrayal must be foreshadowed through contradictory evidence and behavior.
- **Medix — combat medic:** field triage and human cost. His choices and limited supplies make rescue decisions tangible.
- **Blaze — assault specialist:** breach and direct-action capability. His confidence creates both momentum and friction.
- **Dr. Eldraski — scientist:** key witness to the island project; knows what the signal system was built to do.
- **General Crow — public military commander:** controls the island's field operation and argues that the project is a deterrence tool.
- **Dr. Marlowe — hidden scientific/political architect:** designed the system's coercive application. Crow and Marlowe are separate collaborators, not alternative identities.

## 3. Five-chapter campaign arc
1. **The Quiet Landing:** storm insertion, crash, shore survival, first patrol, first Echo Trace and first contradiction in Cypher's briefing.
2. **The Fog Line:** forest patrols, squad reunification, survivor rescue and Shadow's unexplained absence.
3. **Black Site:** multi-route infiltration of the research facility, Dr. Eldraski's rescue and evidence of the experiment.
4. **Broken Command:** conflicting radio orders, squad trust under pressure, Shadow's reveal and the antagonist's true role.
5. **Last Signal:** final operation; choose what evidence leaves the island, who is rescued and what becomes of the research.

## 4. Opening sequence — Start to first encounter
- Main menu presents Start Operation, Continue, Settings and Echo Archive over a restrained live island view.
- On Start, Cypher performs a short radio check. The player confirms the signal; the first subtle anomaly repeats a phrase with unnatural timing.
- A controllable helicopter insertion establishes squad roles and teaches camera look / contextual response without a long unskippable movie.
- A signal anomaly and storm force a crash landing. The player regains control as Ajax reaches the shore.
- The player learns movement, camera, interaction and equipment pickup before the first patrol.
- A damaged radio triggers the first Echo Trace. The reconstructed fragment contradicts a detail from Cypher's briefing.
- A small patrol encounter teaches aim, fire, reload and cover. A flank route is available; stealth is an option, not a mandatory fail state.
- The encounter ends on a quiet radio beat and the objective to reach the forest rendezvous.

## 5. Chapter 01 — The Quiet Landing (15–20 min target)
**Emotional arc:** disorientation → competence → suspicion → resolve.

### Beat A: Shore recovery
Ajax exits the water, retrieves a field kit and follows wreckage markers. Contextual prompts teach movement, camera and interaction. Optional supply cache rewards curiosity without blocking progress.

### Beat B: First contact
A small patrol controls the route to a damaged relay shack. The player can observe and flank or engage. The space must include clear cover, readable patrol routes and a retreat path. First encounter teaches aim/fire/reload and damage feedback without overwhelming the player.

### Beat C: Echo Trace
A broken radio and physical evidence reveal a short reconstruction. The player compares the recording with Cypher's instruction and logs the discrepancy. Scanner input is modal, cancellable and replayable.

### Beat D: Human choice
Ajax finds an injured ally / survivor. The player may spend a medical supply or prioritize the rendezvous. The choice is untimed, clearly explained and persists to a later line or support state.

### Beat E: Forest escape
A bounded enemy search pressures the player toward the forest. The player can fight, break line of sight or use the alternate route. End on a reliable checkpoint and a radio exchange that sets up Chapter 02.

**MVP unlocks:** AR primary, basic sidearm only if fully implemented, field kit, Echo Trace level 1, checkpoint and journal entry.  
**MVP enemy set:** patrol rifleman plus at most one heavier/alert variant.  
**Do not include in the first slice:** robot factions, machine gunner boss, thermal optics, large arsenal, shrinking safe zone or elaborate squad tactics.

## 6. Squad dynamics and betrayal
- Squad roles must be demonstrated through actions before exposition: Shadow scouts, Medix treats, Blaze breaches, Ajax decides.
- Trust is tracked with explicit flags (e.g. evidence shared, ally rescued, order challenged), not a hidden morality score.
- Shadow's possible betrayal requires at least three fair clues across separate chapters. Never use a sudden arbitrary betrayal to force a twist.
- Cypher's radio guidance is occasionally incomplete, but the game must provide evidence and player agency; never issue fake controls or remove control unexpectedly.
- Medix and Blaze can disagree, but their dialogue must remain concise during active combat and fully subtitled.

## 7. Echo Trace gameplay contract
1. Detect a residue in the world.
2. Enter scanner mode; world movement and firing are suspended intentionally.
3. Tune a small authored signal interaction with generous touch targets.
4. Reconstruct a short event with subtitles and visual equivalent.
5. Compare the fragment with physical evidence or a mission log.
6. Archive one unique evidence ID and optionally unlock a tactical route / dialogue.
Cancellation, pause, replay and scene transition must be safe and must not duplicate evidence or mission rewards.

## 8. Choice and ending framework
Use three understandable variables: **evidence recovered**, **squad trust**, **survivor outcome**. Choices should have immediate feedback and later consequences. Planned ending directions:
- **Sacrifice:** Ajax prioritizes evacuation / survivors at personal cost.
- **Expose the truth:** evidence is transmitted and the operation's real purpose becomes public.
- **Escape:** Ajax and selected survivors leave, but the full truth remains unresolved.
These are future campaign targets, not MVP deliverables. The authoritative ending conditions and canonical story beats are maintained in `CAMPAIGN_MASTER_NARRATIVE_FA.md` and `CAMPAIGN_RUNTIME_INTEGRATION.md`.

## 9. Production rules
- Every cinematic beat must return control predictably; skippable on replay.
- No critical radio clue may be audio-only; provide subtitles and a visual equivalent.
- Every mandatory combat encounter has readable threats, viable cover and a recovery route.
- No enemies spawn behind the player or deal unavoidable damage without telegraph.
- Keep combat spaces compact and performance-budgeted for Android.
- Character, faction and antagonist naming must remain consistent across dialogue, UI, mission data and localization.
- No copying of named games' characters, dialogue, maps, assets or UI; learn only from high-level craft principles.

## 10. Scope and validation boundary
This blueprint is design intent. The current repository's Unity project completeness, scene wiring, AI, combat and mobile input must be audited in source before implementation claims. Unity compile, EditMode/PlayMode tests, Android build and real-device profiling are separate release gates.
