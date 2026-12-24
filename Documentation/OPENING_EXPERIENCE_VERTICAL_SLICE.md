# DEAD-EARTH — Opening experience vertical slice

**Implementation branch:** `feature/opening-experience-vertical-slice`  
**Status:** first-launch narrative sequence, procedural 3D command-center environment, and first-mission briefing implemented in the existing MainMenu runtime. The helicopter insertion shot and custom authored art/audio package remain follow-up work.  
**Product contract:** `Documentation/AAA_GAME_VISION_AND_QUALITY_BAR.md`

## Player-facing flow

1. Unity loads the existing `MainMenu` scene and its existing `TitleConsole` component.
2. On a fresh local profile, `TitleConsole` presents three short, skippable, bilingual incident cards before drawing the existing menu.
3. The cards establish the authored canon without inventing a new incident:
   - Red Bay / South Shore — the evacuation record is incomplete.
   - Coastal Relay — a recovered field record contradicts the official register.
   - Three Knocks — an emergency pattern persists beyond the known relay; Ajax is deployed to recover the original evidence.
4. The player can continue card-by-card or skip the sequence. Completion is stored in PlayerPrefs under `dead_earth_opening_v1`.
5. Returning players go directly to the existing menu. The REPLAY OPENING action replays the narrative cards and Red Bay-to-command-center reveal without changing campaign progress. Existing Continue, New Campaign, Campaign Dossier, Armory, Squad Files, Echo Archive, Settings, Credits and Exit behavior is retained.
6. The menu camera builds a compact 3D command center at runtime: observation panes, operational wall displays, a generated Red Bay tactical map, a holographic table, status pedestals and low-cost lighting.
7. After the first-launch cards, the existing Red Bay vista (`Art/RedBay`) fades into the 3D command center while the camera dollies into its home position. The transition is unscaled and can be skipped with Escape.
8. The existing Deploy / New Operation action opens a bilingual briefing for mission 01-01. It uses the canonical mission ID and approved task wording, and only starts the campaign after the player selects Deploy Ajax.
9. Deployment enters the existing 01-01 film sequence in `QuietLanding` (Approach / Mayday / Shore art, existing Rotor and Mayday audio). The existing first-mission guard (`!hasPlayerPosition && missionId == 01-01`) prevents replay on save resume. The film now applies a restrained, unscaled Ken Burns push to the existing stills; it does not invent or substitute a helicopter model.

## Runtime integration

- The sequence runs inside `Assets/Scenes/MainMenu.unity` through the already-attached `TitleConsole`; no new scene or Build Settings entry is required.
- It reuses the serialized `keyArt` for the incident cards and non-home pages, existing `FieldUI` safe-area layout, language selection, UI scaling, and existing `FieldAudio` score route (`Three_Impulses`, `Coast`).
- The home screen now renders the procedural 3D command center behind its existing translucent UI; it does not obscure the existing Ajax portrait or replace the approved character asset.
- The first-launch transition reuses the existing Red Bay key art and fades it away while the menu camera moves from an exterior approach position into the command center. Returning players skip this arrival shot; Replay Opening plays it again.
- The command center geometry and tactical map are generated from built-in Unity primitives and a single 256×256 runtime texture. This is a functional presentation scaffold, not a substitute for final authored environment art.
- It uses `GameFlowState.Intro` while the cards are active and returns to `MainMenu` before the existing menu is drawn.
- Campaign/save ownership remains in `CampaignDirector` and `AdventureSaveSystem`. The intro does not write campaign progress or change mission/objective IDs.
- No Ajax model, approved character asset, save schema, mission data, or scene catalog was modified.

## Quality and acceptance requirements

### Opening sequence
- First launch: all three cards render in English and Persian, in the correct order.
- Each card is readable on supported landscape aspect ratios and within device safe areas.
- Continue advances exactly one card; Skip exits immediately; neither action starts a mission.
- The sequence is shown once per local PlayerPrefs profile. Returning launch goes straight to the home menu.
- Missing key art must use the existing `FieldUI.Cover` fallback without blocking menu access.
- The sequence must not leave `Time.timeScale` at zero or leave the app in `Intro` state after completion.
- App pause/resume and back navigation must not corrupt campaign saves or duplicate the sequence.

### Main menu and campaign integrity
- Existing menu options and callbacks remain reachable.
- Continue resumes the saved Chapter 01 mission; New Campaign keeps the existing confirmation behavior.
- Chapters 02–05 remain clearly identified as previews until their authored gameplay slices meet the project quality contract.
- No intro text may contradict `DirectorScripts.json`; future narrative revisions must be checked against that file.

### Mobile performance
- No new runtime texture, mesh, shader, network request, or asset download is introduced by this slice.
- UI work is bounded to three cards and existing UI primitives.
- Verify on representative Android devices for frame pacing, safe areas, touch response, memory and load time before calling this production-ready.

## Asset inventory and provenance

### Reused assets (already in the repository)
- Main-menu key art and wordmark, assigned on the existing MainMenu scene object.
- Existing FieldUI fonts and bilingual display path.
- Existing audio score route used by the current menu.
- Existing ambient and music library under `Assets/Resources/Audio/`, including Rotor, Coast, Mayday and the existing insertion score.
- Existing cinematic stills under `Assets/Resources/Art/` (Approach, Mayday, Shore) used by the canonical first-mission film.

No binary art, audio, model, animation, or scene payload was fabricated or imported in this change. The opening cards are intentionally a low-risk first vertical slice, not a claim that a complete cinematic package has shipped.

### Required assets for the next cinematic milestone

| Asset | Purpose | Acceptance bar |
|---|---|---|
| Red Bay establishing panorama | Replace static menu key art during cold open | Authored for DEAD-EARTH, correct geography/mood, 16:9 plus safe crop, optimized texture, source/license recorded |
| Coastal relay close-up / evidence insert | Give the contradiction a physical visual anchor | Consistent with mission 01-01 props and evidence IDs; no invented canon |
| Radio transmission voice takes | Humanize the opening report | Approved script from narrative canon, clean dialogue edit, subtitles, language metadata, normalized loudness |
| Rotor / aircraft ambience | Bridge briefing to deployment | Licensed or original, loop/edit points documented, mobile decode budget checked |
| Ajax insertion animation and aircraft shot | Connect briefing to playable arrival | Uses the approved Ajax rig/model unchanged; animation reviewed in-engine |
| Command-center environment set | Upgrade the existing menu into a living operations space | Modular, baked lighting where suitable, LOD/collider policy, low-overdraw UI, Android memory budget |
| UI signal/map overlays | Make campaign state legible in the command center | Data-driven from actual save/campaign state; never imply unavailable missions are playable |
| Timeline/camera/audio authoring | Control cold open and deployment pacing | Skippable, subtitle-aware, safe on interruption, no duplicate intro when resuming a save |

### Asset import gate

Every added asset must include its Unity `.meta` file, stable GUID, source URL or creator, license/usage rights, original dimensions/format, import settings, target platform, and any required attribution. Prefer existing project assets when they meet the quality bar. Do not commit placeholder binaries, unlicensed marketplace content, generated claims of provenance, or assets that silently replace the approved Ajax payload.

## Not implemented in this slice

- A fully modeled/animated helicopter insertion shot and external aircraft mesh. The existing 01-01 film sequence remains authoritative and has been enhanced with motion on its approved stills; no replacement aircraft asset is fabricated.
- New custom panorama, helicopter/character animation, voiceover, sound design, or final authored environmental meshes.
- A dedicated Timeline/PlayableDirector asset and final automated PlayMode verification of the whole sequence.
- Android device verification or Unity Editor compilation.

These are explicit follow-up deliverables, not implied by the presence of this document or the three opening cards.
