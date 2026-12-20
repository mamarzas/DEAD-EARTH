# GitHub community research — implementation decisions for Chapter 01

Date checked: 2026-12-19  
Repository: mamarzas/DEAD-EARTH  
Scope: mobile input/lifecycle, enemy perception, PBR and Android performance.  
This is a research log, not a claim that external advice has been independently benchmarked on our target devices.

## 1. Enemy perception: knowledge must be stimulus-driven

### Community reference
- MatthewLacerda2/rusty, issue 1900, “AIPerception: Unreal-style sight, hearing and damage senses”:
  https://github.com/MatthewLacerda2/rusty/issues/1900
- Author's implementation/review notes:
  https://github.com/MatthewLacerda2/rusty/issues/1900#issuecomment-6723778119
  https://github.com/MatthewLacerda2/rusty/issues/1900#issuecomment-6724722337
  https://github.com/MatthewLacerda2/rusty/issues/1900#issuecomment-6726914487

Useful engineering guidance extracted from the author's public issue and follow-up:
- Separate what an AI knows from the actual player Transform. Sight, hearing and damage should report stimuli into a per-agent memory.
- Preserve last-known position and age stimuli; do not make a lost target disappear from memory instantly.
- Hearing is an explicit gameplay event, not an automatic side effect of playing any AudioSource.
- Exclude the listener's own hierarchy and the instigator's own hierarchy to prevent self-detection.
- Use layer masks to constrain valid targets; budget sight raycasts across agents; use deterministic ordering and test repeated runs.
- Review identified important edge cases: child/parent hierarchy, target position semantics (feet vs pivot), dead instigators, reset memory on play/load, and avoiding every bot sensing every other bot by default.

Caveat: this issue describes a Rust-based engine design inspired by Unreal AI Perception, not a Unity implementation or proof of a best-fit solution for DEAD-EARTH. We use it as design guidance only.

### Application to DEAD-EARTH
- Existing implementation now broadcasts gunfire with an authored radius and lets nearby enemy brains investigate the sound location.
- EnemyCombatBrain ignores stimuli emitted from within its own transform hierarchy.
- Existing sight logic uses a bounded range/FOV/line-of-sight check and transitions to a last-known-position investigation state.
- Still required before production: add stimulus type/instigator metadata; add a damage/hearing event path; add explicit target layers and occlusion policy; prevent invalid NavMesh destinations; define deterministic memory expiry; add tests for self-noise, walls, child colliders, dead targets, repeated shots and path failure.
- Avoid adding one raycast per enemy per frame. If squads grow, introduce a shared/budgeted perception scheduler and profile it.

## 2. Android lifecycle and durable settings

### Community reference
- dsgarage/PierCamera issue 416 documents a mobile lifecycle failure where relying on OnApplicationQuit loses state after a force-close; the project author notes the need to save on OnApplicationPause:
  https://github.com/dsgarage/PierCamera/issues/416

Caveat: this is a project-specific report, not Unity platform documentation. It reinforces testing the actual pause/kill/resume sequence on target devices.

### Application to DEAD-EARTH
- Settings save is triggered on pause and quit, with a temporary file and backup/rollback strategy.
- Input release is triggered on focus loss and app pause.
- Focus and pause are now tracked independently so a focus-gain callback cannot accidentally re-enable input while the app remains paused.
- Still required: verify on real Android devices, including notification shade, app switch, incoming call interruption, screen lock, process kill and cold relaunch. Never rely on OnApplicationQuit as the sole persistence point.

## 3. Mobile input ownership and controls

### Application decisions
- UI pointer-down/up/cancel must own held fire/aim/sprint. A finger must not simultaneously drive camera look and activate a HUD control.
- Movement and look need independent finger IDs and explicit release paths.
- Left-handed mode must mirror both the HUD and the fallback touch-zone ownership; changing only visual anchors would leave invisible control logic in the old layout.
- Re-test touch cancel, pointer exit, disable/re-enable, focus loss and pause/resume.
- Existing repository QA checklist: Documentation/MOBILE_INPUT_AND_PERSISTENCE_QA.md.

## 4. Android PBR and performance

### Application decisions
- Preserve semantic channel correctness: Base Color sRGB; tangent Normal, Metallic and Roughness linear. Convert Smoothness only with a documented convention.
- Do not infer ASTC block size or universal support from a single phone. Validate device/GPU support and keep a fallback import/quality path.
- Profile shared atlases, tiling materials, LODs, overdraw, draw calls, CPU/GPU frame time, texture memory and thermal throttling on named hardware.
- 4K is an exception requiring a measured close-up justification, not the default for every enemy pouch or prop.
- Keep generated source images separate from approved PBR sets. A single albedo image is not a complete PBR material.

## 5. Code review findings applied in this increment

1. GameSettingsService previously reapplied QualitySettings.SetQualityLevel for every settings mutation, including camera and audio slider movement. Quality preset and frame rate are now cached and only applied when their values change.
2. MobileInputService previously used one suspension flag for both focus and pause. These lifecycle states are now independent, preventing an out-of-order callback from re-enabling controls during a pause.
3. Left-handed HUD layout previously mirrored the visual anchors while the legacy touch fallback still interpreted left/right zones as right-handed. The fallback now mirrors movement/look zones from the saved handedness preference.
4. Enemy sound perception now ignores an event originating anywhere within its own hierarchy, including parent/child cases.

## 6. Open validation gates

- No Unity Editor compile has been run from this environment.
- No EditMode/PlayMode tests have been executed.
- No Android build or device test has been produced.
- No public community response has yet arrived on DEAD-EARTH issue #15:
  https://github.com/mamarzas/DEAD-EARTH/issues/15
- External GitHub issue advice is not treated as an approval or substitute for tests.

## 7. A comparable Unity survival-shooter implementation diary

### Community reference
- Sergey2313-arch/Dead-Sector, issue 6, long-running Unity survival project implementation and QA log:
  https://github.com/Sergey2313-arch/Dead-Sector/issues/6
- Tactical Canvas UI pass with minimap, compass and icon family:
  https://github.com/Sergey2313-arch/Dead-Sector/issues/6#issuecomment-6083217128
- Title/pause/settings flow and persistent options:
  https://github.com/Sergey2313-arch/Dead-Sector/issues/6#issuecomment-6083487354
- Screenshot-driven QA and explicit separation of static checks vs Unity runtime evidence:
  https://github.com/Sergey2313-arch/Dead-Sector/issues/6#issuecomment-6084905702
- EditMode test evidence and remaining PlayMode/device gates:
  https://github.com/Sergey2313-arch/Dead-Sector/issues/6#issuecomment-6088893764

Useful lessons from the developer's public implementation diary:
- Build the modern Canvas HUD as a coherent facade over existing gameplay systems rather than rewriting the whole game at once.
- Treat title, pause and settings as one navigation system with explicit modal/Escape precedence, input blocking, pause-time behavior and pointer restoration.
- Reuse stable item IDs and save schemas while improving display names and iconography; keep presentation changes separate from save compatibility.
- Use EditMode tests for pure rules (menu precedence, save profiles, magazine rules, inventory operations, view masks) and retain a manual PlayMode checklist for real scene interactions.
- A screenshot, structural check or EditMode pass is evidence only for that exact build/copy; do not extend it to untested PlayMode, Android or later commits.
- Their own logs show why screenshot-driven iteration matters: gray/glossy terrain, camera proximity, invisible actors, rain artifacts and missing prefab assets were discovered only after opening the project in Unity and inspecting runtime screenshots.

Caveat: this is another developer's project log, not a Unity best-practice standard. We borrow the QA discipline and UI integration pattern, not its code or game-specific content.

### Application to DEAD-EARTH
- Keep the existing Figma screen direction, but implement it in Unity uGUI/Canvas with a single menu/pause/settings navigation owner.
- Add testable pure rules for menu stack, settings normalization/migration, ammo/reload, AI perception memory and save recovery once runtime assemblies exist.
- Add a screenshot capture gate for title, HUD, pause, settings, combat and interruption recovery after Unity scenes are wired.
- Do not claim a visual or gameplay pass based on source files alone.

---

## Additional external review — 20 December 2026

This supplemental review adds user/developer observations without deleting the original project-specific research and decisions above.

### Movement and jump feel
- [Character controller design discussion](https://www.reddit.com/r/Unity3D/comments/1oq1thf/): one contributor argues for coyote time and air control, responsive animation cancellation, and movement options that serve the genre.
- [Smooth third-person movement](https://www.reddit.com/r/Unity3D/comments/1ymcd2l/): contributors recommend eased acceleration/deceleration, damped rotation and animation blending from actual velocity.
- [Momentum-based controller discussion](https://www.reddit.com/r/Unity3D/comments/1nn2d86/): contributors distinguish basic input smoothing from acceleration profiles that preserve momentum.
- [Gravity and controller feedback](https://www.reddit.com/r/Unity3D/comments/ffmp1e/): feedback emphasizes a readable fall arc and avoiding both floaty jumps and excessively heavy gravity.
- [CharacterController vs Rigidbody](https://www.reddit.com/r/Unity3D/comments/1r8s7vf/): developers highlight CharacterController's reliable slope/stair handling and also its ceiling/collider edge cases.

### Narrative and meaningful choices
- [Solo narrative development discussion](https://www.reddit.com/r/gamedev/comments/13bhnv7/): developers describe storytelling through exploration and gameplay as well as conventional dialogue and cutscenes.
- [LudoNarraCon panel on story and player choice](https://www.youtube.com/watch?v=I-8LXyZOt58): narrative designers discuss how to make choices clear, emotionally engaging and structurally consequential.
- [Making choices matter](https://www.youtube.com/watch?v=gHIBzdVpfNw): narrative design discussion emphasizes legible stakes and consequences.

### Visual quality and mobile performance
- [Journey to smooth mobile performance](https://www.reddit.com/r/Unity3D/comments/1nx6y62/): a developer describes choosing texture resolution by camera distance and visual importance, then measuring compression, lightmaps, mesh and audio budgets.
- [URP performance discussion](https://www.reddit.com/r/Unity3D/comments/18e0yrx/): contributors recommend profiling on physical devices, streaming large environments, reducing unique materials, atlasing, LODs and baked lighting.
- [Mobile batching discussion](https://www.reddit.com/r/Unity3D/comments/1d45vrq/): developers caution that SRP Batcher and Dynamic Batching comparisons are workload-dependent.
- [URP vs Built-in experiences](https://www.reddit.com/r/Unity3D/comments/12o5qzw/): developers report that results depend on project content and correct material conversion.

### Decisions translated into acceptance criteria
1. Movement tuning must be measured by acceleration, stopping distance, turn response, jump apex/fall time, air steering and landing recovery—not judged from code constants alone.
2. Narrative choices must alter a named later state: dialogue, squad availability, mission route, evidence interpretation or ending eligibility.
3. Echo Traces must reward investigation with verifiable clues, contradictions or tactical information; exposition alone is not sufficient.
4. Texture tiers must follow on-screen importance and distance. Hero character/weapon assets get more detail than distant foliage, while Android compression, mipmaps and memory budgets are explicit.
5. Rendering optimizations must be measured on target devices using frame time, memory, draw calls, overdraw and thermal state. No blanket setting is accepted solely because a forum post recommends it.

These are design hypotheses drawn from public discussion, not claims that the referenced advice is universally correct.
