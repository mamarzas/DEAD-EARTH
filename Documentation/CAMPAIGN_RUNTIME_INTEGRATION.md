# DEAD-EARTH — Campaign runtime integration

**Status:** authored campaign runtime contract and code modules. Not a claim that the Unity project is a playable, scene-wired campaign.

## Canonical narrative resolution
- General Crow is the public military commander and field authority.
- Dr. Marlowe is the hidden scientific/political architect of Project Dead Earth. They are separate collaborators, not alternate names.
- Project Dead Earth is a networked nanochemical dispersal experiment designed to render contested regions biologically uninhabitable while disguising the result as environmental collapse.
- Shadow is compromised under coercion: he traded limited route intelligence to protect hostages. His actions still expose the squad, so the player may rescue and confront him or leave him. At least three earlier clues must foreshadow the choice.
- Cypher is a real command officer whose channel is selectively spoofed and constrained. He is neither a secret villain nor automatically innocent; the player judges him from authenticated evidence.

## Five chapters / fifteen missions
1. **The Quiet Landing** — 01-01 Shore Landing; 01-02 Fog Forest; 01-03 Forest Escape.
2. **The Fog Line** — 02-01 Ridge Rally; 02-02 Silent Convoy; 02-03 Relay Station.
3. **Black Site** — 03-01 Perimeter; 03-02 Ash Archive; 03-03 The Witness.
4. **Broken Command** — 04-01 Broken Command; 04-02 Shadow Signal; 04-03 Crow's Tribunal.
5. **Last Signal** — 05-01 Core Descent; 05-02 Last Transmission; 05-03 Last Signal.

The full campaign catalog, stable mission/objective IDs, radio lines and choice IDs are authored in `Assets/Scripts/Story/CampaignContent.cs`. Runtime progress is coordinated by `CampaignDirector`; world objects use `CampaignObjectiveInteractable`, `CampaignChoiceInteractable`, `CampaignRadioBeat` and `CampaignDialogueTrigger`.

## Player-facing loop
Briefing/radio cue → traverse and scout → optional stealth or combat → interact with mission prop → collect and compare evidence → resolve an explicit choice → update journal/checkpoint → advance mission. A mission advances only after every objective ID in its authored list is completed. Duplicate objective, choice, evidence and radio-beat IDs are idempotent.

The Director's Bible v2 is authored in `Documentation/CAMPAIGN_DIRECTORS_BIBLE_V2_FA.md`. Runtime story cards and objective dialogue routing are defined in `Assets/Resources/Campaign/DirectorScripts.json` and loaded by `CampaignStoryScriptLibrary`. `QuietLanding` listens to `CampaignDirector.ObjectiveCompleted`, requests the corresponding dialogue through the existing campaign dialogue queue, displays the bilingual mission debrief, and plays the matching ending card after `ResolveEnding`. The current release adds 36 objective-cued lines for Chapters 02-05 and three two-line ending sequences. New lines are caption-only; no new voice recordings are implied.

## Choices and endings
Choice results are saved as stable IDs and update three readable narrative dimensions: evidence score, squad trust and survivor outcomes. A separate stealth-evidence flag tracks the exposed-truth route. Ending resolution is deterministic:
- **Truth:** evidence score ≥ 5, stealth evidence present and Eldraski alive.
- **Sacrifice:** evidence score ≥ 3, squad trust ≥ 2, Eldraski alive and Shadow rescued.
- **Escape:** fallback when neither of the above is earned.

These are transparent gates, not a hidden morality score. A production UI must explain choice consequences before confirmation and show the resulting journal change afterward.

## Scene wiring required
1. Put one `AdventureSaveSystem` and one `CampaignDirector` on the persistent bootstrap object.
2. Subscribe HUD/journal/dialogue presentation to `MissionChanged`, `ObjectiveCompleted`, `MissionReadyToAdvance`, `ChoiceRequested`, `ChoiceResolved`, `RadioRequested`, `DialogueRequested` and `EndingResolved`.
3. Place `CampaignObjectiveInteractable` on objective props and set its stable objective ID exactly as listed in CampaignContent.
4. Place `CampaignChoiceInteractable` at choice locations; UI must call `ResolveChoice(choiceId, true/false)` after explicit player confirmation.
5. Place `CampaignRadioBeat` and `CampaignDialogueTrigger` on trigger volumes; configure collider as trigger and use the Player tag. Dialogue beat IDs must match the current mission and are persisted once per campaign.
6. Assign EchoTraceDefinition assets with globally unique IDs. For narrative evidence, call `CampaignDirector.DiscoverEvidence` after the trace is reconstructed, not merely when the prop is visible.
7. Wire mission debrief to `AdvanceMission` only after `MissionReadyToAdvance`; do not auto-advance during active combat.

## Save compatibility
The current save contract is schema v3 and stores campaign mission, objective, choice, radio-beat, dialogue-beat, evidence, trust, survivor, ally and ending state. Schema v1 files remain loadable; absent v2 arrays and values are initialized safely. Unknown future schemas remain rejected and backup recovery remains enabled.

## Current integration boundary (main, 2026-12-20)
The canonical root now contains a Unity project manifest, a pinned Editor version,
`MainMenu` and `Chapter01` scenes, three character prefabs, runtime Resources data,
and EditMode/PlayMode test assemblies. The scenes are lightweight bootstrap assets;
most Chapter 01 world, actor and UI content is composed by runtime code.

This is not a complete 15-mission production campaign. Chapter 01 missions 01-01 through
01-03 have the current authored gameplay path. Mission IDs in Chapters 02-05 can progress
through the shared Chapter01 fallback greybox; the new objective cues and debriefs execute
there, but those chapters still lack dedicated authored scenes, final environment art,
bespoke encounter layouts and final character performances. The director manifest is
runtime-connected narrative content, not proof that all fifteen production levels are done.

The Unity-generated `Packages/packages-lock.json` and
`ProjectSettings/ProjectSettings.asset` are still absent. The pinned project must be
opened in Unity 6000.7.1f1 to resolve packages and generate those files; Editor
compilation/import, EditMode/PlayMode execution, Android IL2CPP packaging and physical
device QA remain unverified.
