#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using DeadEarth.Characters;
using DeadEarth.EditorTools;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadEarth.Editor
{
    /// <summary>
    /// Builds a separate Ajax candidate from either a Humanoid ModelImporter asset
    /// or the project's native glTFast ScriptedImporter output. Never modifies the live Ajax prefab.
    /// </summary>
    public static class AjaxRiggedCandidateTools
    {
        private const string GltfRiggedSourcePath = "Assets/ArtSource/Characters/Ajax/AjaxRigged.glb";
        private const string SourcePrefabPath = "Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab";
        private const string CandidatePrefabPath = "Assets/Prefabs/Player/Candidates/AjaxRiggedCandidate.prefab";
        private const string ControllerPath = "Assets/Animations/AjaxRigged.controller";
        private const string IdleClipPath = "Assets/Animations/AjaxRigged_Idle.anim";
        private const string GenericAvatarPath = "Assets/Animations/AjaxRigged_GenericAvatar.asset";
        private const string HumanoidAvatarPath = "Assets/Animations/AjaxRigged_HumanoidAvatar.asset";
        private const string ExistingPlayerPrefabPath = "Assets/Prefabs/Player/Ajax.prefab";
        private const float MinimumAnatomyCompleteness = 0.90f;
        private const float MinimumCharacterHeightMeters = 1.35f;
        private const float MaximumCharacterHeightMeters = 2.15f;

        public static bool LastBuildSucceeded { get; private set; }

        [MenuItem("DEAD-EARTH/Characters/Build Ajax Rigged Candidate From Selected Model")]
        public static void BuildCandidate()
        {
            LastBuildSucceeded = false;
            string modelPath = AssetDatabase.GetAssetPath(Selection.activeObject);
            if (string.IsNullOrEmpty(modelPath))
            {
                Debug.LogError("Select the staged AjaxRigged GLB or a reviewed rigged FBX in the Project window first.");
                return;
            }

            string extension = Path.GetExtension(modelPath);
            bool isGltfAsset = string.Equals(extension, ".glb", StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(extension, ".gltf", StringComparison.OrdinalIgnoreCase);
            ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;

            if (importer == null && !isGltfAsset)
            {
                Debug.LogError("The selected source is not a Unity ModelImporter model or glTFast GLB/glTF ScriptedImporter asset.");
                return;
            }
            if (isGltfAsset && !string.Equals(modelPath, GltfRiggedSourcePath, StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogError("For the canonical Ajax candidate, select exactly " + GltfRiggedSourcePath + ".");
                return;
            }

            if (!EditorDestructiveOperationGuard.Confirm(
                "Build a separate Ajax rig candidate. The selected ModelImporter settings (FBX only), the AjaxRigged source prefab, the candidate prefab and generated animation/avatar assets may be updated. The active Ajax prefab is read-only.",
                modelPath, SourcePrefabPath, CandidatePrefabPath, ControllerPath, IdleClipPath, GenericAvatarPath, HumanoidAvatarPath))
                return;

            if (importer != null && importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
            }

            AssetDatabase.ImportAsset(modelPath, ImportAssetOptions.ForceUpdate);
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (!modelAsset)
            {
                Debug.LogError("The selected asset did not expose a native Unity GameObject after import.");
                return;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(modelAsset) as GameObject;
            if (!instance) instance = UnityEngine.Object.Instantiate(modelAsset);
            GameObject playerContents = null;

            try
            {
                Animator animator = instance.GetComponentInChildren<Animator>(true);
                if (!animator)
                    throw new InvalidOperationException("The imported Ajax rig has no Animator. Check glTFast Animation Method = Mecanim and ensure the walk clip is imported.");

                bool generatedHumanoidAvatar = false;
                bool generatedGenericAvatar = false;

                // Prefer a real Mecanim Humanoid Avatar so Unity can retarget the
                // separately licensed CC0 animation library. The source GLB has 24
                // named body joints but no finger joints; missing fingers remain an
                // explicit limitation and are never fabricated.
                if (!animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                {
                    Avatar humanoidAvatar = BuildAjaxHumanoidAvatar(animator);
                    if (humanoidAvatar && humanoidAvatar.isValid && humanoidAvatar.isHuman)
                    {
                        humanoidAvatar.name = "AjaxRigged_HumanoidAvatar";
                        if (AssetDatabase.LoadAssetAtPath<Avatar>(HumanoidAvatarPath))
                            AssetDatabase.DeleteAsset(HumanoidAvatarPath);
                        AssetDatabase.CreateAsset(humanoidAvatar, HumanoidAvatarPath);
                        animator.avatar = AssetDatabase.LoadAssetAtPath<Avatar>(HumanoidAvatarPath);
                        generatedHumanoidAvatar = true;
                    }
                    else if (humanoidAvatar)
                    {
                        UnityEngine.Object.DestroyImmediate(humanoidAvatar);
                    }
                }

                // Keep a truthful Generic fallback if Unity cannot validate the
                // explicit body map. Never label a Generic Avatar as Humanoid.
                if (!animator.avatar || !animator.avatar.isValid)
                {
                    Avatar genericAvatar = AvatarBuilder.BuildGenericAvatar(animator.transform.root.gameObject, string.Empty);
                    if (!genericAvatar || !genericAvatar.isValid)
                        throw new InvalidOperationException("Unity could not construct a valid Generic Avatar from the imported glTFast hierarchy.");

                    genericAvatar.name = "AjaxRigged_GenericAvatar";
                    if (AssetDatabase.LoadAssetAtPath<Avatar>(GenericAvatarPath))
                        AssetDatabase.DeleteAsset(GenericAvatarPath);
                    AssetDatabase.CreateAsset(genericAvatar, GenericAvatarPath);
                    animator.avatar = AssetDatabase.LoadAssetAtPath<Avatar>(GenericAvatarPath);
                    generatedGenericAvatar = true;
                }

                if (!animator.avatar || !animator.avatar.isValid)
                    throw new InvalidOperationException("Ajax rig Avatar is invalid after Humanoid/Generic setup.");

                ActorAnatomyRig anatomy = ActorAnatomyRig.Build(
                    animator.transform, animator, ActorSpecies.Human, "Ajax");
                if (anatomy.Completeness < MinimumAnatomyCompleteness)
                    throw new InvalidOperationException(
                        "Ajax skeleton semantic mapping is below the acceptance gate. " +
                        anatomy.BuildReport() + "\nRequired: >= " +
                        (MinimumAnatomyCompleteness * 100f).ToString("0") + "% core anatomy.");

                Transform rightHand = anatomy.Get(ActorBone.RightHand);
                if (!rightHand)
                    throw new InvalidOperationException("Ajax rig has no resolvable right-hand bone; weapon attachment cannot be validated.");

                SkinnedMeshRenderer[] skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (skins.Length == 0)
                    throw new InvalidOperationException("No SkinnedMeshRenderer was found. The candidate must contain real skin weights, not only a bone hierarchy.");

                int triangles = 0;
                int materialSlots = 0;
                int validatedVertices = 0;
                float minY = float.PositiveInfinity;
                float maxY = float.NegativeInfinity;
                foreach (SkinnedMeshRenderer skin in skins)
                {
                    if (!skin.sharedMesh)
                        throw new InvalidOperationException("A skinned renderer has no mesh: " + skin.name);

                    Mesh mesh = skin.sharedMesh;
                    if (skin.bones == null || skin.bones.Length == 0 || skin.bones.Any(bone => !bone))
                        throw new InvalidOperationException("Skinned renderer has an empty or null bone reference: " + skin.name);
                    if (mesh.bindposes == null || mesh.bindposes.Length == 0 || mesh.bindposes.Length != skin.bones.Length)
                        throw new InvalidOperationException("Bind-pose count does not match the renderer bone array: " + skin.name);
                    if (!mesh.HasVertexAttribute(VertexAttribute.Position) ||
                        !mesh.HasVertexAttribute(VertexAttribute.Normal) ||
                        !mesh.HasVertexAttribute(VertexAttribute.TexCoord0))
                        throw new InvalidOperationException("Mesh is missing POSITION, NORMAL or primary UV data: " + skin.name);
                    if (mesh.vertexCount <= 0 || mesh.subMeshCount <= 0)
                        throw new InvalidOperationException("Mesh has no vertices or submeshes: " + skin.name);

                    using (var bonesPerVertex = mesh.GetBonesPerVertex())
                    using (var allWeights = mesh.GetAllBoneWeights())
                    {
                        if (!bonesPerVertex.IsCreated || !allWeights.IsCreated ||
                            bonesPerVertex.Length != mesh.vertexCount)
                            throw new InvalidOperationException("Mesh skin-weight buffers are absent or inconsistent: " + skin.name);

                        int weightCursor = 0;
                        for (int vertex = 0; vertex < bonesPerVertex.Length; vertex++)
                        {
                            int influenceCount = bonesPerVertex[vertex];
                            if (influenceCount <= 0)
                                throw new InvalidOperationException("A skinned vertex has no bone influences: " + skin.name + " vertex " + vertex);

                            float totalWeight = 0f;
                            for (int influence = 0; influence < influenceCount; influence++)
                            {
                                BoneWeight1 weight = allWeights[weightCursor++];
                                if (weight.boneIndex < 0 || weight.boneIndex >= skin.bones.Length ||
                                    float.IsNaN(weight.weight) || float.IsInfinity(weight.weight) || weight.weight < 0f)
                                    throw new InvalidOperationException("Invalid skin-weight index/value: " + skin.name + " vertex " + vertex);
                                totalWeight += weight.weight;
                            }
                            if (Mathf.Abs(totalWeight - 1f) > 0.03f)
                                throw new InvalidOperationException("Skin weights are not normalized (sum differs from 1 by > 0.03): " +
                                    skin.name + " vertex " + vertex + " sum " + totalWeight.ToString("0.0000"));
                        }
                        if (weightCursor != allWeights.Length)
                            throw new InvalidOperationException("Skin-weight buffer has unconsumed values: " + skin.name);
                    }

                    validatedVertices += mesh.vertexCount;
                    for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
                        triangles += (int)(mesh.GetIndexCount(subMesh) / 3);
                    materialSlots += skin.sharedMaterials.Length;
                    Bounds bounds = skin.bounds;
                    minY = Mathf.Min(minY, bounds.min.y);
                    maxY = Mathf.Max(maxY, bounds.max.y);

                    if (skin.sharedMaterials.Length == 0 || skin.sharedMaterials.Any(material => !material))
                        throw new InvalidOperationException("Skinned renderer has a missing material slot: " + skin.name);
                }

                float measuredHeight = maxY - minY;
                if (float.IsNaN(measuredHeight) || float.IsInfinity(measuredHeight) ||
                    measuredHeight < MinimumCharacterHeightMeters || measuredHeight > MaximumCharacterHeightMeters)
                    throw new InvalidOperationException(
                        "Imported world-space character bounds are outside the expected 1.35–2.15 m window. " +
                        "Measured height: " + measuredHeight.ToString("0.000") +
                        " m. Check glTF centimetre/meter transforms and the skinned-node parent scale before creating a prefab.");

                AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(modelPath)
                    .OfType<AnimationClip>()
                    .Where(clip => clip && !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                AnimationClip walkClip = clips.FirstOrDefault(clip =>
                    clip.name.IndexOf("walk", StringComparison.OrdinalIgnoreCase) >= 0);
                if (!walkClip)
                    throw new InvalidOperationException("No imported Walk animation clip was found. Ajax cannot use the rigged candidate without its locomotion clip.");

                Directory.CreateDirectory("Assets/Animations");
                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(IdleClipPath))
                    AssetDatabase.DeleteAsset(IdleClipPath);
                if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath))
                    AssetDatabase.DeleteAsset(ControllerPath);

                AnimationClip idleClip = BuildRestPoseClip(animator.transform);
                idleClip.name = "AjaxRigged_Idle";
                AssetDatabase.CreateAsset(idleClip, IdleClipPath);

                AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
                AnimatorStateMachine machine = controller.layers[0].stateMachine;
                AnimatorState idleState = machine.AddState("Idle");
                idleState.motion = idleClip;
                machine.defaultState = idleState;

                AnimatorState walkState = machine.AddState("Walk");
                walkState.motion = walkClip;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;

                Transform mount = rightHand.Find("WeaponMount");
                if (!mount)
                {
                    mount = new GameObject("WeaponMount").transform;
                    mount.SetParent(rightHand, false);
                }

                Directory.CreateDirectory("Assets/Resources/Models/Imported/Characters");
                Directory.CreateDirectory("Assets/Prefabs/Player/Candidates");
                AssetDatabase.SaveAssets();

                GameObject sourcePrefab = PrefabUtility.SaveAsPrefabAsset(instance, SourcePrefabPath);
                if (!sourcePrefab)
                    throw new InvalidOperationException("Unity failed to save the imported Ajax source prefab.");

                playerContents = PrefabUtility.LoadPrefabContents(ExistingPlayerPrefabPath);
                FieldActor actor = playerContents.GetComponent<FieldActor>();
                if (!actor)
                    throw new InvalidOperationException("The existing Ajax prefab has no FieldActor component.");

                SerializedObject serializedActor = new SerializedObject(actor);
                SerializedProperty modelName = serializedActor.FindProperty("modelName");
                if (modelName == null)
                    throw new InvalidOperationException("FieldActor.modelName could not be found.");
                modelName.stringValue = "AjaxRigged";
                serializedActor.ApplyModifiedPropertiesWithoutUndo();
                GameObject candidate = PrefabUtility.SaveAsPrefabAsset(playerContents, CandidatePrefabPath);
                if (!candidate)
                    throw new InvalidOperationException("Unity failed to save the separate Ajax candidate player prefab.");

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                LastBuildSucceeded = true;

                string avatarKind = animator.avatar.isHuman ? "Humanoid" : "Generic";
                Debug.Log("Ajax rigged candidate created without replacing the active prefab. " +
                    "Avatar=" + avatarKind +
                    ", generatedHumanoidAvatar=" + generatedHumanoidAvatar +
                    ", generatedGenericAvatar=" + generatedGenericAvatar +
                    ", anatomy=" + (anatomy.Completeness * 100f).ToString("0") + "%" +
                    ", skinnedRenderers=" + skins.Length +
                    ", vertices=" + validatedVertices +
                    ", triangles=" + triangles +
                    ", materialSlots=" + materialSlots +
                    ", height=" + measuredHeight.ToString("0.000") + "m" +
                    ", animationClips=" + clips.Length +
                    ", walkClip=" + walkClip.name +
                    ", rightHand=" + rightHand.name +
                    ", weaponMount=" + mount.name +
                    ". Verify all locked appearance details visually before promotion.");

                if (!Application.isBatchMode)
                    EditorUtility.DisplayDialog("Ajax candidate created",
                    "A separate AjaxRiggedCandidate prefab was created. The active Ajax prefab and existing source assets remain unchanged.\n\n" +
                    "Avatar: " + avatarKind + "\n" +
                    "Core anatomy mapping: " + (anatomy.Completeness * 100f).ToString("0") + "%\n" +
                    "Finger bones: " + anatomy.FingerBones.Count + "\n" +
                    "Skinned renderers: " + skins.Length + "\nVertices: " + validatedVertices +
                    "\nTriangles: " + triangles + "\nMaterial slots: " + materialSlots +
                    "\nMeasured height: " + measuredHeight.ToString("0.000") + " m" +
                    "\nWalk clip: " + walkClip.name +
                    "\nRight hand: " + rightHand.name +
                    "\n\nVisually verify the facial heart tattoo, both forearm tattoos, camouflage, equipment, skin deformation and weapon grip before promotion.",
                    "OK");
            }
            catch (Exception exception)
            {
                LastBuildSucceeded = false;
                Debug.LogError("Ajax candidate build stopped safely: " + exception);
                if (!Application.isBatchMode)
                    EditorUtility.DisplayDialog("Ajax candidate not created", exception.Message, "OK");
            }
            finally
            {
                if (playerContents) PrefabUtility.UnloadPrefabContents(playerContents);
                if (instance) UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static Avatar BuildAjaxHumanoidAvatar(Animator animator)
        {
            if (!animator)
                return null;

            Transform root = animator.transform.root;
            Transform[] hierarchy = root.GetComponentsInChildren<Transform>(true);
            var byName = new System.Collections.Generic.Dictionary<string, Transform>(StringComparer.Ordinal);
            for (int i = 0; i < hierarchy.Length; i++)
            {
                Transform bone = hierarchy[i];
                if (bone && !byName.ContainsKey(bone.name))
                    byName.Add(bone.name, bone);
            }

            var humanBones = new System.Collections.Generic.List<HumanBone>();
            void Map(string humanName, string sourceName)
            {
                if (!byName.ContainsKey(sourceName))
                    return;

                HumanBone bone = new HumanBone
                {
                    humanName = humanName,
                    boneName = sourceName,
                    limit = new HumanLimit { useDefaultValues = true }
                };
                humanBones.Add(bone);
            }

            // Exact source names are read from the committed AjaxRigged GLB.
            Map("Hips", "Hips");
            // Verified hierarchy from the committed GLB parent chains is:
            // Hips -> Spine02 -> Spine01 -> Spine -> neck.
            // Map the lowest thoracic joint to Mecanim Spine, not the topmost one.
            Map("Spine", "Spine02");
            Map("Chest", "Spine01");
            Map("UpperChest", "Spine");
            Map("Neck", "neck");
            Map("Head", "Head");
            Map("LeftShoulder", "LeftShoulder");
            Map("LeftUpperArm", "LeftArm");
            Map("LeftLowerArm", "LeftForeArm");
            Map("LeftHand", "LeftHand");
            Map("RightShoulder", "RightShoulder");
            Map("RightUpperArm", "RightArm");
            Map("RightLowerArm", "RightForeArm");
            Map("RightHand", "RightHand");
            Map("LeftUpperLeg", "LeftUpLeg");
            Map("LeftLowerLeg", "LeftLeg");
            Map("LeftFoot", "LeftFoot");
            Map("LeftToes", "LeftToeBase");
            Map("RightUpperLeg", "RightUpLeg");
            Map("RightLowerLeg", "RightLeg");
            Map("RightFoot", "RightFoot");
            Map("RightToes", "RightToeBase");

            string[] required = {
                "Hips", "Spine", "Chest", "Neck", "Head",
                "LeftUpperArm", "LeftLowerArm", "LeftHand",
                "RightUpperArm", "RightLowerArm", "RightHand",
                "LeftUpperLeg", "LeftLowerLeg", "LeftFoot",
                "RightUpperLeg", "RightLowerLeg", "RightFoot"
            };
            var mappedNames = new System.Collections.Generic.HashSet<string>(
                humanBones.Select(bone => bone.humanName), StringComparer.Ordinal);
            for (int i = 0; i < required.Length; i++)
                if (!mappedNames.Contains(required[i]))
                    throw new InvalidOperationException(
                        "Ajax Humanoid mapping is missing required source joint: " + required[i]);

            SkeletonBone[] skeleton = new SkeletonBone[hierarchy.Length];
            for (int i = 0; i < hierarchy.Length; i++)
            {
                Transform bone = hierarchy[i];
                skeleton[i] = new SkeletonBone
                {
                    name = bone.name,
                    position = bone.localPosition,
                    rotation = bone.localRotation,
                    scale = bone.localScale
                };
            }

            HumanDescription description = new HumanDescription
            {
                human = humanBones.ToArray(),
                skeleton = skeleton,
                armStretch = 0.05f,
                legStretch = 0.05f,
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                feetSpacing = 0f,
                hasTranslationDoF = false
            };

            Avatar avatar = AvatarBuilder.BuildHumanAvatar(root.gameObject, description);
            if (!avatar || !avatar.isValid || !avatar.isHuman)
                return avatar;
            return avatar;
        }

        private static AnimationClip BuildRestPoseClip(Transform animationRoot)
        {
            if (!animationRoot)
                throw new ArgumentNullException(nameof(animationRoot));

            var clip = new AnimationClip
            {
                frameRate = 30f,
                legacy = false,
                wrapMode = WrapMode.Loop
            };

            Transform[] hierarchy = animationRoot.GetComponentsInChildren<Transform>(true);
            foreach (Transform item in hierarchy)
            {
                string path = AnimationUtility.CalculateTransformPath(item, animationRoot);
                SetConstantCurve(clip, path, "m_LocalPosition.x", item.localPosition.x);
                SetConstantCurve(clip, path, "m_LocalPosition.y", item.localPosition.y);
                SetConstantCurve(clip, path, "m_LocalPosition.z", item.localPosition.z);
                SetConstantCurve(clip, path, "m_LocalRotation.x", item.localRotation.x);
                SetConstantCurve(clip, path, "m_LocalRotation.y", item.localRotation.y);
                SetConstantCurve(clip, path, "m_LocalRotation.z", item.localRotation.z);
                SetConstantCurve(clip, path, "m_LocalRotation.w", item.localRotation.w);
                SetConstantCurve(clip, path, "m_LocalScale.x", item.localScale.x);
                SetConstantCurve(clip, path, "m_LocalScale.y", item.localScale.y);
                SetConstantCurve(clip, path, "m_LocalScale.z", item.localScale.z);
            }

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        private static void SetConstantCurve(AnimationClip clip, string path, string propertyName, float value)
        {
            AnimationCurve curve = AnimationCurve.Constant(0f, 1f, value);
            EditorCurveBinding binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), propertyName);
            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }
    }
}
#endif
