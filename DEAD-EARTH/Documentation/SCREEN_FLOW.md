# Screen flow & interaction map

```
Android launch
  -> Boot (settings + save check)
  -> Intro (first launch, skippable) -> Main Menu
  -> Main Menu
       -> Continue -> Loading -> Mission
       -> New Operation -> Cinematic Insertion -> Mission
       -> Chapters -> Chapter Select -> Loading -> Mission
       -> Settings -> Back to previous screen
       -> Echo Archive -> Evidence / replay reconstructed traces
       -> Credits -> Back to Main Menu
       -> Exit -> OS
Mission
  -> Gameplay HUD (health / weapon / ammo / objective / pause)
  -> Aim mode -> Fire / Reload -> Gameplay
  -> Interact -> Dialogue -> Choice / Next -> Gameplay
  -> Echo Trace -> Detect / Tune / Reconstruct -> Archive -> Gameplay
  -> Pause -> Resume / Journal / Objectives / Settings / Restart Checkpoint / Title
  -> Checkpoint -> Autosave
  -> Mission End -> Debrief / Squad & evidence summary -> Next Mission or Main Menu
```

## Navigation invariants
- Exactly one top-level flow state is active.
- Pause, scanner and dialogue own input while active; no world firing or movement leaks through.
- Scene changes always restore timeScale to 1.
- Continue falls back safely when save data has no valid checkpoint.
- Back closes the topmost modal before changing the underlying screen.
- Intro and credits are skippable; cinematics are skippable on replay.
- Save on checkpoint, app pause and quit; never depend on network availability.

## Gameplay HUD hierarchy
- Persistent: health, weapon/ammo, objective and pause.
- Contextual: reload/interact prompts, damage feedback and optional threat cue.
- Modal: Echo Trace, dialogue choice, inventory and mission summary.
- Keep critical controls separated from subtitles and safe-area cutouts.

## Touch layout
Canvas
- SafeAreaRoot
  - GameplayHUD
    - HealthPanel
    - WeaponAmmoPanel
    - ObjectivePanel
    - PauseButton
    - LeftMoveZone
    - RightLookZone
    - AimButton
    - FireButton
    - ReloadButton
    - InteractButton
    - EchoTraceButton
- ModalLayer
  - EchoTraceScanner
  - DialogueChoice
  - PausePanel
  - MissionSummary

All touch controls need distinct hit regions, pressed/disabled feedback, sensitivity and left-handed layout support. Avoid icon-only unfamiliar controls; pair with Persian labels during onboarding.

## Icon language
Use one coherent original outline family, consistent optical weight and clear selected/disabled states. Never rely on color alone for weapon, health, threat or objective state.
