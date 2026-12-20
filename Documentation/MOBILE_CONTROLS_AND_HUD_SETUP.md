# Mobile controls, HUD and accessibility customization

The canonical root Unity project creates the Chapter 01 touch HUD at runtime in
`Assets/Scripts/Story/QuietLanding.cs`. The control editor is connected to that
runtime HUD and does not rely on an unverified serialized HUD prefab.

## Player-facing settings

The settings screen is split into six icon-led categories:

- **Audio:** master, music, sound effects, ambience and dialogue volume.
- **Graphics:** Performance / Balanced / Quality and a 30 / 45 / 60 FPS target.
  The menu only exposes graphics controls currently supported by the runtime.
- **Controls:** camera-look sensitivity, movement-stick size and dead zone,
  vertical-look inversion, handedness, touch press feedback and touch-HUD editing.
- **Interface:** UI scale (90–125%), global UI opacity and a high-contrast palette.
- **Accessibility:** subtitles, subtitle size, subtitle background opacity,
  optional speaker names and character portraits, reduced motion, camera shake
  and vibration.
- **Gameplay:** Story / Standard / Tactical difficulty, tutorial hints and language.

Settings are stored in the versioned local `GameSettingsService`. Schema 4 adds
interface opacity, high contrast, touch feedback and subtitle presentation
preferences while retaining the existing save migration path.

## Touch HUD editor

1. Open **Settings → Controls → Customize Touch HUD** from the in-game pause menu.
2. Drag a visible control to reposition it. Its rectangle is kept inside the
   current safe-area bounds.
3. Tap a control to select it, then use **Size − / Size +** and
   **Opacity − / Opacity +**.
4. Save the current arrangement to one of three local profile slots, or load a
   previously saved slot.
5. Choose **Reset** to restore the stock layout, or **Done** to return to play.

Stable per-control IDs are used for the movement stick, movement actions, and
contextual interface buttons. Each profile stores positions, scale and opacity.
The left-handed option still supplies the initial mirrored layout. Profile slots
are local to the device and do not require a network connection.

During editing, gameplay touch actions are suspended and action buttons cannot
accidentally trigger their normal functions. This keeps the edit gesture separate
from gameplay input.

## Subtitle and interface presentation

- Subtitle text and speaker labels are independently controlled.
- The player can set subtitle size and panel opacity.
- Optional caller portraits can be hidden.
- High-contrast mode changes the UI palette; it does not alter world materials.
- Global UI opacity affects the menu and HUD consistently.
- UI scale is clamped to a supported range and text uses best-fit sizing.

## Implementation and validation boundary

The category icons are drawn by the project's custom `MenuGlyph` vector component.
No third-party icon pack or unverified asset license was imported.

Repository static checks can verify source contracts, not actual Unity rendering.
The Unity-generated `ProjectSettings/ProjectSettings.asset` and
`Packages/packages-lock.json` prerequisites are still missing. This update has
not been run through Unity Editor, PlayMode or a physical Android device.
Before release, test multiple landscape aspect ratios, device cutouts, all three
HUD profile slots, touch cancellation, and settings persistence after relaunch.


## Vector survival HUD

The mobile gameplay HUD uses a shared vector-drawn icon family for movement, sprint, crouch, jump, aim, fire, reload, swap, interaction, healing, journal and pause. Fire and aim remain separate held controls; the visual redesign must not remove or merge them.

The health readout and fill bar are bound to the active `HealthComponent`. The fill width is updated from normalized health during gameplay. The move pad retains analog feedback, and each editable HUD action continues to receive its stable layout ID so saved profiles and left-handed mirroring remain available.

The PlayMode suite includes `SurvivalHudVectorIconsAndHealthMeterTrackLiveHealth`, which verifies icon creation and that damage reduces the displayed health fill. Run this test in Unity after import; source/static validation is not a substitute for its runtime result.
