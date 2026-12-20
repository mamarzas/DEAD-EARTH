# DEAD-EARTH — Community Research and Design Decisions

Research snapshot: 20 December 2026. This is a synthesis of public developer/player discussions, not a vote or a substitute for profiling and playtesting. Community posts are anecdotal; technical changes must be measured on the target Android devices.

## Movement, jump and camera feel

1. [Help With 3D Character Controller Design](https://www.reddit.com/r/Unity3D/comments/1oq1thf/) — respondents emphasize coyote time, air control, animation cancellation for responsive controls, and optional traversal bursts.
2. [Smooth Third Person Movement](https://www.reddit.com/r/Unity3D/comments/1ymcd2l/) — damped turning, acceleration/deceleration and animation blend trees driven by actual speed are recommended over abrupt state snaps.
3. [How to make a momentum based character controller](https://www.reddit.com/r/Unity3D/comments/1nn2d86/) — the discussion distinguishes basic MoveTowards smoothing from more nuanced acceleration curves and momentum preservation.
4. [Just finished up my platformer character controller](https://www.reddit.com/r/Unity3D/comments/ffmp1e/) — feedback highlights gravity tuning and a convincing falling arc; too little gravity feels floaty, too much feels like sinking.
5. [Character Controller vs Rigidbody vs Else?](https://www.reddit.com/r/Unity3D/comments/1r8s7vf/) — developers note CharacterController strengths for slopes/stairs and predictable acceleration, while calling out ceiling and collider-shape edge cases.

**Decision for DEAD-EARTH:** retain CharacterController for predictable mobile tactical movement, but tune with measured acceleration curves, variable jump height, grounded/air control separation, reliable landing recovery, camera collision tests, and animation-state coverage. Avoid adding dash/parkour until the core walk/aim/crouch/jump loop is excellent.

## Narrative, player agency and mission structure

6. [Games written by 1 person?](https://www.reddit.com/r/gamedev/comments/13bhnv7/) — developers describe using exploration and gameplay as storytelling rather than relying only on cutscenes and dialogue.
7. [Balancing Storytelling in Games With Player Choice](https://www.youtube.com/watch?v=I-8LXyZOt58) — narrative designers discuss the specific challenge of making player choice legible and consequential.
8. [Making choices matter in videogames](https://www.youtube.com/watch?v=gHIBzdVpfNw) — narrative design discussion focuses on communicating stakes and making branches understandable to players.

**Decision for DEAD-EARTH:** every major choice must change at least one later dialogue, squad availability, mission route, evidence interpretation, or ending condition. Every Echo Trace needs a playable clue, a contradiction to test, and a consequence; exposition alone is not a mission objective. Keep character voices distinct and avoid explaining the conspiracy before the player has evidence.

## Mobile visuals, texture quality and performance

9. [Journey to smooth mobile performance](https://www.reddit.com/r/Unity3D/comments/1nx6y62/) — the author describes tiered texture resolution based on camera distance and visual importance, texture compression, lightmap budget, mesh complexity and audio voice limits.
10. [How to improve performance (URP)?](https://www.reddit.com/r/Unity3D/comments/18e0yrx/) — replies recommend profiling on device, splitting large worlds into streaming chunks, reducing unique materials, atlasing, baked lighting, LODs and selective shadows.
11. [Mobile optimization](https://www.reddit.com/r/Unity3D/comments/1d45vrq/) — developers caution that SRP Batcher and Dynamic Batching comparisons are workload-dependent; benchmark the actual scene rather than applying a universal rule.
12. [Is URP really better than the Standard Render Pipeline?](https://www.reddit.com/r/Unity3D/comments/12o5qzw/) — experience varies by project and material conversion quality; pipeline choice must be validated on the actual content.

**Decision for DEAD-EARTH:** preserve URP, use shared materials/atlases where they reduce state changes, keep hero character and weapon surfaces sharper than distant foliage, use platform texture compression and mipmaps for 3D assets, and set LOD/culling budgets from device captures. Do not blindly lower every texture to 128px or disable all shadows; use a quality ladder and visual comparison. Track frame time, memory, thermal state, draw calls, overdraw and audio voices on named devices.

## Engine guidance checked

- [Unity mobile asset optimization](https://unity.com/how-to/mobile-game-optimization-tips-part-1): texture dimensions/compression, mipmaps, read/write flags, mesh rig and blendshape stripping, atlasing and static batching.
- [Unity URP performance configuration for Unity 6.7](https://docs.unity.com/en-us/engine/6000.7/manual/render-pipelines/universal-render-pipeline/introduction/configure-for-better-performance): SRP Batcher, MSAA, additional lights, shadows, depth texture and mobile-specific tradeoffs.
- [Unity GPU optimization](https://unity.com/how-to/gpu-optimization): frame time is a better benchmark than FPS alone and batching reduces CPU-side render overhead.

## How this research is used

These observations become hypotheses and acceptance tests, not automatic design mandates. The project still needs structured playtests, input-device coverage, accessibility review, and Android profiling. No performance number or visual-quality claim is accepted without reproducible captures from the target build.
