# Mobile controls and HUD wiring

This guide describes the native Unity mobile control components added in the portrait/input pass. It does not claim that existing scenes or prefabs are already wired.

## Required scene setup

1. Keep exactly one `MobileInputService` in the persistent bootstrap scene.
2. Add an EventSystem and a GraphicRaycaster to the gameplay Canvas. Use a touch-compatible input module supported by the project's current UI package.
3. Attach `MobileJoystickInput` to the joystick's background RectTransform. Its Image must have Raycast Target enabled. The component preserves analog stick travel: a small upward push produces a slow walk and a larger push accelerates toward full movement speed.
4. Add a transparent right-side UI Image (Raycast Target enabled) and attach `MobileLookDragArea`. Keep fire/aim buttons above it in Canvas hierarchy so they remain tappable. This lets one finger hold fire while another finger drags the look area.
5. Attach `MobileActionButton` to each action button and select its action: Fire, Aim, Sprint, Jump, Interact or Reload. Held actions are released on pointer-up, pointer-exit and disable.
6. Confirm the joystick and action controls are not covered by another raycastable UI element. Check the Canvas sorting order and GraphicRaycaster.
7. Add one `MobileHudLayoutController` to the HUD root. Add `MobileHudLayoutItem` to each movable button/joystick and assign a unique `elementId`. Connect a settings button to `ToggleEditMode`, another to `ResetLayout`, and optional size +/- buttons to each item's `AdjustScale(+0.05f/-0.05f)`. Position and scale are stored locally with PlayerPrefs.
8. Keep the look-drag surface out of edit mode when testing gameplay. Make sure edit-mode drag controls do not sit above action buttons.

## Behavior changes in source

- Mobile builds request portrait orientation only; desktop/editor orientation is not forced.
- Touches over UI are no longer also claimed by the raw-screen movement/look fallback.
- Input held states are cleared when the app loses focus, pauses, or disables the input service.
- Stick magnitude is retained as analog input. Player speed ramps from a slow walk to a fast run as the stick is pushed farther; the optional sprint button remains supported.
- Camera look sensitivity and weapon recoil have been reduced for touch control.
- EnemyCombatBrain defaults improve sight/memory and combat response; its health multiplier affects enemies that actually have this brain.

## Important limits / QA

The repository does not contain a complete, verified set of native gameplay scenes and serialized HUD/enemy prefabs for safely wiring every component or increasing authored spawn counts. Therefore this pass adds reusable components and source behavior, but it does not pretend the existing HUD buttons, joystick, enemy spawn groups or layout settings screen are already connected. Do not duplicate the input service.

Test on device: portrait lock through app pause/resume, simultaneous joystick + look + fire + jump, pointer cancellation, UI overlap, layout save/reset after relaunch, low-stick walking versus full-stick running, and enemy health/perception in a baked NavMesh scene. Unity compilation, PlayMode and Android device validation remain outstanding.
