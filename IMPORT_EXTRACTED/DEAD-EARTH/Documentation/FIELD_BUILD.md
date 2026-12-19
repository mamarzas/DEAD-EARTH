# The Quiet Landing: run and reproduce

## Included playable builds

The deliverable ZIP contains `Play/DEAD-EARTH.html` and `Play/DEAD-EARTH-field.apk`. The HTML embeds the models, audio, fonts, every mission asset and the compiled JavaScript. Open it directly in a modern WebGL 2 browser. Keep the file in one location if using local saves. Browser storage policies can isolate or disable saves on file origins. The game shows an error if persistence is unavailable. The website's Game files action is for the hosted distribution only.

The APK has its own identifier, `com.mamarzas.deadearth.field`. It is **not** the ARM64 Unity player. It embeds the web field edition using a local WebView origin. It requires Android API 26+, GLES 3 and an up-to-date WebView with WebGL 2, ES modules and Ogg support. The manifest requests no permissions. No Android hardware or emulator was used for QA. Only install the test package on a suitable test device. Each new packaging run uses an ephemeral development key, so it cannot update an installation signed by a previous run. Uninstalling removes its local saves. Do not distribute this signing identity as a store release.

## How to play

Follow the orange marker. Click the objective to face it. Explore the wreck, collect kit, recover weapons and either use cover to bypass the patrols or fight. In the scanner match the receiver label, wait for lock, compare the recovered voice with the field log, then archive it. Selecting a decision does not apply it until confirmed. An archive entry can be replayed independently. Mission changes, gear, both choices, defeated patrols and unlocked evidence persist on this device. The map is a continuous route rather than 13 loading screens.

| Field player | Input |
|---|---|
| Move, look | WASD, drag / arrow keys; touch stick and drag outside buttons |
| Sprint, crouch, jump | Shift, C, Space; touch arrows, figure, jump |
| Aim, shoot | Q or right drag, click or F; crosshair and fire. The pistol is semi-automatic. |
| Interact, centre objective | E or prompt; X or tap objective |
| Reload, weapons | R, 1 / 2 or ammo readout |
| Journal, gear, heal | J, I, H or HUD controls |
| Pause / back | Esc, P or pause icon; Android Back sends the same back event |

The first chapter includes 01-01 Shore Landing, 01-02 Fog Forest and 01-03 Forest Escape. Additional chapters are explicitly locked. Archive entries and chapters are not unlocked by a download. The versioned web keys start with `de.field.`; they do not replace `adventure-save.json`.

## Rebuild the field edition

Node 20.20 or recent Node 22, npm and Python 3.11+. Starting at the cloned repository root:

```sh
python3 scripts/validate_repo.py
python3 scripts/inventory.py --check
python3 scripts/export_player.py
cd FieldPlayer
npm ci
npx tsc --noEmit
node --import tsx --test tests/field.test.mjs
npm run build
python3 tools/standalone.py
```

The exporter mirrors Resources to `FieldPlayer/public/game/`, maps Unity `.bytes` to `.glb`, and outputs the campaign, weapon and voice data in `src/data`. Do not edit the generated JSON in the player independently. The optional packaged site can be served from `dist/`; host `downloads/` beside `game/`. For local iteration, `npm run dev -- --host 127.0.0.1` starts the dev server. Run `node tests/browser.mjs` and `node tests/campaign.mjs` there. Both use `ORIGIN` (default `http://localhost:5173/`) and `BROWSER` (default `/usr/bin/chromium`). The latter test instruments the dev module for stick steering and therefore must use the dev server. Neither test requires a remote site. `node tests/offline.mjs dist/DEAD-EARTH.html <extracted-apk-assets-directory>` checks offline paths via Chromium, not Android.

For the alternate Android host install Java 17, zip, Android Platform 35 and matching Build Tools on Linux. From `FieldPlayer/` run `ANDROID_HOME=/path/to/sdk bash android/build.sh`. `TOOLS`, `ANDROID_JAR` and `R8_JAR` override the build-tools directory, API stub and D8 library. The test build used API 35, Google AAPT2 8.7.3-12006047, D8 from R8 8.3.37, OpenJDK 17, zipalign and apksigner. The APK contains only the game and app code, not the hosted downloads. `adb install public/downloads/DEAD-EARTH-field.apk` and `adb shell am start -n com.mamarzas.deadearth.field/.FieldActivity` are device test commands, not recorded results.

`python3 scripts/package_field.py` from the repository root packages a clean committed checkout, an offline HTML, field APK, art exchange models, SHA-256 manifest, validation record and local Git bundle. It expects `FieldPlayer/dist/DEAD-EARTH.html`, `FieldPlayer/public/downloads/DEAD-EARTH-field.apk`, a `main` branch and the `development/quiet-landing` branch. Regenerate the field resources before building. `git clone -b development/quiet-landing Development.bundle destination` restores history from the archive. Only the local development branch was modified; no GitHub push was attempted.

## Unity player, unverified

Use a licensed Unity **6000.7.1f1** installation, including Android Build Support and the SDK, NDK and JDK from that Editor installation. Do not use the WebView build as evidence that Unity can compile or package. The manifest declares the native modules, URP, test framework and uGUI. `scripts/sync_core.py` can read the exact bundled package definitions from the pinned Editor data directory before import. For a Linux install where `$UNITY` points at `Editor/Unity`:

```sh
python3 scripts/sync_core.py "$(dirname "$UNITY")/Data"
"$UNITY" -batchmode -quit -projectPath "$PWD" -buildTarget Android -executeMethod DeadEarth.Editor.FieldBuild.Prepare -logFile prepare.log
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode -testResults edit.xml -logFile edit.log
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults play.xml -logFile play.log
"$UNITY" -batchmode -quit -buildTarget Android -projectPath "$PWD" -executeMethod DeadEarth.Editor.FieldBuild.Development -logFile android.log
```

The first import and `Prepare` must actually succeed before relying on native results. Check in Unity's generated package lock and settings after verification, not a hand-made lock. The matching Editor menu is `DEAD-EARTH / Prepare Android project`. It creates forward URP assets, assigns mobile tiers and the two-scene list, sets legacy Input Manager for the existing facade and uGUI, and enables landscape ARM64 IL2CPP. Restart the Editor after a change of input backend. In Unity, WASD moves, right drag looks/aims, click fires, C crouches, Shift sprints, E interacts, Q changes weapon, J opens the journal, H heals and Esc pauses. The native UI and controls differ from the field edition.

`FieldBuild.Development` targets `build/Android/DEAD-EARTH.apk`. `FieldBuild.Release` requires publisher-configured signing and targets an AAB; no release key, account or license is bundled. The workflow requires the configured GameCI license and exact platform images. Do not publish without on-device testing. Test builds should use a disposable data directory. `scripts/reference_check.sh` is a separate Linux/Mono static check that downloads temporary public module references, compiler, NUnit and uGUI sources. It cannot compile the editor builder or import YAML, shaders, URP and clips. Only its engine-independent catalog test is run under NUnitLite.

## Asset pipeline

The actual generated assets are included. No inference, image-generation service, remote package or voice engine is required during play. Optional regeneration uses Python 3.11, numpy, scipy, Pillow and ffmpeg/ffprobe. From `scripts/atelier/`, run `actors.py`, `island.py`, `landing.py`, `surfaces.py` and `score.py`. GLB files have articulated nodes, Y-up, metres, authored linear vertex colors and transform clips. `comms.py` uses `kokoro-onnx==0.6.1`, the local Kokoro v1.0 English ONNX and voices binary as its two arguments to render missing clips. Use a separate Python environment if its numpy conflicts with scipy. Existing recordings are preserved; `comms.py` without arguments just re-measures them. Voice text is in the C# campaign and the additional authored lines in that script. English voice with separately timed English and Persian captions is intentional.

`FieldPlayer/tests/portraits.mjs` renders the cast from the GLBs through Chromium against the local dev server. Set `RESOURCES=../Assets/Resources/Art` from `FieldPlayer/`. The logo generator is in `scripts/branding/wordmark.py` with its OFL font. Run `python3 scripts/make_project.py` to regenerate the serialized entry points from their stable GUIDs, `python3 scripts/metadata.py` for any additional import identifiers and `python3 scripts/inventory.py` for the CSV. Preserve existing metadata. Re-export the shared resources after any asset change.