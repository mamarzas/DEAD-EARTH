# Ajax — production animation, visual sampling and rig implementation

Date: 2026-12-29  
Target: Unity 6000.7.1f1 / URP 17.7.0 / Android / offline  
Source branch: `feature/ajax-production-animation-2026-12-29`

## Implemented in this branch

1. **Bounded animation-rate mathematics** lives in
   `Assets/Scripts/Characters/CharacterAnimationTuning.cs` and is consumed every
   Animator frame by `FieldActor`. Playback speed is no longer recalculated only
   on state entry.
2. **Weapon-aware clip routing** prevents pistol aim/fire/reload poses from being
   used while a primary rifle is equipped. The currently staged public CC0
   library contains pistol handling, not a verified rifle stance. Rifle action
   states therefore use a neutral locomotion/idle fallback until a proper rifle
   animation set is acquired and validated.
3. **Humanoid Avatar construction** is attempted from the exact 24 named Ajax
   joints before the truthful Generic fallback. The verified source chain is
   `Hips → Spine02 → Spine01 → Spine → neck`; it maps to Mecanim
   `Hips / Spine / Chest / UpperChest / Neck` in that order. The Generic
   fallback applies the same Ajax-only semantic correction in
   `ActorAnatomyRig`, so procedural torso channels do not invert upper/lower
   spine semantics. The source has no finger joints; no synthetic finger
   deformation is claimed.
4. **CC0 motion-source intake** acquired the Quaternius Universal Animation
   Library Standard FBX using a pinned archive SHA-256 and source-side CC0
   evidence. The 23,754,684-byte FBX is in Git LFS under
   `AssetStaging/CharacterAnimations/Quaternius/`, with a manifest and
   upstream licence/readme evidence. Its status is
   `STAGED_QUARANTINED_NOT_IMPORTED_NOT_RUNTIME`.
5. **Editor retarget pipeline** is implemented in
   `Assets/Editor/AjaxAnimationLibraryTools.cs`. It imports the FBX as a
   Humanoid source, strips exporter armature/baselayer take labels before
   resolving animation names, selects 18 states, creates a separate
   `AjaxProduction.controller`, and updates only the non-active
   `AjaxRigged.prefab`. Takeoff, airborne fall and landing are mapped to
   `Jump_Start`, `Jump_Loop` and `Jump_Land`; pistol aim uses
   `Pistol_Aim_Neutral` rather than an arbitrary up/down aim clip. The live
   `Assets/Prefabs/Player/Ajax.prefab` is never written by this tool.
6. **Texture sampling profile** is integrated into the Ajax spawn path. It sets
   per-texture runtime filter mode and anisotropy for oblique camouflage, vest,
   pouch and boot surfaces, plus an explicit skinning quality policy. It does
   not alter source pixels, material albedo, UVs, global QualitySettings or
   shared project render settings. Five Unity EditMode tests cover Low/Balanced/
   High sampling, global quality immutability, skinning policy and null safety.
7. **Procedural gait blend** reduces the pre-existing procedural limb swing when
   a Humanoid Animator has authored Walk/Run states. It preserves low-amplitude
   procedural balance, breathing, impact, injury, carried-load and narrative
   secondary motion rather than running two full locomotion cycles at once.

## Ajax Animator state map

| Ajax state | Quaternius UAL1 source take | Playback contract |
|---|---|---|
| Idle | `Idle_Loop` | Loop |
| Walk | `Walk_Loop` | Loop |
| Run | `Jog_Fwd_Loop` | Loop |
| Sprint | `Sprint_Loop` | Loop |
| Stalk | `Crouch_Fwd_Loop` | Loop |
| Crouch / Low | `Crouch_Idle_Loop` | Loop; shared crouched idle |
| Jump | `Jump_Start` | One-shot takeoff |
| Fall | `Jump_Loop` | Loop while airborne |
| Land | `Jump_Land` | One-shot landing |
| Aim | `Pistol_Aim_Neutral` | Loop/hold |
| Fire | `Pistol_Shoot` | One-shot |
| Reload | `Pistol_Reload` | One-shot |
| Hit | `Hit_Chest` | One-shot |
| Death | `Death01` | One-shot |
| Pickup | `PickUp_Table` | One-shot |
| Use | `Interact` | One-shot |
| Roll | `Roll` | One-shot |

The FBX importer can expose take labels such as `Armature|Walk_Loop|baselayer`.
The retarget tool strips the exporter prefix and terminal `baselayer` token
before deterministic name matching. It intentionally does not choose an
arbitrary `Pistol_Aim_Up` or `Pistol_Aim_Down` clip for normal aiming. There
is no verified rifle stance in this UAL1 clip set, so primary-rifle aim/fire/
reload remain neutral fallbacks until a rifle-authored set is integrated.

## Visual identity, colour, sharpness and texture policy

Ajax is a grounded contemporary military survivor, not a stylized colour-graded hero. The
approved authored look remains the source of truth:

- **Palette:** preserve the existing olive camouflage, dark/neutral tactical equipment,
  natural skin pigmentation, tattoo ink and all asymmetrical markings. No global
  `BaseColor` tint, forced saturation, mirrored colour correction or texture repaint is
  applied by the runtime quality profile.
- **Brightness/exposure:** remain owned by the project's physical URP lighting and
  exposure policy. The Ajax profile does not raise albedo brightness to compensate for
  an uncalibrated scene light; that would wash out skin, camo and equipment together.
- **Sharpness:** use the imported 4K source maps with trilinear mip filtering and
  per-texture anisotropy 4x/8x in Balanced/High tiers. `mipMapBias=0` is intentional:
  a negative bias can make the 4K camo look sharper in a still frame while producing
  temporal shimmer/aliasing during motion on Android.
- **PBR detail:** base colour, tangent-space normal and packed ORM textures remain
  intact. No lossy downscale, UV rewrite, remesh, texture bake or material-slot merge is
  performed by this pipeline.
- **Human skin:** the repository's existing SkinSSS shader supports pore micro-normal,
  natural redness/blemish masks, roughness variation and thin-tissue backscatter. Its
  environment binder already consumes wetness/temperature using MaterialPropertyBlocks.
  Ajax is currently one mixed skin/cloth/equipment material, so assigning SkinSSS to
  the whole slot would put subsurface scattering and skin microdetail on the uniform
  and tactical gear. Ajax SSS remains blocked until a verified skin-region mask or
  material separation exists.

## Calibrated equations

### Animator cadence

```
r = clamp(max(v_ground, 0) / v_reference, r_min, r_max)
r_min = 0.55
r_max = 1.55
```

| State | Initial reference speed |
|---|---:|
| Walk | 2.20 m/s |
| Run / jog | 3.80 m/s |
| Sprint | 5.00 m/s |
| Crouched stalk | 1.35 m/s |

These are explicit initial calibration anchors, not measured clip velocities.
They must be recalibrated from Unity root/bone displacement and actual
`ThirdPersonExplorer.GroundSpeed` recordings during PlayMode QA.

### Procedural/authored motion blend

```
w_overlay = 0.18, when an authored Animator Walk or Run state is available
w_overlay = 1.00, otherwise

leg_swing = lerp(walk_leg_swing, run_leg_swing, run_weight)
            * normalized_ground_speed * w_overlay
```

The 0.18 factor is a conservative secondary-motion starting point. It is
deliberately exposed in the `ActorEmbodiment` inspector and must be tuned with
side-by-side in-engine animation captures.

### Texture sampling tiers

| Runtime quality index | Filter | Anisotropy |
|---|---|---:|
| 0 — Low | Bilinear | 2x |
| 1 — Balanced | Trilinear | 4x |
| 2+ — High | Trilinear | 8x |

The profile leaves mip generation, sRGB/linear interpretation, PBR channel
packing, material colour, texture compression and global render-pipeline
settings to the native glTFast/Unity import contract. It warns if a texture has
no mip chain. Per-texture anisotropy is effective only when the project quality
setting is **Per Texture** (`QualitySettings.anisotropicFiltering =
AnisotropicFiltering.Enable`). A globally disabled or forced-on mode is
reported but never changed by the character script; this prevents an Ajax-only
component from silently changing sampling policy for the whole game. It does
not pretend to repair missing mipmaps or split mixed material regions.

## Required production gates still open

- Unity Editor 6000.7.1f1 import of AjaxRigged GLB and CC0 FBX.
- Confirm `Avatar.isValid && Avatar.isHuman`; verify the exact source-name map.
- Resolve or prove harmless the documented 0.01 Armature scale and
  `NODE_SKINNED_MESH_NON_ROOT` warning using Unity SkinnedMeshRenderer world
  bounds and bind-pose inspection.
- Build and visually inspect `AjaxRigged.prefab`,
  `AjaxRiggedCandidate.prefab` and `AjaxProduction.controller`.
- Check loop seams, pelvis travel, foot sliding, A/T-pose alignment, wrist
  rotation and weapon-to-hand alignment for pistol and rifle loadouts.
- The GLB currently exposes one shared PBR material for the whole character.
  Skin SSS cannot be safely assigned to face/body alone until skin, cloth and
  equipment are separated by material IDs or an authored mask. Do not blanket
  apply the skin shader to this mixed atlas.
- Facial animation/blend shapes, finger joints, a validated rifle animation
  set, motion-matching, hand/foot IK, dynamic cloth, visual identity review and
  mobile GPU/CPU profiling remain future acceptance gates.
- Run EditMode/PlayMode and Android IL2CPP tests on a licensed Unity runner.

## Validation boundary

The GitHub intake workflow successfully verified the CC0 archive SHA-256,
source evidence, FBX signature, byte count, ZIP CRC, staged LFS upload and
provenance manifest. That validates source acquisition only. The new
deterministic math, source-contract and Roslyn jobs validate code contracts and
C# syntax. On this Ajax PR, the Unity CI now fails closed if the Unity license
secret is absent rather than displaying a misleading green result while Editor
tests are skipped. None of the source-only results is a substitute for Unity
semantic compilation, Animator retarget playback, render comparison or Android
device profiling.

## Upstream tool and plugin evaluation

This work uses existing project tools first; no second animation runtime or parallel GLB parser was introduced.

| Tool / repository | Purpose | Decision for Ajax |
|---|---|---|
| Existing `com.unity.cloud.gltfast 6.21.0` | Native GLB skin/mesh/PBR import | Already installed; retained as the canonical Ajax importer. |
| Quaternius Universal Animation Library Standard (UAL1) | Retargetable humanoid motion clips | Adopted as a CC0 animation source only. The pinned source archive and FBX hashes are checked before import. The Standard file contains 43 animation takes; only the 18 validated game states are mapped to Ajax. |
| `needle-mirror/com.unity.animation.rigging` 1.4.1 | Animation C# Jobs, Two Bone IK, Multi-Aim, rig constraints | Reviewed, not yet added to the project. Its package targets Unity 6000.0 and adds a Burst dependency. It is the preferred next candidate for measured foot planting and weapon-hand IK, but adding it before the native Humanoid retarget and baseline PlayMode QA would add a second runtime deformation layer without verified ordering/performance. |
| `Unity-Technologies/animation-rigging-advanced-character-interaction` | Official advanced rigging/interactions samples | Reviewed as an implementation reference, not copied wholesale; it is a sample project rather than a drop-in package for the project's FieldActor/ActorEmbodiment lifecycle. |
| Existing `CharacterSkinSurfaceAssetBuilder` + `DeadEarth/Character/SkinSSS` | Tileable pores, micro-normal, natural redness/blemishes, roughness variation and thin-tissue SSS | Retained. Builder only targets explicitly named skin/flesh/epidermis slots. Ajax currently imports as one mixed material covering skin, clothing and equipment, so applying this shader to its single slot would corrupt camouflage, tactical gear and other surfaces. Material/ID separation or a verified skin mask is required before assigning Ajax SSS. |
| Existing `RealityImperfectionLit` | Environment dirt, moss, wear and wetness response | Not assigned to Ajax; its intended domain is environmental surfaces and vegetation. |

The Rigging package review is not a claim that IK is integrated. It remains a gated candidate for a later pass after the Editor-created Avatar and clip set are proven in Unity 6000.7.1f1.
