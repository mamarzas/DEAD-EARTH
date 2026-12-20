# Test the FieldPlayer on a phone

This is the **offline WebGL FieldPlayer**, not a Unity Android build. It can be installed from the secure browser preview as a small Progressive Web App (PWA). The PWA caches the app shell immediately and caches models, sound, and images lazily as they are requested; it does not download the complete ~35 MB asset tree at install time.

## Android

1. Open the current Arena live-preview URL on the phone in Chrome. Use the exact HTTPS preview link shown for this session; it changes between sessions. Internet access is needed for the initial load.
2. Wait a few seconds for the install manifest/service worker, then reload once. From the in-game menu choose **Phone test** for the same steps, or open Chrome's `⋮` menu and choose **Install app** / **Add to Home screen**.
3. Launch the home-screen icon while online. Start Chapter 01 and wait for the 3D landscape, character models, and audio to load. Only files actually requested are cached.
4. Close and reopen the installed icon. Turn on airplane mode and retry. Offline play is limited to assets that finished loading on this device and this preview origin. Campaign saves/settings are local to the browser origin.

## iPhone / iPad

1. Open the HTTPS preview in Safari and use **Share → Add to Home Screen**.
2. Launch the saved icon once while online and let Chapter 01 finish loading; then retry in airplane mode. iOS does not expose Chrome's Android install prompt, so use Safari's Share menu.

## Current scope and limitations

- Chapter 01 is the playable slice. Chapters 02–05 are story dossiers, not playable missions yet.
- The PWA install is the quickest phone test route; this does not generate an APK and is not the Unity player.
- A native APK requires Java/JDK, Android SDK platform 35 and build-tools 35.0.0, and D8/aapt2/zipalign/apksigner. Those tools are not installed in this sandbox, and no physical Android device is connected here.
- First-load speed depends on the phone and connection; WebGL 2 support and available memory are required. iOS may evict cached website data under storage pressure.
