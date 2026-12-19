# DEAD-EARTH — Product Experience & Direction

Status: implementation blueprint + first runtime systems. This is not a claim that scenes, art, trailer, APK or device QA already exist.

## Product promise
A single-player, offline, third-person cinematic survival shooter with exploration, tactical combat, environmental puzzles and consequential narrative choices. The player explores a storm-damaged island, scavenges, helps survivors, uncovers evidence, prepares for hostile encounters and chooses when to fight, evade or investigate. Combat supports the story; it does not replace it.

## End-to-end player journey
1. Android launch: native OS splash -> Unity bootstrap -> load local settings -> lightweight studio/game mark -> optional skippable intro movie (first launch only) -> title menu.
2. First run: language choice (Persian default), accessibility/subtitle confirmation, short control tutorial, privacy/offline notice. No account or network permission required for core play.
3. Main menu: cinematic island background, logo/title, Continue (disabled without save), New Journey, Chapters (unlock-gated), Journal/Collection (optional), Settings, Credits, Exit. Keep one clear primary action.
4. New journey: short narrative prologue -> chapter card -> loading screen with rotating world facts -> playable scene.
5. Gameplay: minimal HUD (health, compact ammo/weapon state, one current objective, interaction hint); touch movement zone bottom-left; camera drag bottom-right; context actions appear only when relevant; pause button top corner. Avoid permanent clutter, floating damage numbers and decorative icon clutter.
6. Pause: Resume, Journal, Objectives, Map (when available), Settings, Restart checkpoint, Return to title. Confirm destructive/restart actions.
7. Story interaction: focus object/NPC -> contextual prompt -> dialogue panel -> next/choice -> consequence toast/journal update. Choices must be readable and never timed by default.
8. Chapter end: cinematic transition -> summary of discoveries/helped characters -> next chapter unlock -> Continue.
9. Return: autosave at safe checkpoints, chapter transitions and app background. Continue restores scene, checkpoint and progression.
10. Credits/exit: credits scroll is skippable; exit asks confirmation on mobile then returns control to OS.

## Screen inventory and acceptance
| Screen | Required elements | Acceptance |
|---|---|---|
| Boot | splash, settings init, safe fallback | no blank screen; menu reached after boot |
| Intro | logo/title, skip | skip works immediately; shown once unless replayed |
| Main menu | continue/new/chapter/settings/credits/exit | Continue reflects save validity |
| Chapter select | chapter cards, lock state, synopsis | locked chapter cannot load |
| Loading | progress/ambient hint | input blocked; no duplicate load |
| Gameplay HUD | objective, interaction, pause | safe areas respected on 16:9 and tall screens |
| Pause | resume, journal, settings, title | timeScale restored on every exit path |
| Journal | discovered notes, quests, people | entries persist offline |
| Inventory | item icon/name/count, capacity | story evidence, provisions, crafting resources and ammunition use clear categories and bounded stacks |
| Settings | audio, graphics, controls, language, access | persists after process restart |
| Dialogue | speaker, subtitle, choices | long Persian text wraps; choices have focus state |
| Chapter summary | discoveries, story recap, next | repeat-safe; checkpoint saved |
| Credits | names, acknowledgements, back | skippable and no soft lock |

## Main menu visual direction
Use an original visual identity: desaturated coastal landscape, distant fog, restrained warm accent, large readable typography, subtle parallax, restrained motion. Avoid copying another game's exact layout, icon art, logo, typography or screenshots. Use consistent original line icons: play/continue, new page, map, journal, backpack, sliders, headphones, language/globe, accessibility, credits, exit. Pair every icon with a text label; do not rely on icon-only meaning.

## Settings specification
- Audio: master/music/effects sliders; mute toggle.
- Graphics: quality presets (Low/Medium/High), 30/60 FPS target, motion-effects toggle; show a warning that actual frame rate depends on device.
- Controls: look sensitivity, invert Y, left/right-handed layout, vibration toggle, button scale.
- Accessibility: subtitles on/off, subtitle size, high-contrast interaction prompt, camera shake toggle, hold/toggle options where applicable.
- Language: Persian first; English fallback. Persian UI must use a tested RTL shaping solution and mirrored layout rules, not just right alignment.
- Data: clear local save with confirmation; reset settings separately.

## UX rules
- Touch targets >= 48 dp equivalent; leave Android gesture/navigation insets clear.
- Every modal has visible close/back; Android Back maps to close -> pause -> menu in that order.
- Loading and save operations show feedback; avoid blocking the main thread.
- Destructive actions require confirmation.
- Offline is the default: no login, telemetry or network dependency for progression.
- Store only local preferences/progress. Explain any optional diagnostics before adding them.

## Narrative and content direction
Five chapters, each with a strong visual landmark, one central mystery, two optional discoveries, one survivor story, one environmental puzzle, tactical encounters with stealth/cover alternatives and a calm chapter resolution. A signature Echo Trace field-recorder mechanic lets players reconstruct authored fragments of the island's past and connect evidence to later choices. Story beats are authored as data, not hard-coded into scene scripts. Dialogue and objective text use localization keys.

## Production pipeline
Concept -> narrative beat sheet -> storyboard/animatic -> greybox level -> interaction pass -> lighting/audio pass -> accessibility pass -> device profiling -> QA sign-off -> release candidate. Trailer is a separate edited video deliverable; the runtime intro should be short, skippable and not block returning players.

## Current implementation boundary
Runtime code added in this milestone: app flow state/controller, boot sequence, local settings, quest data/progress, dialogue data/player, inventory foundations, menu button actions, health/damage, weapon handling and basic enemy combat. Existing movement/camera/interaction/save foundation remains.
Still required in Unity Editor: actual scenes, Canvas/prefabs, original icons/art/audio/video, chapter data assets, localization/RTL package integration, scene wiring, Android build settings and device testing.


## Engineering direction

See [Quality and innovation audit](QUALITY_AND_INNOVATION_AUDIT.md) for the consolidated product direction, source audit, signature mechanic, quality gates and release acceptance criteria. That document supersedes any earlier exploration-only wording in this blueprint.
