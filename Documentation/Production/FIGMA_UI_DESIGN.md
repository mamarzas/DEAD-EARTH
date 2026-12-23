# Figma UI Design — DEAD-EARTH

Figma file: https://www.figma.com/design/9NU7t4SasImvHdw8ggzgB0

This file is the editable design source for the Chapter 01 Android title/menu, gameplay HUD and settings direction. It is not a Unity implementation.

## Screens created

| Node | Screen | Size | Purpose |
|---|---|---:|---|
| 1:2 | 01 / TITLE SCREEN — 16:9 | 1536 × 864 | Cinematic title screen, brand, campaign identity, Continue/New Operation and secondary navigation |
| 1:158 | 02 / GAMEPLAY HUD — 16:9 | 1920 × 1080 | Objective, compass, patrol awareness, health, ammo, joystick, aim/fire/reload/interact and pause |
| 1:196 | 03 / SETTINGS — CONTROLS | 1280 × 720 | Controls category, look/aim sensitivity and camera follow sliders; navigation to graphics/audio/accessibility/gameplay |

## Editable assets and components

- Node 1:3 — DEAD-EARTH broken-wave / beacon insignia.
- Node 1:8 — vector icon family: aim reticle, magazine, interaction hand, field compass, medical shield and radio waveform. The Unity `MenuGlyph` family extends this outline language with semantic navigation, evidence and system-state symbols; it remains vector-drawn in uGUI rather than a raster icon sheet.
- Button / Primary
- Button / Secondary
- HUD / Action Button
- HUD / Fire Button
- HUD / Pause

## Design tokens

Collection: DEAD-EARTH / Core Tokens

- Ink #101B22
- Panel #16242A
- Slate #29383D
- Olive #59634D
- Canvas #9A967F
- Bone #E5E0D2
- Rescue orange #D87942
- Threat #C65B4D
- Signal #78A9A4
- Base spacing 8 px
- Control radius 6 px

Typography:
- Rajdhani for headings and high-priority action labels.
- IBM Plex Sans for body and explanatory copy.
- IBM Plex Mono for telemetry, system labels and compact metadata.

## Implementation notes

- Gameplay layout is landscape-only, with safe-area clamping and a 48 dp minimum touch target; primary fire and pause should be 56–64 dp.
- HUD buttons are conceptual touch targets. Runtime pointer exclusivity, press/cancel/focus-loss handling and responsive scaling must be implemented and tested in Unity.
- Sensitivity values shown in the mock are visual defaults only; code defaults and persisted settings must be confirmed in the runtime implementation.
- The title background is an original generated environment image; it is a visual direction asset, not the finished Unity scene.
- The icon sheet is a source board. Individual icon crops/components and final export naming must be completed before Unity import.

## Runtime implementation status

The Unity runtime keeps the Figma file as the editable design reference and implements its existing title/menu, HUD and settings architecture in place. The latest field-console pass centralizes the nine approved palette tokens, extends the custom vector icon family and improves compact settings-tab behavior without changing save/settings ownership or combat input.

The Figma file was populated with editable frames, text, shapes, components and variables. A Figma Starter plan MCP tool-call limit prevented screenshot/context capture in this session, so pixel-level comparison against the live Figma frames is still pending. Do not mark the UI as visually approved until the file is opened and reviewed at presentation scale and at phone safe-area sizes.
