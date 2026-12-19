# DEAD-EARTH — Vertical Slice Execution & Quality Plan

This is a dependency-ordered production plan. A mockup or document is not a playable feature.

## 0. Repository/project integrity (P0)
- Current Git tree is partial: no Packages/manifest.json, ProjectSettings/ProjectVersion.txt, authored scenes/prefabs, test assemblies or build workflow.
- Obtain full Unity project; pin Editor/package versions; add Unity .gitattributes/.gitignore.
- Add CI for whitespace, JSON/asmdef validation and static checks. Unity build requires a licensed Editor runner.
- Audit merged combat scripts and all serialized references before quarantine/removal.
- Keep feature branches and draft PRs until source review, Unity compile, EditMode/PlayMode tests, Android build and device checks pass.

## 1. Core runtime contracts (P0)
- App flow: one persistent owner; guard duplicate scene loads; recover load failure; restore timeScale on every exit path.
- Input: one action source; release pointer ownership on disable/cancel/focus loss; joystick/look zones never steal one another's touches.
- Interaction: deterministic nearest valid target; clear prompt when target disappears or UI closes.
- Save: versioned DTO, validated IDs, temp write + flush + atomic replace; preserve known-good backup until new primary verifies.
- Inventory categories: evidence, provisions, tools, batteries; no ammo/weapon slots. Capacity additions are atomic.
- Journal/quests: idempotent evidence insertion and deterministic objective completion.

## 2. Echo Trace (P0 signature)
- Explicit state machine: Idle/Detecting/Tuning/Stabilized/Reconstructed/Archived.
- Scanner owns touch input while active; world movement/look cannot leak through.
- Authored deterministic signal bands and tolerance windows; assist options for accessibility.
- Persist trace + evidence + objective progress atomically; duplicate completion is a no-op.
- Playback has transcript/subtitles and visual rhythm equivalent.
- Test cancellation, pause, scene exit, repeated completion, corrupt save and replay at every state.

## 3. Chapter 01 greybox (P0)
- One compact coastal route, 3 landmarks, 2 optional discovery pockets, shelter, relay room, flooded junction.
- Navigation uses light, cable, silhouette, sound and framing; minimap is optional, not required.
- Puzzle causal chain: find fuse → inspect cable route → reroute power → relay indicator changes.
- Survivor offers 2–3 untimed choices; each persists a named variable and changes a later line.
- Two viable routes to chapter exit; both complete, optional discoveries differ.

## 4. UI/UX/accessibility (P0)
Screens: main menu, chapter card, exploration HUD, contextual interaction, Echo Trace scanner, dialogue choice, journal/evidence board, pause/settings, chapter summary.
Remove combat UI: health bar, ammo, weapon name, aim/fire buttons, enemy threat marker, reticle.
Keep persistent HUD to pause + contextual objective/compass only when useful; scanner controls appear only during Echo Trace.
Touch targets >=48dp; safe areas/notches; left-handed layout; sensitivity; scalable text; subtitle backgrounds; reduced shake/motion.
Persian shaping/RTL must be tested with punctuation, mixed Latin, numbers and long dialogue; right alignment alone is not RTL.

## 5. Art, animation and sound (P1)
Greybox before detailed art. One scale/collision budget. Hero locomotion: idle, walk, jog, stop, turn-in-place, inspect, interact, carry/use tool, stumble.
Environment kit: basalt, wet ground, pine, shelter, relay mast, cable/fuse props, fog cards and low-cost rain.
Audio cues guide navigation but always have visual/subtitle equivalents.
Track asset source/license/format/texture size/LOD/collision. Generated media is a concept until inspected, optimized, rights checked and approved.

## 6. Test/performance (P0/P1)
EditMode: save serialization/migration, inventory capacity, objective idempotency, trace transitions, localization key validation.
PlayMode: boot/menu/new game/continue/pause/background/resume/force-close, target loss, scanner cancel/retry, route branches, checkpoint recovery.
Android: install/launch, safe area, 30-minute soak, thermal/frame-time/memory/audio focus.
30fps sustained is a target until measured; track steady-state GC, bounded particles and no synchronous asset loads in active play.
Every run records device, OS, Unity version, build hash, preset, ambient temperature and duration.

Dependency gates: complete Unity project → core contracts → greybox → Echo Trace + journal → survivor branch → art/audio → localization/accessibility → tests/build/device QA.