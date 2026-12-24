# DEAD-EARTH — RED BAY / CHAPTER 01
## World Design, Narrative Integration & Level-Design Specification

**Document type:** Production design specification  
**Status:** Additive design target. This document does not claim that described environments, cinematics, encounters or systems are implemented or tested.  
**Chapter:** 01 — The Quiet Landing / فرود خاموش  
**Location:** Red Bay, a fictional quarantined coastal sector inspired by the southern Caspian shoreline and Hyrcanian environment of Mazandaran, Iran.

---

# 0. Canonical integration rules

This document expands the existing Chapter 01 story and Red Bay environment concept. Existing mission IDs, objective IDs, campaign choices, character identities, chapter order, runtime data and authored narrative beats remain valid. Nothing in this specification authorizes deleting or silently replacing existing repository content.

1. The campaign's established setting remains an isolated, quarantined island. Red Bay is the island's southern coastal sector and principal bay, not the literal modern Mazandaran mainland.
2. Mazandaran and the southern Caspian are ecological, architectural and atmospheric references: humid Caspian weather, Hyrcanian broadleaf forest, fishing settlements, steep green foothills, wet roads and coastal industry.
3. Project Dead Earth remains a networked nanochemical dispersal and environmental-control experiment. This is not a generic zombie apocalypse.
4. General Crow and Dr. Marlowe are separate allied antagonists. Crow is the public military commander and field authority; Marlowe is the hidden scientific/political architect.
5. Ajax, Cypher, Shadow, Medix, Blaze and Dr. Eldraski retain their established identities and arcs.
6. Echo Trace is evidence reconstruction, not an infallible vision. Critical conclusions must be cross-checked against physical records, testimony or system logs.
7. Chapter 01 remains three authored missions: 01-01 Shore Landing, 01-02 Fog Forest and 01-03 Forest Escape. This document deepens those missions; it does not add a fourth mandatory mission.
8. The wider Red Bay world may contain all eight planned districts, but Chapter 01 focuses on the southern landing-to-river corridor. Distant districts can be visible or foreshadowed without becoming fully accessible.
9. Existing Unity scene content, runtime placements, objective coordinates and enemy patrol data must not be overwritten to match conceptual world-scale measurements. A deliberate coordinate-mapping pass is required before implementation.

# 1. Player promise and chapter identity

Chapter 01 must make the player feel that Ajax has entered a real inhabited place after a catastrophe, not a combat arena populated for convenience.

**Emotional progression:** disorientation → vulnerability → competence → unease → discovery → urgency → commitment.

The player begins exposed and poorly equipped. They learn controls through immediate needs, observe the first human threat, discover evidence contradicting the official briefing, meet a living witness and escape after understanding that the stated mission is incomplete.

**Central dramatic question:** If command is hiding the reason Ajax was sent here, what exactly is he recovering, and who will be harmed if he obeys?

This is not a zombie level, an empty landscape with scattered points of interest, a shooting gallery, a full tour of all eight districts or a promise that every visible building is enterable. It is a directed dramatic arc with meaningful tactical choices about approach, evidence and risk.

# 2. World scale, orientation and spatial plan

## 2.1 Master-world target

| Parameter | Canonical target |
|---|---:|
| Current Chapter 01 Terrain | 1,024 m × 1,024 m |
| Current Terrain area | 1.048576 km² |
| Current Terrain X bounds | -512 m to +512 m |
| Current Terrain Z bounds | -60 m to +964 m |
| Chapter 01 objective spine | approximately 300 m from southern landing to near-bank extraction |
| Optional exploration | western Fisherman's Cove and forest/utility flanks |
| Future master-island expansion target | 1,600 m × 1,600 m (not current Terrain) |
| Main traversal | south beach → relay → forest → communications outpost → river cave → extraction bank |
| Genre | third-person tactical action / survival shooter |
| Target platform | Android, offline single-player |
| District plan | eight connected districts |

The 1,600 m figure is a future master-island target only. The active Chapter 01 Terrain is 1,024 m square. Its current coordinates and shoreline are governed by `RED_BAY_CHAPTER01_MASTER_MAP_V2.md`; actual walkable area is smaller after cliffs, water, locked compounds and non-traversable vegetation are accounted for.

## 2.2 Master layout coordinate convention

For the current Chapter 01 Terrain, the Red Bay world root is the local coordinate origin; X increases east and Z increases north. The Terrain object is translated to (-512, -0.3, -60), giving local bounds X=[-512,512] and Z=[-60,964]. The corrected playable landing beach is on the south edge; the western coast contains Fisherman's Cove and The Salt Wreck.

Do not copy the future 1,600 m master-island coordinates into current runtime JSON. `Landing.json` remains authoritative for the 01-01 objective and patrol coordinates, which are unscaled in the current world. The canonical spatial layout and route topology are in `RED_BAY_CHAPTER01_MASTER_MAP_V2.md` and `Production/RED_BAY_CHAPTER01_MAP_LAYOUT_V2.json`. Any future coordinate migration must be explicit, documented and regression-tested.

## 2.3 Macro geography

- **South:** low coastal plain, beach, fishing settlement and remnants of a service road.
- **South-east:** industrial harbour and a distant grounded cargo vessel.
- **Centre:** dense Hyrcanian forest, shallow gullies, wet clearings and a communications compound.
- **North-west:** steep wooded ridge, rock faces and a mountain road.
- **North-centre:** radar and communications high ground.
- **North-east:** restricted research district and Dead Zone.
- **North / north-east drainage:** river valley, broken crossings, floodplain and a cave/service passage.
- **West:** forested slopes and concealed footpaths.

Every route must follow believable geography. Roads follow gradients; streams follow low points; buildings occupy usable ground; retaining walls and drains respond to slope; the harbour occupies a workable shoreline; the river does not cross ridges.

## 2.4 Eight districts and Chapter 01 access

| District | Master-world identity | Chapter 01 status |
|---|---|---|
| Fisherman's Cove | Small fishing settlement and coastal arrival | Playable / primary |
| Black Pine Forest | Dense forest, gullies, tracks and clearings | Playable / primary |
| Red Bay Harbor | Industrial port, customs buildings and fuel storage | Distant landmark / later access |
| Black Ridge | Mountain road, lookout and high ground | Visible in controlled vistas |
| Radar Station | Strategic communications and command relay | Foreshadowed, not a full assault |
| Flooded Valley | River, broken bridge, flooded settlement and pump station | Playable escape corridor |
| The Salt Wreck | Grounded cargo ship and cargo evidence | Distant landmark / later access |
| Dead Zone | Restricted research and quarantine complex | Restricted / foreshadowed |

The playable Chapter 01 route uses four environmental identities: coastal landing, forest approach, communications outpost and river escape. Other districts make the world feel larger and establish continuity for later chapters; they must not inflate the first mission with unfinished content.

# 3. Red Bay history and environmental narrative

## 3.1 Before the incident

Red Bay was a small coastal community supported by fishing, timber services, a modest harbour and a regional road connecting the shore to inland facilities. It was never a large city. Its scale is provincial and practical: family homes, a small school, a clinic, a fish market, storage sheds, a repair yard, a modest pier and administrative buildings.

A restricted communications and environmental research programme was later established inland. Residents were told the facility monitored coastal weather, water quality and emergency communications. Military contractors gradually took control of road access and supply deliveries.

## 3.2 The incident

During a classified test of Project Dead Earth, a network node behaved outside its approved operating envelope. The event caused communications failures, emergency closures and a rapid military quarantine. The public explanation described an industrial/environmental emergency. The military record described a containment operation. Neither account explains all the physical evidence.

Chapter 01 must establish only that the official story is incomplete, the island was deliberately isolated, military units were active before Ajax's insertion, some evacuation decisions were made by people with privileged knowledge, and system records may have been altered. Do not reveal the entire mechanism yet.

## 3.3 After the incident

The settlement is abandoned but not uniformly destroyed. Time, weather and human intervention leave distinct layers:
- salt corrosion on exposed metal;
- swollen timber, peeling paint and damp plaster;
- moss and broadleaf growth reclaiming walls and drains;
- storm debris caught in fences and under piers;
- military barriers across older civilian routes;
- selected buildings deliberately searched or stripped;
- emergency notices layered over local signs;
- generator exhaust stains and improvised repairs around occupied enemy positions;
- sealed rooms that look recently closed, not decades abandoned.

The environment communicates a timeline: ordinary life, emergency evacuation, military occupation, internal breakdown and the present operation.

# 4. Opening cinematic and playable onboarding

## 4.1 Opening image

The title appears over dark water and a low coastline hidden by rain. Lead with sound: wind, distant surf, rotor noise and radio static. Avoid a long exposition dump.

The insertion helicopter approaches Red Bay during a storm. Through the side opening, the player briefly sees a broken coastal road, dark fishing pier, distant communications mast, forested ridge disappearing into cloud and a few red emergency lights near the quarantine perimeter.

Cypher performs the radio check; Ajax responds. The mission is described as recovery of a data core from a coastal relay. Dialogue establishes professional familiarity without explaining the entire project. A navigation anomaly interrupts the instruments. The crew reports signal interference. The aircraft loses stable navigation in cloud and crashes. An interactive descent or emergency response beat is optional and must only be used if the current controls support it reliably.

## 4.2 First playable moment

Ajax wakes on the wet shore near the wreckage. Control returns gradually:
1. camera and look;
2. movement and standing;
3. inspect wreckage;
4. recover damaged field radio;
5. locate trauma kit;
6. find weapon cache;
7. identify relay shack and route inland.

The player is not attacked immediately. The first minute is about orientation, sound and vulnerability. Wreckage, coastline and tree line provide three strong visual anchors.

The radio contains one interrupted fragment that cannot yet be interpreted. The first Echo Trace is brief and readable, not a long minigame. The recovered fragment is stored in the journal and can be replayed.

## 4.3 First enemy encounter

Two guards control the obvious route from the beach toward the relay. Their patrol paths are readable from cover. The player can observe and pass through a concealed rock/vegetation route, flank along the shoreline and broken wall, engage from cover, or disengage and reposition if detected.

Stealth is a valid approach, not a fail-state requirement. Enemies communicate detection and intent through animation, voice, position and readable fire. Do not spawn enemies behind the player or apply unavoidable damage from outside the player's awareness.

The encounter teaches aim, fire, reload, cover and hit feedback. It does not demand advanced squad tactics or heavy weapons.

# 5. Chapter 01 mission design

## 5.1 Mission 01-01 — Shore Landing / ساحل فرود

**Narrative purpose:** establish vulnerability, teach core controls and create the first contradiction in the official account.  
**Target duration:** 20–30 minutes.  
**Emotional state:** shock → orientation → first competence → suspicion.

### Beat 1 — The wreck

Ajax regains consciousness among the helicopter wreckage. The beach is wet, the aircraft damaged and the storm easing but not gone. Movement and camera control are learned by reaching a visible equipment marker. Wreckage creates a natural route, not an arbitrary corridor.

**Primary objectives:** recover the field radio; find the trauma kit; collect the weapon cache; reach the injured airman at the relay. These retain the existing objective identities: shore.radio, shore.medkit, shore.cache and shore.reach_relay.

### Beat 2 — The shoreline tells a story

Optional evidence along the beach:
- a damaged rescue marker with a date that conflicts with the official timeline;
- a civilian fishing crate containing a water-damaged family photograph;
- an evacuation notice fixed over an older local notice;
- a portable radio repeating a cut-off emergency message;
- drag marks leading from a vehicle toward a blocked service road.

Optional evidence gives context and journal entries. It never blocks mission completion.

### Beat 3 — The first patrol

The guards secure the route, check a perimeter and communicate by short radio calls. Their dialogue suggests the area was sealed before the public evacuation announcement. A player who listens can learn this without a compulsory cutscene.

### Beat 4 — Relay shack and injured airman

The relay shack is a small, distinctive landmark: concrete lower structure, weathered timber additions, antenna mast, backup generator, sandbags and narrow maintenance room. The injured airman is alive but in shock. He has seen military personnel remove equipment from the coastal relay.

He gives one incomplete line, not an exposition speech. His condition makes the medical resource choice meaningful. The existing objective to reach the injured airman remains the mission's closing objective.

### Beat 5 — First contradiction

The damaged radio reconstructs a fragment that conflicts with a detail in Cypher's briefing. It does not prove Cypher is lying; it proves the official timeline or channel has been altered. Log it as **Echo Trace 01: Shore Interference**.

**Mission end state:** Ajax has basic equipment, a first checkpoint, the injured airman's warning and a reason to proceed inland. Mandatory shore objectives and relay interaction complete the mission; optional clues do not gate it.

## 5.2 Mission 01-02 — Fog Forest / جنگل مه‌آلود

**Narrative purpose:** move from exposed coast to uncertain interior, introduce tactical observation and reveal the human witness.  
**Target duration:** 30–40 minutes.  
**Emotional state:** cautious progress → pressure → discovery → moral uncertainty.

### Beat 1 — Crossing the tree line

The transition is spatially continuous. The coast falls behind through gaps in the trees. The forest is not a uniform wall: dense stands, wet clearings, drainage cuts, rock shelves, a narrow stream and service tracks create distinct subspaces.

The player finds a physical route map marking the forest path, restricted outpost and river exit. This diegetic map complements, not replaces, readable environmental navigation.

### Beat 2 — Observe the patrol

The player reaches a vantage point overlooking a small enemy patrol and communications compound. The objective is to observe/intercept patrol information. Use binocular mechanics only if already supported; otherwise rely on a clear sightline, audio and readable patrol route.

Teach enemy awareness, sound and line-of-sight, foliage and hard cover, the difference between rifleman and heavier guard, and disengagement after detection. Do not overpopulate the forest. Tension comes from uncertainty, not dozens of enemies.

### Beat 3 — The jammer

The jammer is a small practical substation, not a giant science-fiction machine: antenna elements, cable runs, generator, control cabinet and weather protection. The player approaches via service track or trees. Disabling it reduces interference but triggers a detectable system event.

Communicate cause and effect: a status light changes, radio clears briefly, then an automated alert or distant response reveals that the outage was noticed.

### Beat 4 — The captive scientist

Dr. Eldraski is held in a detached secure holding annex near the existing `forest.free_eldraski` objective at (8,164), connected to the main communications outpost by a fenced utility yard. The main outpost is centred near (-10,130); the jammer is on its north service perimeter near (-6,147). This spatial arrangement preserves the authored objective coordinates and makes the rescue location physically consistent with the map.

Offer more than one approach where feasible, but do not build a huge branching infiltration system for this first chapter. The player must understand the compound layout before committing.

After release, Eldraski explains only that the data-core recovery order is incomplete, the network was designed to affect regional habitability, the incident was not simply an accidental industrial fire, and he has raw evidence but cannot prove the whole chain from memory. He does not reveal Marlowe's entire role or the final system architecture.

### Beat 5 — Echo Trace 02

The player reconstructs an erased transmission and compares it with a physical log or terminal record. The fragment uses a phrase such as “containment boundary” where the official report says “weather monitoring perimeter.” Keep it short, subtitled and recorded in the journal.

Preserve the existing authored choice about retaining the raw file or surrendering it under command instruction, including its trust/evidence consequences. Present it clearly and without a timer.

### Beat 6 — The purge begins

The cleanup operation begins earlier than expected. Do not stage a huge scripted bombardment that destroys the forest. Escalate in readable layers:
1. jammer shutdown is acknowledged;
2. distant engines and rotor noise approach;
3. a warning light appears on the compound;
4. an automated loudspeaker or radio announces a containment sweep;
5. one controlled environmental event blocks or threatens a route;
6. Ajax and Eldraski move toward the river exit.

The event must be readable, performant and survivable. It creates urgency without taking control away for too long.

**Mission end state:** Eldraski is free, the authored AR unlock is awarded and Echo Trace 02 creates a stronger contradiction.

## 5.3 Mission 01-03 — Forest Escape / فرار از جنگل

**Narrative purpose:** turn discovery into immediate survival and end the chapter with commitment to the larger operation.  
**Target duration:** 15–25 minutes.  
**Emotional state:** urgency → improvisation → trust under pressure → resolve.

### Beat 1 — A route under pressure

Cypher identifies the river route as the only currently viable extraction corridor. Eldraski recognizes that the cleanup operation began ahead of schedule. This indicates the enemy knew someone reached the outpost, but does not identify who leaked information.

### Beat 2 — Smoke and broken sightlines

The player collects or deploys smoke as a tactical tool. Smoke blocks enemy sightlines for a limited duration; it does not make Ajax invulnerable or erase sound. Provide clear visual feedback and a recovery route if deployed poorly.

### Beat 3 — River cave

The cave is a natural erosion passage widened or reinforced in places by old service work. It is a compact navigation/combat space with a readable entrance landmark, one optional side pocket, a clear main route, one close-range threat or environmental obstacle and a visible exit cue such as light, water reflection or vegetation.

Avoid a confusing maze. The player should feel pressured, not lost due to poor readability.

### Beat 4 — Scout beacon

The scout beacon/Tracker maintains the enemy's location fix. The player disables it. The interaction is quick under pressure and supported by clear audio/visual feedback. Preserve the existing escape.scout objective identity.

### Beat 5 — River extraction

The player reaches the riverbank and signals extraction. The river is a broad visual barrier; a broken bridge and flooded structures are visible farther downstream. The helicopter approaches through mist. Eldraski delivers the proposed chapter-ending line:

> «تو برای نجات ما نیامده‌ای. آن‌ها تو را فرستاده‌اند تا چیزی را از بین ببری که نباید پیدا می‌شد.»

This line requires voice/localization approval and must not imply Ajax already knows the full truth.

Extraction transitions to the northern ridge / Chapter 02 setup. As the helicopter rises above the river valley, the player glimpses the radar ridge and distant restricted zone.

**Mission end state:** Ajax and Eldraski escape the immediate cleanup perimeter; the campaign moves to Chapter 02. The full truth remains unresolved.

# 6. Traversal and route design

Every major objective space should offer at least two meaningful approaches where terrain and fiction support them:

1. **Primary service route:** easiest to read and fastest; more exposed to patrols.
2. **Forest route:** longer and less predictable; offers concealment but poorer visibility and navigation risk.
3. **Terrain/structure route:** rocks, drainage cuts, service corridors, short cave passage or building connections; more demanding but offers tactical advantage or optional evidence.

These are not parallel corridors placed beside each other. They rejoin at believable choke points, overlooks or landmarks.

Navigation language:
- red emergency lighting and red-painted quarantine markings indicate restricted infrastructure;
- faded yellow/black industrial markings identify service hazards;
- old blue/white civilian signs identify village and coast infrastructure;
- orange fabric, reflective tape or smoke marks temporary military routes;
- antenna silhouettes and power cables guide the player toward communications landmarks;
- water sound and slope guide the player toward the river valley.

Sightline requirements:
- the beach provides a clear first view of the relay landmark;
- the tree line partially conceals the compound, then reveals it through a deliberate gap;
- a forest overlook lets the player read the patrol loop before entering;
- the jammer is visible from at least one approach, not every angle;
- the river is audible before fully visible;
- extraction is recognizable from terrain silhouette and a clear signal location.

# 7. Encounter and enemy design

Every encounter needs a readable start state, clear enemy positions or patrol logic, usable cover, a retreat/recovery route, a believable reason enemies are present, stealth or combat resolution where appropriate, and no unavoidable damage without warning.

| Mission | Enemy role | Teaching purpose |
|---|---|---|
| 01-01 | Two basic sentries / rifle patrol | Awareness, cover, aim and first engagement |
| 01-02 | Rifleman patrol and one heavier guard | Observation, flanking and compound entry |
| 01-03 | Search patrols and scout tracker | Break line of sight, smoke and movement under pressure |

Existing campaign enemy identities and patrol coordinates remain the implementation source of truth until a separately reviewed data change is made. This table describes intended encounter roles; it does not authorize overwriting placements.

Enemy perception must be consistent. Vegetation reduces sightlines but does not create arbitrary invisibility. Sound matters only with understandable feedback. Search behaviour investigates the last known position rather than magically tracking through solid cover. Alert escalation is telegraphed with animation, voice and movement.

# 8. Environmental storytelling and evidence

Use three evidence layers:

- **Immediate visual story:** evacuation notices, abandoned meals, damaged boats, sealed doors, broken windows, military barriers and signs of hurried departure.
- **Optional human records:** voice recordings, handwritten notes, family photographs, clinic logs, school notices, fishing manifests and local radio fragments.
- **Mission-critical evidence:** radio fragments, jammer records, outpost logs and Eldraski's testimony. These remain accessible through the main path and cannot be hidden behind optional exploration.

Each major clue answers one question and raises another. The evacuation notice proves movement was restricted; the fishing manifest suggests supply deliveries continued after closure; the relay log shows a changed transmission; the jammer record reveals deliberate communications interference; Eldraski explains the broad purpose but cannot authenticate every record.

Echo Trace fragments are replayable, subtitled and journaled. If degraded, the UI communicates uncertainty rather than displaying a definitive transcript.

Recommended optional Chapter 01 discoveries: one family home, fishing shed with water-damaged ledger, roadside evacuation checkpoint, ranger/hunter shelter, jammer maintenance cache, sealed outpost utility room and small cave alcove. Each gives a distinct reward: context, modest resource, map annotation or short character line. Avoid filler collectibles.

# 9. Art direction, weather and audio

**Mood:** grounded, humid, restrained, ominous and human.  
**Reference ecology:** southern Caspian coast and Hyrcanian forest.  
**Visual contrast:** organic forest against practical military infrastructure; traces of civilian life against cold quarantine procedure.

Material language:
- coast: wet sand, dark pebbles, salt-stained concrete, driftwood, oxidized steel and washed-out fishing paint;
- village: damp plaster, weathered brick, timber, old tile roofs, faded signage and domestic objects;
- forest: broadleaf trunks, layered understory, fern, moss, wet leaf litter, exposed roots and muddy water;
- outpost: reinforced concrete, corroded metal, cable trays, utility lighting, sandbags and field repairs;
- river: dark moving water, silt, wet rock, broken concrete and flood-flattened vegetation;
- quarantine evidence: faded hazard labels, temporary fencing, sealed containers, warning lamps and military tape.

Do not make every surface bright red. Red Bay is the place name; the world must not look like a monochrome red filter.

Chapter 01 begins after a storm. Weather may ease during the first mission, remain humid and misty in the forest, and darken during escape. This is an authored progression, not necessarily a fully simulated dynamic weather system.

Use layered distance fog rather than expensive volumetric fog everywhere; controlled wet-surface response; restrained puddle reflections; foliage movement where it contributes to silhouette; baked or mixed lighting for static structures; limited dynamic lights for generators and warning beacons; and clear combat readability. Mood must never defeat gameplay legibility.

Distinct sound beds:
- coast: surf, wind, loose rigging, distant gulls and wreckage creaks;
- village: shutters, hanging signs, loose sheet metal and radio noise;
- forest: leaf movement, trickling water, insects, distant birds and branches;
- outpost: generator hum, electrical buzz, metal resonance and radio interference;
- cave: close water, dripping, footsteps and restrained low-frequency resonance;
- river: moving water, valley wind and distant structural creaks.

Silence is a designed state. Use score selectively at the crash, first evidence contradiction, purge escalation and extraction.

# 10. Building interiors and interactions

Not every building must be enterable. Every building presented as enterable must have a clear reason and a complete interaction loop.

Each enterable interior needs a readable entrance/exit, unobstructed player capsule and camera, consistent door prompts, authored object clusters, limited loose physics objects, validated collision/navigation and lighting readable on common phone displays.

Priority interiors for Chapter 01:
1. relay shack;
2. one optional civilian home or fishing shed;
3. one forest shelter;
4. jammer control room;
5. outpost holding room;
6. cave service alcove only if it adds navigation or evidence value.

The chapter does not need dozens of furnished interiors. It needs a small number of memorable, finished interiors.

# 11. Android performance rules

Target a visually strong Android experience, not a PC/console scene blindly reduced in resolution. Establish budgets through profiling on representative low-, mid- and high-tier devices before committing to asset density.

Required practices:
- divide the world into streaming/activation sectors;
- use LOD groups or equivalent distance-based mesh variants;
- use occlusion culling where geometry and camera paths justify it;
- use GPU instancing for repeated vegetation and static props where compatible;
- combine static geometry selectively, without sacrificing culling or interaction;
- use texture atlases and device-appropriate compressed formats;
- limit real-time shadow casters and shadow distance;
- bake static lighting where practical;
- use simple colliders and avoid unnecessary MeshCollider complexity;
- pool frequently spawned effects and projectiles;
- control particle overdraw and transparent foliage;
- avoid expensive full-screen post-processing stacks;
- profile CPU, GPU, memory, draw calls, overdraw, physics and loading stalls separately.

No FPS, memory or draw-call claim is accepted until measured on target devices. Visual settings may vary foliage density, shadow quality and effects; low settings must preserve navigation, enemy readability and mission logic.

# 12. Pacing, objectives and checkpoints

Intended chapter rhythm:

| Sequence | Approx. share | Player activity |
|---|---:|---|
| Crash recovery and orientation | 10% | Learn movement and inspect wreckage |
| Shore exploration and first patrol | 20% | Loot, observe, choose stealth or combat |
| Relay and first contradiction | 10% | Meet injured airman and inspect radio |
| Forest navigation and patrol study | 15% | Read terrain, collect map, observe enemy |
| Jammer and outpost infiltration | 20% | Tactical encounter and interaction |
| Eldraski release and evidence | 10% | Dialogue, choice and Echo Trace |
| Cave and river escape | 15% | Smoke, tracking device and extraction |

These are pacing targets, not fixed stopwatch timings.

At all times the player should understand the current primary objective, next visible landmark or route, nearby optional clue, detection/search state and consequence of an interaction before committing. Use one primary objective and a small number of optional discoveries. Journal entries preserve found evidence.

Checkpoint candidates:
- after shore equipment recovery;
- after first patrol/relay resolution;
- before jammer/outpost encounter;
- after Eldraski is freed;
- before final river escape.

Checkpoint restoration must preserve completed objectives, mission-critical evidence and campaign choices. A failed escape attempt restarts fairly, not from the beginning of the chapter.

# 13. Acceptance criteria

Chapter 01 is not content-complete merely because terrain exists.

**Narrative gate**
- All three mission premises align with the canonical story bible.
- Crow and Marlowe remain distinct.
- Cypher is ambiguous but not prematurely exposed as villain.
- Shadow's later compromised status is not falsely revealed in Chapter 01.
- Eldraski gives partial, credible information, not the whole plot.
- Echo Trace clues are cross-checkable and replayable.
- Critical spoken information has subtitles and a visual or journal equivalent.

**Level-design gate**
- Coast, forest, outpost and river read as distinct spaces.
- Each major encounter has cover, readable enemy intent and recovery route.
- Main route is clear without relying only on floating markers.
- Optional routes reward exploration without hiding progression.
- No dead-end, collision trap or camera obstruction blocks progress.
- Cave and river escape remain readable under pressure.

**Art gate**
- Civilian, military and research environments have distinct material language.
- The Caspian inspiration feels authentic, not like a tourist postcard.
- Repetition is controlled through composition, rotation, scale and prop clusters.
- Gameplay silhouettes remain readable in fog and rain.

**Technical gate**
- Existing mission and objective IDs remain compatible.
- Existing runtime scene composition and current map asset integration are not silently replaced.
- Unity import and scene validation pass.
- Navigation covers all intended AI routes.
- Android builds and physical-device profiling are completed.
- Performance is measured; no unverified claim is published.

# 14. Production sequence and deliverables

1. **World layout:** master top-down map, district boundaries, coast, watershed, ridge, landmarks and Chapter 01 playable envelope.
2. **Greybox terrain:** elevation, beach, forest floor, river valley, cliffs and traversal slopes.
3. **Route blockout:** service path, forest flank, outpost approaches, cave and extraction.
4. **Encounter blockout:** cover, patrol routes, sightlines, retreat paths and objective positions.
5. **Mission integration:** connect existing mission/objective IDs without changing their identities.
6. **Narrative pass:** radio beats, Echo Trace records, optional evidence, Eldraski dialogue and choice presentation.
7. **Art pass:** architecture, vegetation, materials, props, weather and lighting.
8. **Audio pass:** regional ambience, foley, radio treatment, music cues and combat feedback.
9. **Optimization:** sectors, LODs, occlusion, texture budgets, colliders, lighting and effect budgets.
10. **QA and acceptance:** mission completion, failure recovery, save/load, accessibility/readability, Unity validation and Android device profiling.

Every phase produces a reviewable deliverable and passes its acceptance gate before the next phase expands scope. Do not detail-dress a route before navigation and encounter logic are stable.

# 15. Relationship to existing repository assets and data

Read this document alongside:
- Documentation/CAMPAIGN_STORY_BIBLE.md
- Documentation/CAMPAIGN_NARRATIVE_BLUEPRINT.md
- Documentation/CAMPAIGN_RUNTIME_INTEGRATION.md
- Documentation/MAP_ASSETS.md
- FieldPlayer/src/data/Campaign.json
- the current Unity Chapter 01 scene and runtime environment composition.

The existing Campaign.json objective IDs, mission IDs, choice definitions and enemy data remain the current data contract. The world-scale map is a design target, not a replacement for prototype coordinates. Any future data migration must be a separate reviewed change with tests and a clear mapping.

The modular Red Bay communications outpost documented in MAP_ASSETS.md is retained. This specification gives it a stronger narrative and spatial role; it does not remove, relocate or claim to have rebuilt it.

# 16. Final creative direction

Red Bay should be beautiful in the uncomfortable way a real abandoned place can be beautiful: rain moving across dark water, green forest swallowing a road, a fishing boat left against a broken pier, a generator still running behind a military fence, and a radio repeating a message no one was supposed to hear.

The player should leave Chapter 01 with three memories:
1. the physical vulnerability of waking alone beside the wreck;
2. the moment a small piece of evidence makes the official mission story unreliable;
3. extraction over the river, with the larger quarantined island visible through the fog.

The chapter succeeds not by the number of buildings or enemies, but by whether the player understands the immediate mission, cares about the witness, remembers the places crossed and wants to know what Project Dead Earth really is.

**Design north star:** make Red Bay feel like a coherent place first, a tactical level second and a narrative mystery throughout.
