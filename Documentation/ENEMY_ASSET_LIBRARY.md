# DEAD-EARTH — Curated enemy character asset intake

## Why this collection

The canonical Unity project currently reads its runtime character meshes through `FieldModels`, which parses a deliberately restricted GLB-derived `.bytes` format. A random third-party GLB is **not** automatically compatible with that parser, and simply placing it in `Resources/Models` would silently fall back to a procedural capsule. Therefore new source models are staged separately first.

The acquisition workflow vendors 20 CC0 GLB sources from the upstream Shooter Asset Library:
- 16 enemy/creature models: frog, rat, two snakes, spider, wasp, bat, dragon, skeleton, slime, alien, demon, ninja, orc, yeti and pink blob.
- 4 humanoid/robot bases: hostile, hazmat, soldier and robot.

Upstream repository: https://github.com/Touhid-HZ/shooter-asset-library  
Upstream license declaration: CC0 1.0; the downloaded `LICENSE` and `ATTRIBUTION.md` are retained beside the models. The source library states that its catalog aggregates assets by Kenney and Quaternius. Check the per-pack attribution and original creator notices before shipping a final build.

## Run

After this workflow is merged into `main`, open **Actions → Acquire curated CC0 enemy character assets → Run workflow**. The workflow validates each GLB header, records byte size and SHA-256, and opens a review PR. It does not overwrite existing Unity assets or merge its own PR.

## Integration plan (required before gameplay use)

1. Inspect each GLB in Blender and Unity; reject malformed, unsuitable or visually inconsistent models.
2. Determine whether each model has a skeleton, skin weights and usable clips. Do not infer rig/animation support from the file extension.
3. Convert/normalize scale, forward axis, origin and humanoid bone mapping; preserve source files unchanged.
4. Create Unity prefabs and retarget animation clips to the project's actor animation contract.
5. Add outfit/material variants as separate material sets or modular meshes. Keep shared atlases and a small number of material slots for Android.
6. Generate LODs, configure GPU instancing where appropriate, disable unnecessary shadows on distant actors, and profile memory/draw calls on a low-end Android device.
7. Wire prefabs to the enemy archetype catalog only after prefab, animation, NavMesh and hitbox tests pass.

## Visual direction warning

The source collection is stylized/low-poly and intentionally diverse. It is useful for prototyping creature silhouettes and enemy archetypes, but it is **not** a ready-made photorealistic military wardrobe pack. Avoid mixing all 20 indiscriminately in the cinematic Chapter 01 slice. Prefer a coherent subset, then build several outfit/material variants from compatible humanoid bases.

## Current status

- [x] Source selection and upstream CC0 declaration reviewed.
- [x] Automated intake workflow prepared.
- [ ] Binary GLBs downloaded into this repository (workflow must run after merge).
- [ ] Unity Editor import and rig/animation inspection.
- [ ] Outfit customization and prefab generation.
- [ ] Gameplay integration and Android performance/visual QA.

Never label a model "Unity-ready" or "animated" until those checks have passed.
