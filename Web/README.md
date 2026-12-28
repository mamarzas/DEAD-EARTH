# DEAD-EARTH Web Release

This folder is the deployment root for a WebGL build of the canonical Unity game. It is not a second game implementation and does not revive the retired FieldPlayer exporter mirror. The browser build uses the same Unity scenes, campaign IDs, save schema, character payloads, world systems, audio resources and runtime logic as the native project.

## Current status

- A WebGL build entry point, browser template, browser input path, IndexedDB save sync and local preview tooling have been added to the feature/webgl-runtime-parity branch.
- A compiled Unity WebGL player is not included. Web/Build is generated locally by the pinned Unity Editor and is intentionally ignored by Git.
- No Unity Web build, browser gameplay test, platform parity test or browser performance profile has been run in this environment.
- The web build does not make unfinished campaign content playable. The project currently has 15 authored missions, but only Chapter 01 missions 01-01, 01-02 and 01-03 are connected to the active playable campaign flow. Later missions remain authored greybox/blockout routes until their production gates are passed.

## Required editor and toolchain

1. Open the repository root in Unity 6000.7.1f1.
2. Install Web Build Support for that exact Unity Editor version through Unity Hub.
3. Resolve the project's package manifest in Unity Package Manager. Do not hand-author Packages/packages-lock.json or ProjectSettings/ProjectSettings.asset; both are documented Unity-generated blockers.
4. Run the existing DEAD-EARTH > World > Build + Install Red Bay into Chapter 01 authoring command when the current Red Bay generated terrain/assets are not already installed in the saved Chapter 01 scene. Review the generated world audit and inspect the scene before building. The Web build does not silently run destructive world generation.
5. Open File > Build Profiles, select WebGL and switch the active platform. Wait until asset import and script compilation finish.
6. Run DEAD-EARTH > Build Web release (WebGL). The menu command refuses to build when another platform is active; Unity must compile the project for WebGL before player export.

The build command validates and includes the complete enabled Build Settings scene catalogue. It keeps all 15 campaign mission scenes plus the main menu; it does not replace the scene list with a Chapter-01-only subset. The command modifies Web Player publishing settings and replaces only Web/Build after the destructive-operation guard confirms the output path. It does not call the Android preparation routine.

## Local browser preview

After a successful build, run:

    python scripts/serve_webgl.py --host 127.0.0.1 --port 8080

Open http://127.0.0.1:8080. The included server serves Unity's Brotli-compressed files with the required Content-Encoding: br response header and the correct WebAssembly MIME type. Do not open index.html directly from the filesystem.

## Hosting

Vercel configuration is in this folder. Set the Vercel project root to Web, build in Unity first, then deploy this folder as a prebuilt static site. The host must preserve Brotli response headers; use HTTPS for production.

Do not upload the Unity build through a Git commit. It is generated binary output and can be large. Keep source and build artifacts separate.

## Browser controls

- W A S D: movement
- Left Shift: sprint
- E: interact
- Space: jump
- R: reload
- C: crouch
- Mouse buttons: aim and fire as implemented by the existing input service
- Touch devices: existing in-game touch controls and the raw multi-touch fallback

The first page click/tap is deliberate: browsers restrict autoplay audio until a user gesture. The page also requests persistent browser storage where supported; Unity's autoSyncPersistentDataPath setting persists campaign and settings writes from its IDBFS virtual filesystem into IndexedDB.

## Persistence and data ownership

- The existing AdventureSaveSystem remains the only campaign/save owner.
- Existing save schema v6, mission/objective/choice IDs and migration behavior are unchanged.
- The existing GameSettingsService remains the only settings owner.
- Application.persistentDataPath maps to browser IndexedDB on Unity Web. The WebGL path uses synchronous C# file writes (managed C# worker threads are unavailable); the HTML template enables Unity's autoSyncPersistentDataPath setting for IndexedDB durability.
- Saves are local to the browser profile and deployed application URL scope. Clearing browser site data, private browsing cleanup, quota eviction or changing the app origin/path can make local saves unavailable. There is no cloud-save or cross-device sync service.

## Performance and compatibility

- The build uses Brotli compression, hashed build asset names, Unity data caching, a 2 GB maximum WebAssembly heap setting and no managed/browser threading.
- The page requires WebGL 2 and a browser capable of WebAssembly. Production delivery requires HTTPS and valid Brotli headers.
- WebGL is not performance-equivalent to Android or desktop native builds. GPU memory, browser tab lifecycle, shader variants, shadow/transparent overdraw and scene load peaks require browser profiling on named desktop and mobile devices.
- The Unity project's existing 1 km Red Bay authoring pipeline, scene builders and PBR assets are reused. The browser build cannot generate Editor-only terrain, NavMesh or prefab output at runtime; the canonical world must be built and reviewed in Unity Editor first.
- This remains an offline single-player game. A browser build does not introduce server-authoritative gameplay, multiplayer, accounts or network-dependent progression.

See Documentation/WEB_RELEASE_AND_PARITY.md for the system mapping, known gaps and acceptance checklist.
