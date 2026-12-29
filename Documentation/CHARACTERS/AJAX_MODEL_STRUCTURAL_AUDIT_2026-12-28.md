# Ajax Model Structural Audit — 2026-12-28

## Scope and evidence

This audit is based on the exact source photographs and the two existing GLB candidates committed in Git LFS. GitHub Actions asset-ingestion run 52285911732 completed successfully, including binary download, Khronos validation, the Python structural inspection, SHA-256 checks and the Git LFS commit.

It does **not** certify visual similarity to every tattoo/pouch, skin deformation quality, Unity importer behavior, or Android runtime performance.

## Source images

Three independent views were committed as original JPEG bytes:
- Ajax_Reference_Front.jpg — 1153×1536, 187,556 bytes.
- Ajax_Reference_Back.jpg — 1152×1536, 181,674 bytes.
- Ajax_Reference_Profile.jpg — 1152×1536, 125,546 bytes.

All three files passed decode verification and their SHA-256 values match the original attachment bytes recorded in ReferenceManifest.json. The four-panel contact sheet is QA-only; it repeats a profile view and is not four independent orthogonal captures.

## Model inventory

| Metric | Original Tripo source | Existing rigged candidate |
|---|---:|---:|
| GLB bytes | 26,971,584 | 32,089,656 |
| Position accessors | 155,476 | 155,476 |
| Triangles | 291,194 | 291,194 |
| Skins | 0 | 1 |
| Joints | 0 | 24 |
| Animation clips | 0 | 1 |
| Materials | 1 | 1 |
| Textures / embedded images | 3 / 3 | 3 / 3 |
| Draw calls reported by validator | 1 | 1 |
| UV sets | 1 | 1 |
| Maximum skin influences | 0 | 4 |
| Morph targets | none | none |

The rigging output retained the original vertex-accessor count and triangle count; there is no evidence of a polygon reduction between these two exports.

The rigged candidate's sole clip is Armature|Casual_Walk|baselayer with 66 channels and 66 samplers. It contains no named finger joints. The 24 joint names are:

Hips, Spine02, Spine01, Spine, neck, Head, head_end, headfront, LeftShoulder, LeftArm, LeftForeArm, LeftHand, RightShoulder, RightArm, RightForeArm, RightHand, LeftUpLeg, LeftLeg, LeftFoot, LeftToeBase, RightUpLeg, RightLeg, RightFoot, RightToeBase.

The skin declares no skeleton root index; the validator's common-ancestor analysis identifies Hips as the common ancestor of the listed joints. Exact hierarchy and parent transforms are preserved in AjaxAssetIntakeValidation.json.

## Geometry and scale review

The rigged mesh POSITION accessor range is:
- min = [-0.19610569, 0.0, -0.38400859]
- max = [0.19610564, 1.71000028, 0.38400853]

The geometry therefore spans approximately 1.710 m on glTF's Y axis, 0.392 m on X and 0.768 m on Z **before evaluating the skinned-node transform chain**. These values support the recorded 1.71 m character height in local mesh coordinates.

The GLB hierarchy places the skinned mesh node char1 (index 24, identity local transform) beneath Armature (index 25, scale [0.01, 0.01, 0.01]). Khronos emits one warning:

NODE_SKINNED_MESH_NON_ROOT — “Node with a skinned mesh is not root. Parent transforms will not affect a skinned mesh.”

This is the most important unresolved import risk. The raw POSITION bounds suggest metre-scale geometry, while the parent Armature carries a 0.01 scale. The warning means this parent transform cannot be assumed to affect the skinned renderer. Do not blindly multiply or divide the mesh by 100, and do not rewrite bind poses. The Unity candidate builder measures the instantiated SkinnedMeshRenderer world-space bounds and stops unless height falls inside 1.35–2.15 m. Actual bounds, avatar bone transforms and skin deformation must be observed in Unity before deciding whether a corrective transform is required.

## Materials and texture payload

The rigged GLB embeds three 4096×4096 images:
- Normal map: PNG, 12,842,413 bytes.
- Base colour: JPEG, 3,157,137 bytes.
- ORM: JPEG, 1,877,929 bytes.

One material references base-colour, metallic/roughness and normal textures and is double-sided. The importer must preserve texture references and channel semantics; verify colour-space and normal-map import settings in Unity. Four-k texture assets may be expensive on Android, but no texture downsampling or mobile LOD is authorized by the current Ajax appearance lock. Profile memory and GPU bandwidth before any optimization proposal.

## Khronos validation

- Original source GLB: 0 errors, 0 warnings, 4 non-blocking hints.
- Rigged candidate GLB: 0 errors, 1 warning, 0 infos.

Both reports are stored next to the source models under ArtSource/Ajax/Models/. The sole rigged-model warning is documented above and is not suppressed.

## Runtime integration work committed

The branch updates Assets/Editor/AjaxRiggedCandidateTools.cs so the existing Editor workflow accepts the staged glTFast GLB ScriptedImporter asset, as well as a reviewed FBX/ModelImporter asset.

The separate candidate builder:
1. Uses the project's glTFast 6.21.0 importer path; it does not add a competing runtime GLB parser.
2. Requires an Animator and a valid Avatar. If glTFast does not provide a valid Avatar, it attempts a Generic Avatar using the imported hierarchy. It does not falsely label a Generic Avatar as Humanoid.
3. Resolves semantic anatomy using ActorAnatomyRig, with the actual Spine02 joint name added as a chest alias. It requires at least 90% of the 17 core humanoid landmarks and a resolvable right hand.
4. Inspects each SkinnedMeshRenderer, mesh, submeshes, bone references, bind poses, POSITION/NORMAL/UV0 attributes, skin-weight indices and per-vertex normalization (tolerance ±0.03), materials, triangle counts and world-space bounds.
5. Requires the imported walk clip and creates a separate constant rest-pose Idle clip plus an Animator Controller with exact Idle and Walk states; Idle is the default. Root motion remains disabled pending movement-owner QA.
6. Adds a WeaponMount transform beneath the resolved right hand.
7. Writes only the separate source and candidate prefabs. The current live Assets/Prefabs/Player/Ajax.prefab is read-only and remains the rollback asset.

The C# helper and anatomy alias are committed, but have **not** been executed inside Unity Editor. Therefore the GLB is staged in the Unity project, not yet imported into a verified Unity prefab.

## Remaining production gates

- Actual Unity glTFast import and generated sub-assets.
- Whether the imported Animator has a valid Humanoid or Generic Avatar.
- Actual SkinnedMeshRenderer height and 0.01 parent-scale behavior.
- Playable Idle/Walk states and correct interaction with FieldActor's state resolver.
- Visual front/back/profile inspection of face, heart tattoo, forearm tattoos, camouflage, straps and pouches.
- Deformation review at shoulders, elbows, wrists, hips, knees and ankles; no finger-joint articulation is present in this 24-joint source.
- Weapon mount grip and orientation.
- PlayMode regression tests and an Android development build/device profile.
- Any proposed texture, mesh or LOD optimization needs a separate appearance-fidelity approval.

Until these gates pass, AjaxRigged remains a **validated GLB candidate**, not the active production character.
