# DEAD-EARTH — Mobile UX, App Flow & Combat HUD Specification

Status: implementation contract for Chapter 01  
Platform: Android portrait? **Landscape only** for gameplay; menu may adapt to device aspect ratio.  
Design intent: premium tactile field interface, fast comprehension, minimal obstruction, accessible touch targets.

## 1. Product principles

- The game is offline and single-player. No login, account wall, cloud save requirement, store funnel or network dependency may block first launch.
- The player should reach a clear title screen after a short, skippable studio/logo sequence.
- Gameplay uses landscape orientation and a stable third-person camera. Menus must respect cutouts, rounded corners and safe areas.
- UI communicates through icon + label + shape + state; color is never the only signal.
- Avoid tiny military-style text. Diegetic styling is decoration, not a reason to reduce legibility.
- All controls are remappable/repositionable where meaningful, and every setting persists locally.
- Every touch action has visible pressed, disabled, cooldown, unavailable and accessibility states.

## 2. First-launch and cold-start sequence

1. **Android launch / splash:** OS launch screen only; do not hold a long unskippable movie.
2. **Studio mark:** DEAD-EARTH wordmark, short sound cue, 0.8–1.2 s maximum; tap skips.
3. **Boot validation:** load local profile, graphics/audio/control settings, save schema version, content manifest and last checkpoint. Do not silently overwrite a corrupt save.
4. **Continue gate:** if a valid save exists, show Continue as primary; otherwise show New Game.
5. **Title screen:** cinematic coast/forest background with subtle motion, restrained particles and low-cost ambience.
6. **Main menu:** Continue / New Game / Chapters (locked or unavailable states) / Settings / Accessibility / Credits / Exit.
7. **New Game confirmation:** concise warning that starting a new campaign creates a new local slot; do not erase existing save without a second explicit confirmation.
8. **Chapter briefing:** 2–3 short lines, optional briefing audio, Skip button, then Loading.
9. **Loading screen:** chapter art, one contextual survival tip, progress only if real measurable progress exists; no fake percentage. Allow cancellation only before gameplay state begins.
10. **Boot into Chapter 01:** fade from black, establish audio/ambience, restore checkpoint if Continue, then unlock gameplay input.
11. **Pause/resume:** pause overlay owns focus and blocks gameplay input; resume returns to the exact prior state.
12. **App interruption:** Android focus loss/background/pause releases all held controls and saves safe state; resume never fires a held weapon or leaves aim stuck.

## 3. Main menu visual system

- Background: wide cinematic coastal wreck at storm dusk; subtle parallax limited to 2–3 layers.
- Logo: custom wordmark, bone-white, small rescue-orange slash/marker. No generic skull/crosshair cliché.
- Primary CTA: Continue / Start Chapter; high-contrast large button, clear focus/pressed state.
- Secondary navigation: Settings, Accessibility, Credits.
- Build/version and local-save indicator in quiet lower corner.
- No ads, online store, login prompt or fake social indicators.
- Motion: 180–260 ms transitions, ease-out; respect Android reduce-motion setting.
- Audio: wind, distant surf, restrained low-frequency pulse; menu transitions have quiet tactile clicks.

## 4. In-game HUD layout

**Screen zones**
- Top-left: compact objective / current Echo Trace state. Max 2 lines; collapses after a short delay.
- Top-center: minimal compass / direction tick; no always-on oversized minimap in this slice.
- Top-right: pause button with a large touch target and safe-area padding.
- Bottom-left: movement joystick, dynamic radius, dead zone adjustable.
- Bottom-right: aim, fire, reload and interact action cluster. Fire is the largest action; reload is visually distinct and never overlaps aim.
- Lower center: health and stamina/effort indicators with short labels/icons. Health is always visible; stamina appears only when relevant.
- Contextual interaction prompt: appears near the interact target and mirrors an accessible button label.
- Hit feedback: directional edge cue + short audio + brief controlled camera impulse; avoid full-screen red flash.

**HUD behavior**
- Dynamic joystick: starts on touch-down within its zone; one pointer ID owns the analog stick until release/cancel. It cannot steal aim, fire or jump pointers.
- Multi-touch actions: movement, look, aim, fire, jump and sprint keep independent pointer ownership. Releasing one finger must never release a different action; action buttons also reference-count multiple fingers on the same control.
- Aim: hold to enter precision aim; camera sensitivity and FOV change smoothly; release returns to shoulder follow.
- Fire: supports tap and hold only if weapon cadence allows; its held state is independent of aim and jump. Automatic fire continues while another finger jumps, and stops only when the fire pointer is released/cancelled or input is intentionally suspended.
- Reload: disabled while reloading, empty magazine state explicit, reload cancel rules consistent.
- Interact: contextual, only enabled in range and when the player is not in an incompatible action.
- Kill confirmation: small non-blocking hit/kill marker with optional audio; no intrusive arcade kill-feed for single-player.
- Health: low-health state adds pulse and audio cue but does not flash continuously.
- Echo Trace: evidence pulse, waveform motif and a progress ring; never uses a generic GPS radar visual.

## 5. Modern settings information architecture

Settings are a tabbed, searchable-feeling but simple panel; no deep nesting.

### Controls
- Look sensitivity horizontal and vertical: 0–100 normalized, default 50.
- Aim sensitivity multiplier: 0.35–1.0, default 0.65.
- Invert vertical look: off by default.
- Aim mode: Hold (default) / Toggle.
- Fire mode: Hold / Tap (only if supported by weapon behavior).
- Left/right-handed layout: Right-handed default; mirror action cluster without mirroring labels.
- Joystick: Fixed / Dynamic; size 80–120%; dead zone 5–25%.
- Button layout editor: drag, resize within safe bounds, reset to default.
- Camera follow sensitivity and camera shake: separate controls.
- Restore defaults requires confirmation.

### Graphics
- Quality presets: Performance / Balanced / Quality.
- Resolution scale: Auto by default; manual only if supported and clearly explained.
- Frame-rate target: 30 / 45 / 60 where device supports it; default Auto.
- Shadows: Off / Low / Medium; default device-aware.
- Effects: Low / Medium / High.
- Motion blur: Off by default on mobile.
- Depth of field: Off in gameplay; limited to menu/cinematic only.
- Anti-aliasing and render scale follow URP asset/device capabilities; do not expose unsupported toggles.
- Display estimated VRAM or technical jargon nowhere in the player-facing UI.

### Audio
- Master, Music, SFX, Ambience, Dialogue sliders.
- Output mute and subtitle options.
- Dynamic range: Night / Standard / Wide, if implemented.
- Test sound preview; changes apply immediately and persist.

### Accessibility
- Subtitle on/off, size Small/Medium/Large, speaker label on/off, background opacity.
- UI scale 90–125%.
- Color assist presets; all critical states remain icon/shape/text-coded.
- Camera shake intensity 0–100.
- Reduced motion toggle.
- Hold/toggle alternatives for aim and interaction where supported.
- Text language selection only for installed/localized languages.

### Gameplay
- Tutorial hints on/off after initial tutorial.
- Auto-pickup for low-risk ammo/supplies: off by default unless designed and tested.
- Difficulty: Story / Standard / Tactical; Standard default. Difficulty never changes narrative choice or removes stealth path.
- Vibration on/off.
- Confirm restart checkpoint and abandon mission actions.

## 6. Iconography system

Create a custom consistent SVG icon family. 24 px grid, 2 px nominal stroke at 24 px, rounded joins, optical corrections at 16/20 px. Icons must survive 48 dp touch presentation.

Required icons:
- Continue, New Game, Chapter, Settings, Accessibility, Credits, Exit
- Pause, Resume, Restart Checkpoint, Objective, Compass
- Move, Look, Aim, Fire, Reload, Interact, Crouch/Stealth
- Health, Stamina, Ammo, Magazine, Weapon, Pickup
- Enemy awareness: unaware, suspicious, alerted, searching
- Echo Trace: signal, waveform, replay, cancel, evidence
- Trust choice: ally, neutral, hostile / support gained or lost
- Audio: master, music, SFX, ambience, dialogue, subtitles
- Graphics: performance, balanced, quality, frame rate
- Confirm, Back, Close, Reset, Warning, Locked, Save, Error

Do not use emoji or mixed icon libraries in production. Keep one authored visual language and document semantic meaning.

## 7. Motion and feedback tokens

- Fast UI response: 100–140 ms.
- Standard transition: 180–260 ms.
- Major screen transition: 280–420 ms.
- Press state: scale to 0.96, opacity/edge shift, tactile tick; no springy cartoon bounce.
- Focus/selected: 2 px accent edge + clear label/state.
- Disabled: readable contrast, no misleading glow.
- Loading: animated segmented indicator, real progress if available.
- Damage: brief directional cue, controlled camera impulse, no strobing.
- Kill confirmation: one compact confirmation, no blocking panel.
- Pause: time scale freezes simulation, but UI animation/audio remain responsive.

## 8. Accessibility and touch targets

- Minimum action target: 48 dp; primary fire and pause target 56–64 dp.
- Minimum spacing between independent action targets: 8 dp.
- Use Android safe area in every orientation and aspect ratio.
- Support display cutouts, 16:9 through ultra-wide landscape, tablets and 3-button/gesture nav bars.
- Keep HUD positions normalized but clamp inside safe-area bounds.
- Never require two simultaneous touches on overlapping hit regions.
- Pointer capture/release tested on touch cancel, pointer up, focus loss, app pause, modal open and scene transition.
- Text contrast target WCAG AA where applicable; subtitles use opaque/adjustable backing.
- Haptics optional and never the sole signal.

## 9. Screen inventory and acceptance

| Screen | Required states | Acceptance |
|---|---|---|
| Splash / boot | loading, failed, recovery | no long stall; errors actionable |
| Title | Continue, New Game, no-save | correct primary CTA |
| Main menu | default, focus, disabled | all routes work offline |
| Briefing | play, skip, loading | skippable and subtitle-ready |
| Loading | progress, tip, failure | no fake progress |
| Gameplay HUD | normal, low health, aiming, reload, interact, Echo Trace | no overlaps on target devices |
| Pause | paused, settings, resume, restart | simulation frozen; input released |
| Settings | controls, graphics, audio, accessibility, gameplay | every setting persists and applies |
| Trust choice | both options, confirm, result | no timer; clear consequence framing |
| Death / checkpoint | retry, reload, return menu | deterministic restore |
| Credits / exit | scroll, confirm exit | no accidental exit |

## 10. UI implementation contract

- One UI state owner per screen; modal stack controls input priority.
- Gameplay HUD observes game state; it does not own health, ammo, objective or save data.
- Use safe-area root and normalized anchors; avoid hard-coded pixel offsets.
- Use a single icon font/vector pipeline and shared design tokens.
- Persist settings in a versioned local settings object; clamp and migrate values.
- No setting may create a runtime dependency on internet or remote config.
- Use pooled/transient UI for hit markers and pickup notices; avoid per-frame string allocations.
- Test at 720p-equivalent, 1080p-equivalent and narrow/wide device aspect ratios.
- Verify with Unity Device Simulator and at least one physical Android device; simulator is not a substitute for touch/thermal testing.

## 11. Visual references to study (do not copy)

- The Last of Us Part II: grounded survival UI restraint, diegetic context and readable interaction cues.
- Call of Duty: Mobile: touch ergonomics, configurable control layout and rapid aim/fire feedback.
- PUBG Mobile: sensitivity, layout editor and per-device graphics settings; do not import clutter-heavy lobby/store patterns.
- Modern console accessibility menus: persistent subtitle controls, UI scale, reduced motion and clear state communication.

The target is not a clone of any one game. Borrow proven interaction patterns and create a distinct DEAD-EARTH identity.
