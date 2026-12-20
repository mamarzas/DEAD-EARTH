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


---

## Expanded community reading log — ten observations per discipline

The following points are paraphrases of individual public user replies and developer comments. They are hypotheses for design and test planning, not universal rules.

### Character movement and jump — 10 observations
1. Coyote time makes edge jumps forgiving without removing skill ([controller design](https://www.reddit.com/r/Unity3D/comments/1oq1thf/)).
2. Air control should exist, but its strength should be tuned to the intended genre ([controller design](https://www.reddit.com/r/Unity3D/comments/1oq1thf/)).
3. Letting gameplay interrupt animation can make controls feel responsive ([controller design](https://www.reddit.com/r/Unity3D/comments/1oq1thf/)).
4. Acceleration and deceleration are preferable to snapping directly to target speed ([smooth movement](https://www.reddit.com/r/Unity3D/comments/1ymcd2l/)).
5. Turn damping and blend trees driven by actual speed help avoid robotic direction changes ([smooth movement](https://www.reddit.com/r/Unity3D/comments/1ymcd2l/)).
6. Basic MoveTowards smoothing can still feel stiff; acceleration curves deserve separate tuning ([momentum controller](https://www.reddit.com/r/Unity3D/comments/1nn2d86/)).
7. Momentum should be preserved when the game intends a weighty movement style ([momentum controller](https://www.reddit.com/r/Unity3D/comments/1nn2d86/)).
8. Gravity should create a readable falling arc rather than a floaty or heavy drop ([gravity feedback](https://www.reddit.com/r/Unity3D/comments/ffmp1e/)).
9. CharacterController is valued for stairs/slopes and direct velocity control ([controller tradeoffs](https://www.reddit.com/r/Unity3D/comments/1r8s7vf/)).
10. Ceiling collisions and runtime collider changes still need explicit edge-case handling ([controller tradeoffs](https://www.reddit.com/r/Unity3D/comments/1r8s7vf/)).

### Narrative and player agency — 10 observations
1. A meaningful binary choice multiplies future outcome combinations quickly ([branching narrative](https://www.reddit.com/r/gamedev/comments/1pztasw/)).
2. Large independent branches become difficult to write and keep internally consistent ([branching narrative](https://www.reddit.com/r/gamedev/comments/1pztasw/)).
3. Some developers collapse branches later to control scope, but still track the player's prior decisions ([branching narrative](https://www.reddit.com/r/gamedev/comments/1pztasw/)).
4. Introduce a choice early enough to show the player the game is listening ([choice writing](https://www.reddit.com/r/gamedesign/comments/zq2o3h/)).
5. Pay off an early choice soon; delayed consequences with no acknowledgement can break trust ([choice writing](https://www.reddit.com/r/gamedesign/comments/zq2o3h/)).
6. Give a choice context and stakes before asking the player to decide ([choice writing](https://www.reddit.com/r/gamedesign/comments/zq2o3h/)).
7. Keep major branch points deliberate and use smaller decisions to create ownership without multiplying whole campaigns ([choice writing](https://www.reddit.com/r/gamedesign/comments/zq2o3h/)).
8. Fixed story beats can coexist with agency if the game is honest about where the player can influence events ([fixed beats](https://www.reddit.com/r/gamedev/comments/1sgio1s/)).
9. Players may value changes to relationships, resources, conversations and mission preparation even when the broad story arc stays authored ([agency discussion](https://www.reddit.com/r/gamedesign/comments/1vrkpq6/)).
10. Gameplay exploration can carry narrative information rather than making every revelation a cutscene ([solo narrative discussion](https://www.reddit.com/r/gamedev/comments/13bhnv7/)).

### Enemy AI and stealth — 10 observations
1. Short-term memory such as last-seen position and suspicion makes simple AI feel more coherent ([AI discussion](https://www.reddit.com/r/Unity3D/comments/1s4zfqz/)).
2. Utility scores can compare investigating, searching, calling backup and returning to patrol ([AI discussion](https://www.reddit.com/r/Unity3D/comments/1s4zfqz/)).
3. A state machine can own high-level intent while a behavior tree handles the details ([AI discussion](https://www.reddit.com/r/Unity3D/comments/1s4zfqz/)).
4. Investigating a sound should include looking around, not just running to a coordinate ([AI discussion](https://www.reddit.com/r/Unity3D/comments/1s4zfqz/)).
5. A search can visit a small number of nearby points before returning to patrol ([AI discussion](https://www.reddit.com/r/Unity3D/comments/1s4zfqz/)).
6. Visual detection should generally outrank a weak or old sound stimulus ([AI discussion](https://www.reddit.com/r/Unity3D/comments/1s4zfqz/)).
7. A patrol guard should have a reason to abandon a chase when it strays too far from its post ([AI discussion](https://www.reddit.com/r/Unity3D/comments/1s4zfqz/)).
8. Predictability is valuable in stealth because players need to understand when they are safe ([AI discussion](https://www.reddit.com/r/Unity3D/comments/1s4zfqz/)).
9. Randomness should be constrained by readable rules rather than making enemies arbitrarily unpredictable ([AI discussion](https://www.reddit.com/r/Unity3D/comments/1s4zfqz/)).
10. A scoped FSM with a little fuzzy scoring may be more appropriate than introducing a full GOAP system prematurely ([AI discussion](https://www.reddit.com/r/Unity3D/comments/1s4zfqz/)).

### Mobile controls and HUD — 10 observations
1. Some players prefer direct on-screen buttons; others find a console-style overlay clunky on a phone ([mobile buttons](https://www.reddit.com/r/AndroidGaming/comments/vg0ufx)).
2. Thumb occlusion makes button placement and opacity important ([mobile buttons](https://www.reddit.com/r/AndroidGaming/comments/vg0ufx)).
3. Too many buttons reduce the visible play area ([mobile buttons](https://www.reddit.com/r/AndroidGaming/comments/vg0ufx)).
4. Gestures can exploit touch strengths, but they must remain discoverable ([mobile buttons](https://www.reddit.com/r/AndroidGaming/comments/vg0ufx)).
5. Floating movement controls can avoid forcing the thumb to find a fixed joystick ([Afterplace feedback](https://www.reddit.com/r/gamedev/comments/ea9i7f)).
6. Players benefit from visual feedback showing where their thumb is controlling the stick ([Afterplace feedback](https://www.reddit.com/r/gamedev/comments/ea9i7f)).
7. Control schemes should be evaluated against the actual game rather than adding many options without a clear need ([control options](https://www.reddit.com/r/gamedev/comments/t4zimt)).
8. Multi-touch ownership must be explicit so joystick, aim and action buttons do not steal each other's fingers ([multi-touch issue](https://www.reddit.com/r/Unity3D/comments/tqmvob)).
9. UI raycasts and look deltas must not both consume the same finger movement ([touchscreen delta](https://www.reddit.com/r/Unity3D/comments/zhedrb)).
10. Larger hit areas, thumb-zone placement, adjustable opacity and real-device testing improve accessibility and reliability ([mobile control feedback](https://www.reddit.com/r/godot/comments/1xpusxi)).

### Combat feedback and weapon feel — 10 observations
1. Recoil can communicate weapon power, but it should differ by weapon class ([recoil discussion](https://www.reddit.com/r/Unity3D/comments/198twp4)).
2. Better layered weapon audio can improve perceived impact more than extreme camera shake ([recoil discussion](https://www.reddit.com/r/Unity3D/comments/198twp4)).
3. Some players prefer recoil without camera shake to avoid dizziness ([recoil discussion](https://www.reddit.com/r/Unity3D/comments/198twp4)).
4. Camera shake should be optional for players sensitive to motion ([recoil discussion](https://www.reddit.com/r/Unity3D/comments/198twp4)).
5. A hit reaction animation helps enemies communicate damage ([damage feedback](https://www.reddit.com/r/Unity3D/comments/dd7k7h)).
6. Hit sounds should be distinct from the weapon's firing sound ([damage feedback](https://www.reddit.com/r/Unity3D/comments/dd7k7h)).
7. Small hitstop, particles and restrained camera movement can reinforce a confirmed hit ([impact feedback](https://www.reddit.com/r/Unity3D/comments/1i584z3)).
8. Sound, VFX and animation should work together rather than relying on one oversized effect ([combat juice](https://www.reddit.com/r/Unity3D/comments/oeblqr)).
9. Screen shake is more convincing for a blast or rumble than as a universal response to every contact ([screen shake discussion](https://www.reddit.com/r/Unity3D/comments/o9i8oa)).
10. Weapon animation, sound and the way a shot impacts the world all contribute to the perceived weapon quality ([weapon feedback](https://www.reddit.com/r/Unity3D/comments/wnlh81)).

### Textures, rendering and mobile performance — 10 observations
1. Hero objects near the camera can justify higher texture resolution than distant props ([mobile performance](https://www.reddit.com/r/Unity3D/comments/1nx6y62/)).
2. Texture compression can reduce VRAM pressure and should not be disabled blindly ([compression discussion](https://www.reddit.com/r/Unity3D/comments/1g5dw3m)).
3. Texture atlases need mipmap-aware padding/limits; disabling mipmaps globally is not a sound fix ([mipmap discussion](https://www.reddit.com/r/Unity3D/comments/1m8a64b)).
4. Texture arrays can be a better fit than atlases for some repeating material sets ([mipmap discussion](https://www.reddit.com/r/Unity3D/comments/1m8a64b)).
5. Material reuse and draw-call reduction can matter more than raw triangle count in some scenes ([URP performance](https://www.reddit.com/r/Unity3D/comments/18e0yrx/)).
6. Splitting a large world into streamed chunks can avoid loading everything at once ([URP performance](https://www.reddit.com/r/Unity3D/comments/18e0yrx/)).
7. Baked lighting and selective shadows are worth measuring on target hardware ([URP performance](https://www.reddit.com/r/Unity3D/comments/18e0yrx/)).
8. SRP Batcher and Dynamic Batching are workload-dependent; compare frame times, not assumptions ([batching discussion](https://www.reddit.com/r/Unity3D/comments/1d45vrq/)).
9. URP versus Built-in results depend on project materials and content ([pipeline discussion](https://www.reddit.com/r/Unity3D/comments/12o5qzw/)).
10. Profile the actual phone: editor FPS and generic optimization tips are not reliable substitutes for frame-time, memory and thermal captures ([mobile performance](https://www.reddit.com/r/Unity3D/comments/1nx6y62/)).
