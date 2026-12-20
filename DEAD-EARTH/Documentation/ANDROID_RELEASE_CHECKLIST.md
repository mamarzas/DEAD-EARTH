# Android release checklist

- [ ] Choose and pin a Unity LTS editor version after checking current Unity release/support documentation.
- [ ] Pin Android SDK/NDK/JDK versions through Unity Hub modules; record exact versions in release notes.
- [ ] Set package identifier, version code/name, orientation, min SDK and target SDK to current Play requirements.
- [ ] Use IL2CPP + ARM64 for production; test ARMv7 only if intentionally supported.
- [ ] Configure adaptive icon, launch screen, safe-area behavior and system bar colors.
- [ ] Request no permissions unless a shipped feature requires them; core gameplay should work offline.
- [ ] Configure texture compression fallback, audio import, quality tiers and frame-rate caps.
- [ ] Enable managed stripping only after validating required reflection/serialization paths.
- [ ] Build development APK for profiling, then signed AAB for store submission.
- [ ] Test install, update, uninstall/reinstall, low storage, background/foreground, process death, Android Back and orientation changes.
- [ ] Test minimum supported device, representative mid-range device and high-end device.
- [ ] Profile CPU/GPU/GC/memory/thermal behavior in a real build.
- [ ] Verify save migration and recovery from corrupt save.
- [ ] Verify offline behavior with airplane mode.
- [ ] Review privacy policy, data safety form, content rating and store assets.
