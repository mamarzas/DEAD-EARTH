# Reality Imperfection Layer

## Goal

Add convincing physical irregularity to DEAD-EARTH surfaces without increasing mesh density or creating per-object runtime simulation. The system combines editor-baked vertex masks, a single URP material shader, and a small global weather publisher.

The first implementation is deliberately additive. Existing materials, meshes, terrain authoring, weather presentation and character systems remain intact. The new shader is opt-in and does not replace existing materials automatically.

## Implemented components

### 1. Non-destructive vertex-mask baker

Editor command:

`DEAD-EARTH > Art > Bake Reality Imperfection Masks`

Select objects with readable `MeshFilter` meshes. The baker clones each source mesh into `Assets/Generated/RealityImperfection/Meshes`, writes vertex colors to the clone, and assigns the clone to the selected MeshFilter. The source mesh asset is not edited.

Vertex color channel contract:

| Channel | Meaning | Bake heuristic |
| --- | --- | --- |
| R | Grime / lower-wall and crease accumulation | Local-height falloff, vertex crease estimate and deterministic variation |
| G | Moss propensity | Lower areas, vertical exposure and deterministic variation |
| B | Edge wear | Disagreement between incident triangle normals and vertex normal |
| A | Water receptivity | Upward-facing surface mask |

These are authoring masks, not a claim that mesh topology can infer every physical cause. In particular, A identifies surfaces that can retain water; it does not detect concave basins. Artists should refine the mask on actual depressions and horizontal ledges with a vertex-paint workflow. Rust around bolts can use the R channel with an oxide-colored material instance.

### 2. Runtime material

Shader: `DeadEarth/RealityImperfectionLit`

Enable **Use Baked Vertex Masks** on a material only after its mesh has been processed by the baker. It defaults off so an unbaked mesh with missing vertex-color data does not receive full-strength masks. For foliage, use the alpha channel as the wind stiffness mask and enable Vegetation Wind Mode.

The shader combines:
- per-object deterministic albedo variation;
- lower-surface grime;
- dampness-weighted moss tint;
- edge-wear tint;
- rain and wetness response, including darkening and higher smoothness;
- water-receptivity response on upward-facing surfaces;
- optional low-amplitude vegetation sway.

The shader uses the existing URP lighting path and has Forward, ShadowCaster and DepthOnly passes. It does not use tessellation, geometry shaders, GrabPass, screen-space refraction, runtime render textures or per-object material instantiation.

The packed ORM input uses R=occlusion, G=roughness, B=metallic when `Use Packed ORM` is enabled. Keep texture tiling consistent across material inputs.

### 3. Global weather bridge

Add one `RealityImperfectionController` to the active world scene. The authoritative weather system can call:

```csharp
controller.SetWeather(rain01, wetness01, wind01, windDirection);
```

All inputs are clamped to 0..1. The controller writes four global shader values once per weather change. It does not search for renderers or update materials every frame. Shader time drives the optional plant sway.

The repository currently has day/night and actor-local surface sampling, but no single authoritative world-weather provider. This bridge therefore exposes the integration contract without inventing a second weather authority. When the existing weather owner is identified, it should call this API. Actor-local NeuroBody climate remains a separate character input.

## Mobile performance policy

- Bake geometry masks before runtime; no runtime mesh subdivision or mask generation.
- Use one shared material per surface family and GPU instancing where compatible.
- Keep albedo/normal/ORM maps at appropriate resolution; prefer 1K or lower for common environment materials and atlas small props.
- Keep vegetation sway disabled on rigid props. Enable it only on foliage materials and use the vertex alpha channel as the wind stiffness mask in that mode.
- Avoid real-time puddle reflection and planar reflection for this layer. Puddle appearance is a local albedo/smoothness response, not a reflection camera.
- Use baked decals or vertex masks for persistent rust, dirt and moss. Reserve dynamic decals for a small number of nearby hero interactions.
- Do not put this shader on every material by default. Apply it to representative Red Bay material families and profile draw calls, overdraw and shader variants on target hardware.

## Current limitations and next authoring pass

- The baker operates on readable MeshFilter meshes. It does not rewrite skinned meshes, terrain alphamaps, imported source files or prefab source assets.
- The initial edge-wear estimate is based on triangle-normal discontinuity. It is not a full curvature or damage simulation.
- Water receptivity is an upward-normal heuristic. Concave puddle placement still needs hand-painted masks or authored decals.
- Moss is a dampness-weighted material response, not a biological growth simulation.
- The vegetation sway is a lightweight vertex displacement. It is not a wind solver and does not model branch hierarchy.
- No third-party texture pack is bundled. Existing or properly licensed Poly Haven / ambientCG / Material Maker assets can be assigned to the shader inputs; source licenses and attribution must be retained.

## Validation

The repository validation workflow checks source contracts and shader budget guards. It does not compile URP shaders or visually inspect the material in a rendered scene. Runtime visual quality, GPU cost and target-device performance remain unverified until measured on representative hardware.
