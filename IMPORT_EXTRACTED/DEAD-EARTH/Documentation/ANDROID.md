# Android performance checklist

Treat these as profiling goals, not performance guarantees.

- Use URP with conservative render scale and quality presets.
- Bake lighting for static environment geometry where practical.
- Use LOD groups and occlusion culling for large scenes.
- Compress textures for the target device family.
- Pool frequently created UI and visual objects.
- Avoid repeated scene-wide searches and per-frame allocations.
- Keep physics layers and collision matrices deliberate.
- Test touch controls across aspect ratios and safe areas.
- Profile on physical devices, including sustained thermal behavior.
- Record frame time, memory, load times, and battery behavior before release.

An Android package still requires Unity Android Build Support, project configuration, signing, and real-device testing.
