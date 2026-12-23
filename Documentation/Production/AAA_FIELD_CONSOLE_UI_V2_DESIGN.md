# DEAD-EARTH — AAA Field Console UI v2 Design

**Status:** implementation specification for the next UI vertical-slice pass  
**Target:** Unity 6000.7.1f1, Android-first, offline, single-player, landscape gameplay  
**Canonical project:** repository root only

## 1. Intent and narrative foundation

The interface is an in-world field console recovered by Ajax on the Red Bay quarantine island. It is not a generic military launcher and must not become a clone of another title. The player should feel they are reading an incomplete operational record while preparing to survive, investigate evidence and make consequential choices.

The interface must preserve the story's information discipline:
- Red Bay / quarantine status is a real location and operation context, not decorative lore.
- The recurring three-impact signal is presented as an unresolved clue: **THREE IMPULSES / SOURCE UNKNOWN**.
- Echo Trace is evidence with provenance and uncertainty, never a truth oracle.
- Ajax remains the authored protagonist; approved identity, art and model are immutable.
- Chapter 01 is the playable chapter. Chapters 02–05 must remain explicitly marked as previews / in development.
- The menu must not reveal the later human origin of the three-impact signal.

## 2. Evidence reviewed and reference-by-reference analysis

### Reference A — authored DEAD-EARTH title screen (Figma node 1:2, 1536 × 864)
The project design contract specifies a cinematic 16:9 title screen with brand mark, operation identity, Continue/New Operation and secondary navigation. The Unity runtime already has a cinematic key-art background, wordmark, Ajax dossier portrait, active-operation panel, local-save state and campaign progression. Preserve that composition; refine its hierarchy and state communication rather than replacing it with a generic template.

### Reference B — authored DEAD-EARTH gameplay HUD (Figma node 1:158, 1920 × 1080)
The HUD design contract defines objective, compass, patrol awareness, health/ammo, joystick, aim/fire/reload/interact and pause. The existing project already has a vector HUD graphic family and independent touch-pointer handling. Keep HUD responsibilities in the existing runtime owners; menu work must not change combat input or make the UI own gameplay state.

### Reference C — authored DEAD-EARTH settings screen (Figma node 1:196, 1280 × 720)
The settings design defines a Controls category with horizontal/vertical look sensitivity, aim multiplier and camera-follow controls, plus navigation to graphics/audio/accessibility/gameplay. The current Unity implementation has six functional tabs (Audio, Graphics, Controls, Interface, Accessibility, Gameplay), live sliders/toggles and versioned local persistence. Retain the existing settings service and six categories; improve presentation, icon semantics and compact-width behavior. Do not expose graphics features that are not actually implemented by the settings service.

### Reference D — authored vector icon family (Figma node 1:8)
The documented icon family includes aim reticle, magazine, interaction hand, field compass, medical shield and radio waveform. The design system calls for a consistent 24 px grid, nominal 2 px stroke at 24 px, rounded joins and optical correction at small sizes. Unity already has a custom vector-drawn MenuGlyph and FieldHudGraphic family. Extend the existing family with missing semantic glyphs; do not introduce emoji, mixed icon packs, raster icon dependencies or an additional UI framework.

### Reference E — existing Unity implementation
The canonical root project already contains:
- `Assets/Scripts/UI/TitleConsole.cs`: title, campaign dossier, personnel files, armory and Echo Archive routing.
- `Assets/Scripts/UI/FieldUI.cs`: safe-area canvas, language-aware labels, settings tabs/cards/sliders and HUD construction.
- `Assets/Scripts/UI/MenuGlyph.cs`: vector-drawn menu icon family.
- `Assets/Scripts/UI/MenuAtmosphere.cs`: bounded low-opacity grid, registration marks and three-impulse motif.
- `Assets/Scripts/Settings/GameSettingsService.cs`: versioned local persistence and live settings application.
- `Assets/Resources/Art/Campaign/`, `Dossiers/`, `Environments/`: approved project art references.

The exact external game-reference screenshots previously discussed are not attached or recoverable in the current conversation history. Therefore no pixel-level claims are made about those missing screenshots. The implementation uses the repository's recorded visual contract and existing editable design specification. The Figma MCP screenshot/context call was blocked by the Starter-plan call limit; this is a tooling limitation, not evidence that the Figma file is visually approved.

## 3. Approaches considered

1. **Full UI rewrite:** replace TitleConsole/FieldUI and re-author all screens. Rejected: high regression risk to save flow, safe-area behavior, language shaping, campaign state and mobile input.
2. **Figma-only redesign:** change the design file without implementing runtime behavior. Rejected: does not deliver the requested in-game result.
3. **Hybrid in-place vertical slice (chosen):** preserve the existing owners and layout, centralize visual tokens, extend the custom vector glyph set, refine title navigation and settings hierarchy, add focused regression tests and update production documentation. This best protects existing gameplay contracts while making a visible quality improvement.

## 4. Visual identity and exact design tokens

Use the existing project palette without drift:

| Token | Hex | Role |
|---|---|---|
| Ink | `#101B22` | deep field-console background |
| Panel | `#16242A` | primary information panel |
| Slate | `#29383D` | secondary surfaces / dividers |
| Olive | `#59634D` | environmental / tactical notes |
| Canvas | `#9A967F` | muted field-document tone |
| Bone | `#E5E0D2` | primary text / icon foreground |
| Rescue orange | `#D87942` | primary action / three-impact emphasis |
| Threat | `#C65B4D` | quarantine / danger state |
| Signal | `#78A9A4` | telemetry / secondary indicators |

Typography: Rajdhani for headings/actions, IBM Plex Sans for explanatory text, IBM Plex Mono for telemetry where available. Preserve existing language-aware font loading and Persian shaping. Do not introduce font downloads or dependencies.

Layout: 8 px base spacing; 6 px control radius; safe-area root; landscape-first; minimum 48 dp action target and 56–64 dp for primary fire/pause. Text must remain legible; diegetic detail must never shrink essential labels.

## 5. Screen-by-screen requirements

### 5.1 Title / Home
- Retain the existing Red Bay cinematic key art, DEAD-EARTH wordmark, Ajax dossier art, operation panel, progress and offline-save status.
- Establish hierarchy: game identity → operation/quarantine status → primary Continue/Deploy action → navigation → operation intelligence.
- Use semantically correct vector icons for Campaign Dossier, Armory, Personnel Files, Echo Archive, Settings, Credits and Exit.
- Preserve the locked/newer-save warning and the rule that a newer save cannot be overwritten silently.
- Keep the three-impulse mark restrained and narrative-specific.
- Use selected/pressed/disabled states that communicate more than color alone.

### 5.2 Campaign Dossier
- Retain five chapter files and fifteen authored mission entries.
- Chapter 01 must be the only card labelled PLAYABLE.
- Chapters 02–05 must remain labelled IN DEVELOPMENT / ART PREVIEW ONLY.
- Use a dossier / evidence visual language; do not make unavailable chapters look launch-ready.

### 5.3 Personnel / Armory / Echo Archive
- Personnel cards remain records, not a generic hero gallery.
- Armory remains campaign-gated and bound to actual weapon progression.
- Echo Archive only reveals traces that the save system says have been discovered.
- Use the existing art and data owners; no duplicate progression or evidence state.

### 5.4 Settings
Keep six existing categories and the existing `GameSettingsService` as the sole settings authority:
- **Audio:** Master, Music, SFX, Ambience, Dialogue.
- **Graphics:** Performance/Balanced/Quality and 30/45/60 FPS only; do not add unsupported render toggles.
- **Controls:** look sensitivity, joystick size/dead zone, invert Y, left-handed layout, touch feedback, existing HUD layout editor entry.
- **Interface:** UI scale, UI opacity, high contrast.
- **Accessibility:** subtitles, subtitle size, reduced motion, camera shake, vibration, speaker names, caller portraits, subtitle panel opacity.
- **Gameplay:** difficulty, tutorial hints, language.

Requirements:
- Every setting must continue to apply immediately and persist locally through the current versioned service.
- Tabs must retain clear selected state and readable labels on 1280×720 and compact landscape safe areas.
- Cards must have consistent icon placement, label/value hierarchy, clear control affordance and visible disabled/selected state.
- Reset remains a deliberate two-step confirmation.
- Keep the local-save / immediate-apply status line.
- Do not silently add settings fields, change defaults, alter schema versions or change save identifiers.

### 5.5 HUD boundary
This pass may align shared icon semantics and visual tokens only. It must not change pointer ownership, touch action behavior, combat logic, health/ammo ownership, objective state, pause timing or gameplay input.

## 6. Iconography contract

Extend the existing custom vector glyph family, reusing current glyphs where semantically correct. Required semantic coverage for this pass:
- Navigation: Target/Deploy, Campaign, Armory/Rifle, Personnel, Archive, Settings, Credits/Dossier, Exit, Lock, Back.
- Field evidence: Signal, Waveform/Archive, Evidence, Compass, Objective, Radio.
- Survival: Medical, Ammo/Magazine, Weapon, Interact.
- System state: Confirm, Warning, Save, Resume.

Drawing rules:
- One coherent outline family; nominal 2 px stroke on a 24 px logical grid, scaled optically for 16/20/32 px display.
- Rounded visual rhythm, consistent stroke weight, no filled emoji-like symbols.
- Primary selected glyph uses Bone or Rescue orange with a supporting state edge; disabled glyph remains legible.
- All interactive icon controls retain an adjacent text label or accessible label; icon-only controls are not permitted for critical actions.
- Do not add a second icon library or runtime image atlas for menu glyphs.

## 7. Motion, sound and interaction

- UI response: 100–140 ms; standard transitions: 180–260 ms; major screen transitions: 280–420 ms.
- Press state: restrained 0.96 scale / edge-opacity change / quiet tactile tick; no elastic arcade bounce.
- Respect reduced-motion settings.
- Keep existing menu ambience and audio bus. Do not add a network dependency.
- Modal/reset/exit confirmation must own input priority; menu buttons must not leak input into gameplay.
- Safe-area resize must redraw without duplicating event listeners or leaving stale UI nodes.

## 8. Performance, accessibility and compatibility

- No new third-party dependencies, shaders, remote fonts, network calls or runtime-generated textures.
- Keep the atmosphere layer bounded and low-overdraw.
- Avoid per-frame string allocations and per-frame UI rebuilds.
- Preserve offline behavior, Persian text shaping, current save schema, mission IDs, weapon progression, Ajax identity, asset GUIDs and scene wiring.
- Use icon + label + shape + state; color is never the only signal.
- Test layout assumptions for 16:9, narrow landscape and ultrawide safe areas; note that physical-device visual QA still requires Unity Editor/device access.

## 9. Acceptance criteria

1. Main menu and settings use one consistent DEAD-EARTH token set.
2. Each home navigation destination has a semantically correct custom vector icon and readable label.
3. Settings retains all six tabs and all currently implemented settings behaviors.
4. Compact landscape widths do not clip tab labels or overlap settings cards/footer.
5. Chapter availability, save protection, campaign progression, weapon unlocks and Echo Trace discovery remain unchanged.
6. No new external dependencies or network requirement.
7. Regression tests cover the visual token contract and icon semantic inventory.
8. Static repository validation passes.
9. Unity compilation, EditMode/PlayMode, Android build, visual screenshot QA and physical-device behavior are reported as unverified unless actually run.

## 10. Production execution prompt — start to finish

### START OF IMPLEMENTATION PROMPT

You are implementing a premium-quality interface pass for the existing DEAD-EARTH Unity game. Treat this as a production task for an Android-first, offline, single-player third-person survival thriller. Work only in the canonical Unity project at the repository root. Read the narrative and project contract before touching source. The UI is Ajax's recovered Red Bay field console, not a generic shooter lobby.

First, preserve the current working architecture. Do not replace TitleConsole, FieldUI, GameSettingsService, CampaignDirector, save services, or mobile pointer ownership with duplicate managers. Preserve every stable GUID, scene reference, mission/objective/evidence ID, save field, settings default, campaign unlock and Ajax asset. Do not touch the nested historical project copies.

Second, centralize the exact palette from this specification. Use Ink #101B22, Panel #16242A, Slate #29383D, Olive #59634D, Canvas #9A967F, Bone #E5E0D2, Rescue orange #D87942, Threat #C65B4D and Signal #78A9A4. Preserve Rajdhani / IBM Plex Sans / IBM Plex Mono where already installed, preserve Persian shaping, use 8 px spacing and 6 px control radius, and keep the safe-area root authoritative.

Third, extend the existing MenuGlyph vector drawing system. Use one coherent outline language on a 24 px logical grid with approximately 2 px nominal stroke. Add only the semantic glyphs missing from the existing family: campaign, personnel, archive/waveform, evidence, compass, radio, medical, ammo/magazine, objective, interact, confirm, warning, save, resume and back. Keep the existing glyphs when they already express the correct meaning. No emoji, mixed libraries, downloaded icon packs or raster replacements. Every critical action must keep a text/accessibility label.

Fourth, refine the title screen without destroying its existing composition. Keep the cinematic Red Bay art, wordmark, Ajax portrait, operation status, local-save state and progress. Establish a clear hierarchy and give each navigation row its correct icon: campaign dossier, armory, personnel files, Echo Archive, settings, credits and exit. Maintain the unresolved three-impulse signal motif and the story's information limits. Keep newer-save protection and chapter availability truthful.

Fifth, refine the six settings tabs in place. Audio controls remain Master/Music/SFX/Ambience/Dialogue. Graphics remains Performance/Balanced/Quality and 30/45/60 FPS. Controls remains sensitivity, joystick scale/dead zone, invert Y, left-handed layout, touch feedback and the existing HUD layout editor. Interface remains scale, opacity and high contrast. Accessibility remains subtitles, size, reduced motion, camera shake, vibration, speaker labels, caller portraits and subtitle backing opacity. Gameplay remains difficulty, tutorial hints and language. Do not invent unsupported settings. Preserve immediate apply, versioned local persistence, defaults, reset confirmation and language handling. Make the layout legible at the authored 1280×720 reference size and compact landscape safe areas.

Sixth, maintain the premium restraint: no tiny fake telemetry, no decorative clutter, no huge always-on minimap, no excessive glow, no full-screen red flash, no fake loading percentages, no store/login/ads/social prompts. Use subtle grid/registration marks, quiet signal emphasis, consistent spacing, clear focus/pressed/disabled states and restrained transitions. Respect reduced motion and accessibility contrast.

Seventh, work test-first for any new behavior. Add focused regression tests before production code, observe the expected failure, implement the smallest change, and rerun the tests. Keep all existing tests intact. Do not weaken tests or change assertions to make a run green. Update documentation so implemented, partially integrated, design-only and verified states remain distinct.

Eighth, inspect the final diff for unrelated files, duplicated systems, GUID churn, save/schema changes, input regressions, UI overlap, unsupported controls and narrative spoilers. Run all available repository validation. If Unity licensing/editor/device tooling is unavailable, state that compilation, EditMode/PlayMode, Android packaging, screenshots and physical-device QA were not executed. Never call the interface AAA-finished merely because the source code changed.

### END OF IMPLEMENTATION PROMPT

## 11. Known verification boundary

The current repository's own audit states that Unity Editor import/compilation, EditMode/PlayMode execution, Android IL2CPP packaging, physical-device behavior, visual QA and performance profiling are not verified in the current environment. This implementation must preserve that honesty. A premium direction is a target, not a claim of completed AAA production quality.
