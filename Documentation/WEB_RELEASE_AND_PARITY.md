# DEAD-EARTH — Web Release and Runtime Parity Plan

**Target:** Unity 6000.7.1f1 WebGL / WebAssembly  
**Source of truth:** repository-root Unity project  
**Implementation branch:** feature/webgl-runtime-parity  
**Intent:** package the actual game for browsers without duplicating gameplay in JavaScript or reviving the retired FieldPlayer exporter mirror.

## 1. Porting strategy

The web version is a platform build of the canonical Unity game, not a new Three.js prototype. This is the safe way to keep the same gameplay contracts and approved content:

- all active Unity scenes and their stable GUIDs;
- campaign director, 15 mission IDs, objective definitions and existing choice/ending gates;
- Ajax, enemy actors, model payloads, weapons and existing runtime resolution;
- movement, camera, combat, hit zones, tactical enemy AI and squad coordination;
- inventory, loot, survival, checkpoints, Echo Trace, evidence, world-memory and world-consequence records;
- Red Bay weather/environment presentation and authored world-sector streaming;
- in-game menu, field console, HUD, settings, subtitles, dialogue and audio manifest routing;
- existing save schema and migration logic.

The browser shell is presentation/loading infrastructure only. It must not become a second source of campaign truth, inventory state or settings.

## 2. Source-to-web mapping

| Existing game domain | Browser implementation | Parity boundary |
|---|---|---|
| Main menu and campaign flow | Same Unity scenes/runtime | Browser launcher is only an outer bootstrap page. |
| 15 authored missions | Same enabled Unity Build Settings scene list | The build includes all configured missions; only Chapter 01 missions 01-01 to 01-03 currently connect to the playable campaign path. |
| Ajax and enemy models | Existing canonical Resources/Models payloads and prefab dependencies | No web-only replacement character or lossy exporter mirror is introduced. |
| Player movement/camera/combat | Same C# runtime and controller/camera scripts | Desktop browser input is explicitly enabled; WebGL mouse/keyboard behavior still needs browser verification. |
| Mobile controls | Existing multi-touch HUD plus raw touch fallback | WebGL touch detection uses Input.touchSupported; test simultaneous move/look/fire on physical mobile browsers. |
| Enemy perception and tactics | Same deterministic perception, memory and squad logic | Browser CPU/frame-time costs are not measured yet; no AI behavior is silently simplified in source. |
| Campaign, inventory, evidence and consequences | Same CampaignDirector, InventoryService, AdventureSaveSystem and world-memory owners | Same schema and stable identifiers. |
| World, terrain, weather and streaming | Existing Unity scene, builder output, URP effects and sector streamer | Editor-generated Terrain/NavMesh/prefabs must be built and reviewed before Web export. |
| Audio, VO and music | Existing OGG assets and audio manifest | Browser audio starts after a user gesture; waveform/content QA is unchanged and still required. |
| Settings and accessibility | Same GameSettingsService and field-console UI | Graphics tiers must be profiled in actual browser builds; browser/device caps may differ. |

## 3. Browser-specific implementation added

### A. Full-scene WebGL build entry point

The existing FieldBuild Editor utility now exposes DEAD-EARTH > Build Web release (WebGL). It reuses GetValidatedBuildScenes(), which checks the main menu and every mission's canonical scene mapping before building. It does not overwrite Build Settings or call the Android setup routine. The operator must select WebGL in File > Build Profiles and wait for platform import/compilation before starting the menu build; the command refuses a mismatched active target instead of attempting a platform switch during a running Editor callback.

The build configuration sets:

- project-owned DeadEarth WebGL HTML template;
- Brotli compression with decompression fallback disabled;
- hashed build resource names and Unity data caching;
- external build debug symbols disabled for the release player;
- managed/browser threading disabled;
- a 2,048 MB maximum WebAssembly heap setting;
- high-performance GPU preference as a browser hint, not a guarantee.

The output is Web/Build/, intentionally ignored by Git.

### B. Desktop and touch input

MobileInputService now reads the existing desktop keyboard/mouse actions on WebGL builds and checks Input.touchSupported for raw touch fallback and simultaneous touch setup. Browser keyboard capture is scoped to the Unity canvas so the outer page remains usable.

Browser testing must still confirm click/focus, non-English keyboard layouts, gamepad mappings and full-screen behavior. Unity's Web platform does not provide physical-to-active keyboard layout mapping for all non-English layouts; the default control contract uses the standard WASD layout.

### C. Browser-safe durable save path

Unity Web runs without standard managed C# worker threads. The native save writer therefore remains unchanged on desktop/Android, while the WebGL compile path writes the same validated snapshot synchronously and preserves the existing temp/backup/rollback policy.

The Web template sets Unity 6000.7's autoSyncPersistentDataPath option. Unity automatically synchronizes writes under Application.persistentDataPath to the browser's IndexedDB file system. The outer launcher also requests persistent browser storage when the browser supports that capability.

This keeps AdventureSaveSystem and GameSettingsService as the only data owners. The browser does not create a second save format or a cloud dependency.

### D. Browser launch and hosting

The custom DeadEarth WebGL template provides:

- user-gesture launch so browser audio can initialize;
- Unity loader/progress/error states;
- fullscreen control and canvas focus;
- WebGL 2 capability check;
- offline/online status display;
- desktop control reminder and touch-input detection;
- a minimal dark Red Bay field-console identity without external CDN dependencies.

Vercel hosting rules supply Brotli Content-Encoding, WebAssembly MIME type and immutable caching for hashed build resources. The included Python preview server serves the same required headers locally.

## 4. Existing project content is carried over, not falsely marked complete

WebGL exports the current repository state. It does not fill the project's documented production gaps.

- The campaign catalog has five chapters and fifteen authored missions, while the playable campaign path currently covers Chapter 01 missions 01-01, 01-02 and 01-03.
- Later mission scenes/layouts are addressable greybox/blockout routes, not fifteen finished bespoke art environments.
- The 34 enemy archetype profiles are not 34 integrated, animated, device-approved character models. The current three-mission Chapter 01 enemy-presence data resolves through two runtime model families: Sentry and Warden.
- Red Bay's 1,024 m × 1,024 m Terrain and world assets are generated by Editor tooling. A source generator is not the same as a generated, saved and visually approved world scene.
- Cinematic manifests, caption-only dialogue, voice coverage, missing audio events and asset provenance retain their current source status. The Web build does not invent or substitute approved character, music, voice or environment assets.
- Android testing and WebGL testing are separate acceptance tracks. Passing repository tests is not proof of browser rendering or frame rate.

## 5. Browser constraints and chosen responses

| Constraint | Project response | Remaining verification |
|---|---|---|
| Standard managed C# threads are unavailable | WebGL-specific save writer is synchronous; threading is disabled in Web Player settings | Compile and test all WebGL code paths in Unity. |
| Browser filesystem is virtual | Unity's autoSyncPersistentDataPath option persists writes under persistentDataPath | Reload, forced tab close, quota and storage-eviction tests across Chromium, Firefox and Safari. |
| Audio autoplay is restricted | Launcher requires a click/tap before instantiating the Unity player | Verify menu, VO, ambience, transitions and music in each target browser. |
| Brotli requires correct server headers and HTTPS support | Vercel config and local Python preview server set Brotli encoding and MIME headers | Verify deployed response headers with real build artifacts. |
| WebGL 2 / WebAssembly/GPU support varies | WebGL 2 check, memory hint and hashed/cached build assets | Profile on low/mid/high hardware; memory hint is not a performance guarantee. |
| Mobile web has different touch/focus/lifecycle behavior | Existing simultaneous touch HUD is reused; canvas focus is explicit | Test portrait/landscape, safe area, touch cancellation, background/resume and simultaneous inputs. |
| No raw sockets / native server networking | Game remains offline single-player | No multiplayer, account system or cloud save is claimed. |

## 6. Build and verification gates

### Source-level checks

Run these from the repository root:

    python -m unittest discover -s scripts/tests -p "test_web_release_contracts.py" -v
    python -m unittest discover -s scripts/tests -p "test_runtime_reliability_contracts.py" -v
    python scripts/audit_unity_structure.py
    python scripts/serve_webgl.py --help

### Unity Editor gates

- open the repository root in Unity 6000.7.1f1;
- resolve the manifest and let Unity generate the missing package lock and ProjectSettings file;
- import/generate missing Unity metadata in the Editor;
- install Web Build Support;
- run the Red Bay world builder where required and review its generated audit;
- compile WebGL and inspect IL2CPP/linker errors;
- run all existing EditMode and PlayMode tests on the supported Editor target;
- build with the complete enabled scene list.

### Browser acceptance matrix

- Chromium desktop: keyboard/mouse, focus, fullscreen, save/reload, audio unlock, 60/30 FPS profiles;
- Firefox desktop: WebAssembly, Brotli, memory growth, save/reload and long-session stability;
- Safari macOS/iOS: WebGL 2 support, gesture-gated audio, touch cancellation, background/resume and storage persistence;
- Android Chrome: touch HUD, orientation, memory pressure, device thermals, save sync after tab suspension;
- all browsers: network disabled after initial page/build cache, broken asset request, unsupported WebGL and user-cleared site data.

Record load time, first interactive frame, P50/P95/P99 frame time, peak heap, texture residency, shader failures, save commit/sync failures and audio playback. No performance number should be published without a named browser/device and a reproducible build.

## 7. Release blockers

1. The repository currently documents missing Unity-generated Packages/packages-lock.json and ProjectSettings/ProjectSettings.asset; generate and review them in the pinned Editor.
2. The current CI environment has no configured Unity license and skips Unity semantic compilation, Editor tests and native packaging.
3. Unity Web Build Support must be installed locally for the pinned Editor.
4. The Red Bay Editor-generated world output must be installed, saved and visually reviewed before exporting the final Chapter 01 environment.
5. The custom template/build code, save bridge and input changes have not yet been compiled by Unity 6000.7.1f1.
6. No WebGL build artifacts or browser QA evidence exist yet.

The project is therefore WebGL build-path implemented at source level, not yet a compiled or verified browser release. This distinction must remain visible until the Editor and browser gates pass.
