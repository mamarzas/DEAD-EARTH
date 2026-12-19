# DEAD EARTH — Exploration Adventure Foundation

Unity-based offline third-person cinematic exploration project.

## Included foundation
- Third-person CharacterController movement
- Orbit follow camera with touch/mouse look
- World interaction interface
- JSON save/load
- Android profiling checklist

This foundation intentionally focuses on exploration, story, and non-combat gameplay.

## Setup
1. Open a Unity 6 LTS 3D project.
2. Copy this repository's Assets folder into the project.
3. Create a Player GameObject with CharacterController and ThirdPersonExplorer.
4. Add OrbitCamera to the Main Camera and assign the Player as target.
5. Add AdventureSaveSystem to a persistent scene object.

Desktop movement uses Horizontal/Vertical axes; touch movement uses the lower-left screen region. Right mouse drag or right-side touch rotates the camera.

## Status
This is a code foundation, not a finished game build. Scene wiring, art, animation, audio, narrative content, testing, and Android packaging remain.
See Documentation/ROADMAP.md and Documentation/ANDROID.md.
