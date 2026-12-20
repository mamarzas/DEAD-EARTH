# Mobile controls and HUD customization

The canonical root Unity project creates the Chapter 01 touch HUD at runtime in
`Assets/Scripts/Story/QuietLanding.cs`. The control editor is connected to that
runtime HUD; it does not depend on manually wiring a second input service into a
serialized prefab.

## Player-facing behavior

1. Open **Settings → Controls → Customize Touch HUD** from the in-game pause menu.
2. Drag a visible control to move it. The editor keeps its rectangle inside the
   gameplay safe area.
3. Tap a control to select it, then use **Size −** or **Size +** to resize it.
4. Choose **Reset** to restore the stock layout, or **Done** to return to gameplay.
5. The position and size of each control are stored locally with PlayerPrefs.

The editor assigns stable IDs to the movement stick, sprint, crouch, jump, fire,
aim, reload, weapon swap, journal, pause, healing and contextual interact controls.
The left-handed setting still supplies the initial mirrored layout. A player's
saved positions remain personal and are not overwritten just by changing tabs.

While the editor is open, gameplay touch actions are suspended and action buttons
cannot accidentally fire, reload or trigger movement. The full-screen look surface
also stops consuming look input during layout editing.

## Settings exposed in-game

The menu is split into five icon-led categories:

- **Audio:** master, music, sound effects, ambience and dialogue volume.
- **Graphics:** Performance / Balanced / Quality, 30 / 45 / 60 FPS target and UI scale.
- **Controls:** camera look sensitivity, aim sensitivity, stick size, dead zone,
  invert vertical look, handedness and the touch HUD editor.
- **Accessibility:** subtitles, subtitle size, reduced motion, camera shake and vibration.
- **Gameplay:** Story / Standard / Tactical difficulty, tutorial hints and language.

Continuous values use sliders with live readouts. Boolean and enumerated values use
large state cards. Changes are applied immediately and saved through the existing
versioned `GameSettingsService`. Resetting all settings requires a second explicit
confirmation.

## Implementation notes

- The menu uses Unity UGUI controls already present in the project.
- Category symbols are drawn by the project's custom `MenuGlyph` vector component;
  no third-party icon pack or unverified asset license was imported.
- The HUD layout editor attaches to the same runtime controls that receive input.
  It does not create duplicate control surfaces.
- Saved positions are clamped to the safe-area bounds and size is limited to a
  usable range.

## Validation boundary

Repository source checks are not a Unity Editor compile or a device test. The
Unity-generated `ProjectSettings/ProjectSettings.asset` and
`Packages/packages-lock.json` prerequisites are still absent from the repository,
and this change has not been run through Unity Editor, PlayMode or a physical
Android device. Before release, test the editor on multiple landscape aspect
ratios, including device cutouts, and confirm simultaneous look/move/action input
after leaving edit mode.
