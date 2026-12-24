# DEAD-EARTH — Character Expansion Roster 34

**Target:** Unity 6000.7.1f1, URP, offline Android  
**Visual direction:** grounded semi-realistic coastal-collapse survival  
**Scope:** 34 non-Ajax archetype definitions: 20 BLACKTIDE, 7 SURVIVORS and 7 INFECTED.  
**Chapter 01 runtime roster:** 50 BLACKTIDE enemy appearances across missions 01-01 / 01-02 / 01-03 (17 / 17 / 16).

## Narrative and art-direction contract

The roster belongs to Red Bay, the southern Caspian coast, the Hyrcanian forest, the relay network, the quarantine infrastructure and the Dead Earth nanochemical crisis. BLACKTIDE remains a human military faction. INFECTED is a separate family and must not be mixed into human patrols without an explicit narrative decision.

The visual target is not clean military cosplay, neon sci-fi or generic zombie-theme-park design. Use natural skin pores, microtexture, subtle redness, small spots, scars and asymmetry; no plastic smoothing or beauty retouch. Clothing should show damp woven fabric, wet/dry variation, salt bloom, mud, abrasion, repaired seams and oxidized fasteners. Equipment must have believable attachment, weight and use wear. Silhouettes must remain readable at mobile camera distance.

## Complete 34-entry roster

| # | ID | Faction | Character / role |
|---:|---|---|---|
| 1 | bt-01-scout | BLACKTIDE | Tarin Vale — Scout |
| 2 | bt-02-rifleman | BLACKTIDE | Darya Kest — Rifleman |
| 3 | bt-03-lookout | BLACKTIDE | Nima Soren — Lookout |
| 4 | bt-04-patrol-lead | BLACKTIDE | Ilian Voss — Patrol Lead |
| 5 | bt-05-heavy-guard | BLACKTIDE | Boris Kade — Heavy Guard |
| 6 | bt-06-flanker | BLACKTIDE | Ramin Dast — Flanker |
| 7 | bt-07-field-medic | BLACKTIDE | Sadaf Mehr — Field Medic |
| 8 | bt-08-radio-tech | BLACKTIDE | Kian Rusk — Radio Technician |
| 9 | bt-09-rain-patrol | BLACKTIDE | Mara Venn — Rain Patrol |
| 10 | bt-10-night-patrol | BLACKTIDE | Soren Pike — Night Patrol |
| 11 | bt-11-veteran | BLACKTIDE | Farhad Orl — Veteran |
| 12 | bt-12-breacher | BLACKTIDE | Leyla Dorn — Breacher |
| 13 | bt-13-signal-interceptor | BLACKTIDE | Mina Rook — Signal Interceptor |
| 14 | bt-14-breach-specialist | BLACKTIDE | Oren Vask — Breach Specialist |
| 15 | bt-15-tracker | BLACKTIDE | Soren Pell — Tracker |
| 16 | bt-16-detention-warden | BLACKTIDE | Vera Noll — Detention Warden |
| 17 | bt-17-comms-officer | BLACKTIDE | Hadi Mercer — Communications Officer |
| 18 | bt-18-dock-enforcer | BLACKTIDE | Petra Sol — Dock Enforcer |
| 19 | bt-19-purge-liaison | BLACKTIDE | Nadia Kelm — Purge Liaison |
| 20 | bt-20-evidence-custodian | BLACKTIDE | Reza Nouri — Evidence Custodian |
| 21 | sur-13-rescue-swimmer | SURVIVORS | Elias Venn — Rescue Swimmer |
| 22 | sur-14-village-guide | SURVIVORS | Nastaran Dary — Village Guide |
| 23 | sur-15-scientist | SURVIVORS | Dr. Arman Saye — Field Scientist |
| 24 | sur-16-river-boatwoman | SURVIVORS | Pari Nouri — River Boatwoman |
| 25 | sv-05-evacuation-guide | SURVIVORS | Roya Daryan — Evacuation Guide |
| 26 | sv-06-mechanic | SURVIVORS | Arman Khosravi — Field Mechanic |
| 27 | sv-07-radio-amateur | SURVIVORS | Niloofar Saye — Radio Amateur |
| 28 | inf-17-shoreline-drifter | INFECTED | The Drowned — Shoreline Infected |
| 29 | inf-18-forest-stalker | INFECTED | The Rootwalker — Forest Infected |
| 30 | inf-19-flooded-bloater | INFECTED | The Siltbound — Flooded Infected |
| 31 | inf-20-containment-runner | INFECTED | The Runner — Runner Infected |
| 32 | inf-05-echo-carrier | INFECTED | The Husher — Echo Carrier |
| 33 | inf-06-brine-stalker | INFECTED | Brine Stalker — Brine Stalker |
| 34 | inf-07-ash-sentinel | INFECTED | Ash Sentinel — Ash Sentinel |

## Runtime integration

- Archetype data: Assets/Resources/CharacterArchetypes/Expansion20.json
- Profile data: Assets/Resources/EnemyProfiles/Chapter01.json
- Mission 01-01 spawn data: Assets/Resources/Landing.json
- Mission 01-02 and 01-03 spawn data: Assets/Resources/Campaign/MissionLayouts.json
- Typed catalog and validation: Assets/Scripts/Characters/CharacterArchetypeCatalog.cs
- Editor validator: DEAD-EARTH > Characters > 34-Character Expansion Validator
- Model compatibility audit: DEAD-EARTH > Characters > Run 34-Character Model Compatibility Audit
- Persian character dossier: Documentation/CHARACTERS/CHARACTER_DOSSIER_BIBLE_FA.md
- Encounter and roster bible: Documentation/Production/BLACKTIDE_CHAPTER01_ENCOUNTER_BIBLE_FA.md

The filename and Resources key Expansion20 are retained for backward compatibility; they do not describe the current entry count.

The 50 runtime profiles are individuals, not 50 separate meshes. Each profile points to one role archetype and carries call sign, bilingual biography/task/callouts, squad membership, commander status, knowledge tier, routine style and bounded personality tuning.

## Model strategy and honest asset status

The correct production strategy is a small number of compatible humanoid base rigs with modular equipment, clothing, head/hair/face variation and condition layers. A different material tint alone does not create a distinct character.

Current runtime geometry still resolves through the existing Sentry and Warden model families. No new BT-01…BT-20 model meshes, rigged prefabs, UV/PBR sets, retargeted animation clips or Android-ready LOD packages were generated or imported in this implementation pass. BT-19 and BT-20 have detailed full-body generation prompts in the catalog, but prompts are not models.

Every new model remains pending until source provenance/license, scale/axis/pivot, Humanoid mapping, skin weights, deformation, UV0, normal/tangent data, PBR maps, material count, LODs, weapon socket, animation compatibility and Android memory/draw-call budgets are inspected.

The legacy FieldModels.cs loader reads a narrow custom GLB-derived .bytes payload; it is not a general glTF/FBX skinned-character importer. Never copy an arbitrary GLB/FBX into Resources/Models and assume it will work. Any import route must be explicit and compatible with FieldActor's current animation and weapon-mount contract.

## AI and encounter contract

The 50 chapter appearances are distributed across seven operational units and eight tactical squads. Individual, squad and command knowledge is implemented in the existing enemy brain/coordinator, not by a second AI stack. Profiles are bounded by evidence memory, source provenance, delayed reports and commander-only relay. Routine pauses use existing Look/Listen clips; no missing animations are fabricated.

See Documentation/BLACKTIDE_ENEMY_AI.md for the implemented architecture and exact tuning defaults.

## Verification boundary

Static JSON/Python validation and EditMode regression tests are authored. Unity Editor compilation, prefab/scene validation, Play Mode, NavMesh, Android build, FPS/memory/thermal profiling and device visual QA remain deferred to the final integration stage. No model, rig, animation, audio or runtime behavior is labeled production-ready without its actual acceptance evidence.
