# 0.2.0 build instructions

## Directory layout

Unzip all files into a writable directory. Start in the folder containing this README, `Assets`, `Packages`, `ProjectSettings`, `scripts` and `FieldPlayer`. Never open the top-level Field player inside Unity. Player resources are included in `FieldPlayer/public/game/`, including standard `.glb` files under `Models/`. Native payloads are GLB 2.0 with a `.bytes` suffix for Unity's TextAsset importer. No LFS checkout, external asset link, login or private service is required for the included playable edition. The Refit archive does not bundle third-party SDKs or dependency caches.

## Run offline

`Play/DEAD-EARTH.html` embeds the Field renderer, UI, data, media and fonts. Open the extracted file directly in a current Chromium browser with WebGL 2 enabled. Offline mode does not imply that first-time development dependency installation is offline. Browser profile, file path and browser storage policy affect file-origin persistence. The Android Field app keeps a separate local WebView domain. Neither uses Unity PlayerPrefs.

| Field action | Input |
|---|---|
| Move and look | WASD or stick, drag or arrow keys. X or tap the objective to face it. |
| Stance | Shift to sprint, C to crouch, Space to jump. Touch icons toggle sprint and crouch. |
| Fire and aim | Left click or F, right drag or Q. Tap scope, then press the action button. AR is automatic, sidearm is semi-auto. |
| Equip, reload | 1/2 or tap the ammo display, R for reload. |
| Interact and heal | E or contextual prompt, H during play when a kit is available. |
| Journal, gear, pause | J, I, Esc or P; corresponding touch controls and Android Back. |

Follow the waypoint. Scan the receiver by tuning to its stamped frequency, hold until lock, then archive and confirm the decision. Scans can be cancelled. The medical kit can be used later only if retained. Each debrief advances to the next existing mission. The end of the third mission returns to the main menu. Inspect the archive to replay evidence without progressing again.

## Validate and build the Field edition

Python 3.11+, Node 20.20 or 22 and npm. On Linux, from the project root:

```sh
python3 scripts/validate_repo.py
python3 scripts/inventory.py --check
python3 scripts/export_player.py
python3 scripts/check_delivery.py
cd FieldPlayer
npm ci
npx tsc --noEmit
node --import tsx --test tests/*.test.mjs
npm run build
python3 tools/standalone.py
```

`dist/index.html` requires `dist/game/` beside it when served over HTTP. `dist/DEAD-EARTH.html` is the self-contained file. For local browser tests run `npm run dev -- --host 127.0.0.1` in one terminal. From the same directory in another terminal run `node tests/browser.mjs`, `node tests/screens.mjs`, `node --import tsx tests/device.mjs`, and `node tests/campaign.mjs`. Default executable `/usr/bin/chromium`, dev server `http://localhost:5173/`. Override `BROWSER`, `ORIGIN` and `CAPTURE` if needed. Use the dev server for `campaign.mjs`: its test-only stick driver wraps the dev module. The device script explicitly seeds a web checkpoint at the recovered weapon cache for input testing. No driver or debug access is shipped in the application. Browser instrumentation is not an Android profile.

### Field Android host

On Linux install OpenJDK 17, zip, Android SDK platform 35 and Build Tools 35.0.0. `android/build.sh` uses `javac`, `d8`, `aapt2`, `zipalign`, `keytool`, `apksigner` and Python 3. After the web build:

```sh
export ANDROID_HOME=/path/to/sdk
bash android/build.sh
unzip -oq public/downloads/DEAD-EARTH-field.apk 'assets/*' -d /tmp/de-apk
node tests/offline.mjs dist/DEAD-EARTH.html /tmp/de-apk/assets
cd ..
python3 scripts/check_delivery.py --outputs
```

Overrides: `ANDROID_JAR` selects the Android 35 stub; `TOOLS` selects the tool directory prepended to PATH; `R8_JAR` uses D8 from a standalone R8 jar. Tested build dependencies are listed in `Validation.txt`. The host has a temporary per-build signing identity; never reuse for release signing. Prior test APKs with a different certificate cannot be upgraded in place. Uninstalling clears that app's local saves. The Android launcher is `com.mamarzas.deadearth.field/.FieldActivity`. Requires API 26+, GLES 3, a current Android System WebView with WebGL 2 and Vorbis support. Installation and performance were not tested here.

## Prepare native Unity

1. Install a licensed Unity **6000.7.1f1** Editor with its matching Android Build Support, SDK, NDK and OpenJDK. Keep the original `ProjectSettings/ProjectVersion.txt` pin. The project contains `Packages/manifest.json` and `ProjectSettings/EditorBuildSettings.asset`. The upstream did not include a generated UPM lock or complete Editor settings. Do not assume package resolution or rendering until an import succeeds.
2. Use `scripts/sync_core.py` on the matching Editor installation to read actual bundled versions before first import. Pass the Editor data directory containing `Resources/PackageManager/BuiltInPackages`. Open the folder containing `Assets/` as an existing project. Allow Package Manager to finish. On a clean branch review the resulting manifest, generated lock and settings. Retain them after verification.
3. Run **DEAD-EARTH / Prepare Android project**. This creates the forward renderer and three URP assets under `Assets/Settings/RedBay`, assigns the two build scenes, linear color, ARM64 IL2CPP and the legacy input path for the existing `MobileInputService` and uGUI `StandaloneInputModule`. Restart the Editor if it requests an input-backend change. Enter Play mode through `Assets/Scenes/MainMenu.unity`. Native desktop uses right drag for aim/look, left fire, Q to switch and J to open the journal. The Unity controls are not the React controllers.
4. Run EditMode and PlayMode tests on a disposable test profile. Inspect output and graphics before making a development build. Example batch commands for Linux, with `UNITY` set to the Editor executable:

```sh
python3 scripts/sync_core.py "$(dirname "$UNITY")/Data"
"$UNITY" -batchmode -quit -buildTarget Android -projectPath "$PWD" -executeMethod DeadEarth.Editor.FieldBuild.Prepare -logFile prepare.log
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode -testResults edit.xml -logFile edit.log
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults play.xml -logFile play.log
"$UNITY" -batchmode -quit -buildTarget Android -projectPath "$PWD" -executeMethod DeadEarth.Editor.FieldBuild.Development -logFile native.log
```

Native development output: `build/Android/DEAD-EARTH.apk`, ID `com.mamarzas.deadearth`. `DeadEarth.Editor.FieldBuild.Release` instead targets `build/Android/DEAD-EARTH.aab` and refuses to release without publisher signing configuration. The existing landscape rotation policy is unchanged. No Unity Android output is included in this ZIP. The optional `bash scripts/reference_check.sh` uses Mono, public UnityEngine API references, uGUI, Roslyn and NUnit in a temporary directory. It compiles source outside Unity and executes **only** engine-independent NUnit cases. This is not a replacement for importing scenes, shaders or using Unity Test Runner.

## Content refresh and packaging

Already baked assets are present. Editing baked exports is unnecessary for a normal build. Optional regeneration requires numpy, scipy, Pillow, FFmpeg with Vorbis and librsvg. The scripts in `scripts/atelier/` are run with Python: `actors.py`, `island.py`, `fieldkit.py`, `landing.py`, `surfaces.py`, `weathering.py`, `footsteps.py`, `score.py`. `scripts/branding/marks.py` bakes the UI marks. `comms.py` without arguments measures existing audio; synthesis requires external `kokoro-onnx` and two local model paths, as documented in the script. Do not include the model weights. After a geometry change export the game, start the Field dev server and run `RESOURCES=../Assets/Resources/Art node tests/portraits.mjs` in FieldPlayer. This writes the operator sheets from real rig geometry.

`scripts/make_project.py` rewrites the two native entry scenes and prefabs from the source definitions. Run only when those definitions are intended to replace the serialized bindings. Never regenerate existing GUIDs. `scripts/metadata.py` creates only missing metadata. Regenerate `scripts/inventory.py` without `--check` after deliberate content changes. Then export Field resources again. The validator treats the asset register as an integrity contract; after Unity itself has generated new settings, review new `.asset` files and extend the inventory classifier for custom content before regenerating.

After both Field artifacts exist, from the root run `python3 scripts/package_field.py`. It checks both outputs, writes `FieldPlayer/public/downloads/DEAD-EARTH.zip`, extracts it in a temporary directory, checks the manifest, reruns project validations and verifies original asset fingerprints. No `.git` directory is required. To validate an existing ZIP only, pass its path as the first argument. After extraction run `python3 scripts/check_delivery.py --extracted` or `sha256sum -c SHA256SUMS.txt`. `scripts/audit_changes.py` is for regenerating the historical status CSV in the original Git checkout only; the completed CSV is supplied.

`FieldPlayer/public/downloads/` is not nested inside itself. To deploy a web page with the archive link, serve `dist/index.html` and `dist/game` and copy the three `public/downloads` outputs into the site's `downloads/` directory. For a local checkout without a release package, that link is hidden. `Play/` gives recipients direct access to both Field outputs regardless of the hosted site.