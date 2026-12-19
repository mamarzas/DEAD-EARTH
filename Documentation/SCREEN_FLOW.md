# Screen flow & interaction map

```
Android launch
  -> Boot (settings + save check)
  -> Intro (first launch, skippable) -> Main Menu
  -> Main Menu
       -> Continue -> Loading -> Gameplay
       -> New Journey -> Prologue -> Chapter Card -> Loading -> Gameplay
       -> Chapters -> Chapter Select -> Loading -> Gameplay
       -> Settings -> Back to previous screen
       -> Credits -> Back to Main Menu
       -> Exit -> OS
Gameplay
  -> Pause -> Resume / Journal / Objectives / Settings / Title
  -> Interact -> Dialogue -> Choice/Next -> Gameplay
  -> Checkpoint -> Autosave
  -> Chapter End -> Summary -> Next Chapter or Main Menu
```

## Navigation invariants
- Exactly one top-level flow state is active.
- Pause/settings opened from gameplay preserve a return-to-gameplay path.
- Scene changes always restore timeScale to 1.
- Continue falls back to the first chapter if save data has no valid scene.
- Back closes the topmost modal before changing the underlying screen.
- Intro and credits are always skippable.
- Save on checkpoint, app pause and quit; never depend on network availability.

## UI component hierarchy (recommended)
Canvas
- SafeAreaRoot
  - BackgroundLayer (art/video)
  - Header (logo, title, back)
  - ContentPanel
  - Footer (version/build, hints)
  - ModalLayer (confirm, loading, toast)
GameplayCanvas
- SafeAreaRoot
  - ObjectivePanel
  - InteractionPrompt
  - LeftMovePad
  - RightLookPad
  - ContextButton
  - PauseButton
PauseCanvas
- Dimmer
- Panel (Resume, Journal, Objectives, Settings, Restart checkpoint, Title)

## Icon language
Use one coherent original outline family, 2 px visual stroke at 24 px baseline, rounded joins, consistent optical weight. Suggested metaphors: play triangle, bookmark/continue, folded map, open journal, backpack, sliders, speaker, globe, accessibility figure, film credits, door/exit. Always accompany unfamiliar icons with Persian labels and selected/disabled states.
