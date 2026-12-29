#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using DeadEarth.Characters;
using DeadEarth.EditorTools;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Animations.Rigging;

namespace DeadEarth.Editor
{
    /// <summary>
    /// Constructs a non-destructive Animation Rigging candidate on the staged
    /// AjaxRigged source prefab. The live Ajax prefab is never an eligible target.
    /// </summary>
    public static class AjaxFullBodyRiggingTools
    {
        private const string CandidateSourcePrefabPath =
            "Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab";
        private const string LiveAjaxPrefabPath =
            "Assets/Prefabs/Player/Ajax.prefab";
        private const string GeneratedRigRootName = "DE_RuntimeFullBodyRig";
        private const string GeneratedTargetRootName = "DE_RuntimeRigTargets";

        public static bool LastBuildSucceeded { get; private set; }

        private struct LimbBinding
        {
            public string Name;
            public HumanBodyBones Upper;
            public HumanBodyBones Lower;
            public HumanBodyBones Tip;
            public AvatarIKGoal Goal;
            public AvatarIKHint Hint;
            public Vector3 HintOffset;

            public LimbBinding(
                string name,
                HumanBodyBones upper,
                HumanBodyBones lower,
                HumanBodyBones tip,
                AvatarIKGoal goal,
                AvatarIKHint hint,
                Vector3 hintOffset)
            {
                Name = name;
                Upper = upper;
                Lower = lower;
                Tip = tip;
                Goal = goal;
                Hint = hint;
                HintOffset = hintOffset;
            }
        }

        [MenuItem("DEAD-EARTH/Characters/Build Layered Full Body Rig On Ajax Candidate")]
        public static void BuildOnAjaxCandidate()
        {
            LastBuildSucceeded = false;
            string selectedPath = AssetDatabase.GetAssetPath(Selection.activeObject);
            if (string.Equals(selectedPath, LiveAjaxPrefabPath, StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogError("[Ajax Rigging] The active Ajax prefab is explicitly protected.");
                return;
            }

            if (!string.Equals(selectedPath, CandidateSourcePrefabPath, StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogError(
                    "[Ajax Rigging] Select exactly the non-active candidate source prefab: " +
                    CandidateSourcePrefabPath);
                return;
            }

            if (!EditorDestructiveOperationGuard.Confirm(
                "Build a candidate-only Animation Rigging graph. This updates only the staged " +
                "AjaxRigged source prefab, replacing only the generated DE_RuntimeFullBodyRig " +
                "and DE_RuntimeRigTargets children. Existing animation clips, meshes, materials, " +
                "bind poses, gameplay root-motion ownership and the active Ajax prefab remain unchanged.",
                CandidateSourcePrefabPath))
                return;

            GameObject contents = null;
            try
            {
                contents = PrefabUtility.LoadPrefabContents(CandidateSourcePrefabPath);
                if (!contents)
                    throw new InvalidOperationException("Unity could not load the staged AjaxRigged prefab.");

                Animator animator = contents.GetComponentInChildren<Animator>(true);
                ValidateCandidateAnimator(animator);

                if (animator.applyRootMotion)
                    animator.applyRootMotion = false;

                AnimatorController controller = animator.runtimeAnimatorController as AnimatorController;
                if (!controller)
                    throw new InvalidOperationException(
                        "AjaxRigged must use a concrete AnimatorController before rig construction. " +
                        "AnimatorOverrideController and Generic Avatar candidates are rejected.");

                AnimatorControllerLayer[] controllerLayers = controller.layers;
                if (controllerLayers == null || controllerLayers.Length == 0)
                    throw new InvalidOperationException("The candidate AnimatorController has no base layer.");
                controllerLayers[0].iKPass = true;
                controller.layers = controllerLayers;

                Transform animatorRoot = animator.transform;
                Transform oldRigRoot = animatorRoot.Find(GeneratedRigRootName);
                RigBuilder rigBuilder = animator.GetComponent<RigBuilder>();
                if (!rigBuilder)
                    rigBuilder = Undo.AddComponent<RigBuilder>(animator.gameObject);

                if (oldRigRoot)
                {
                    List<RigLayer> layers = rigBuilder.layers;
                    layers.RemoveAll(layer =>
                        layer != null && layer.rig &&
                        (layer.rig.transform == oldRigRoot ||
                         layer.rig.transform.IsChildOf(oldRigRoot)));
                    UnityEngine.Object.DestroyImmediate(oldRigRoot.gameObject);
                }

                Transform oldTargets = animatorRoot.Find(GeneratedTargetRootName);
                if (oldTargets)
                    UnityEngine.Object.DestroyImmediate(oldTargets.gameObject);

                Transform targets = CreateGroup(animatorRoot, GeneratedTargetRootName);
                Transform aimTarget = CreateMarker(
                    targets, "AimTarget",
                    animatorRoot.position + animatorRoot.forward * 28f + Vector3.up * 1.45f,
                    Quaternion.identity);

                Transform rigRoot = CreateGroup(animatorRoot, GeneratedRigRootName);
                Transform rigTransform = CreateGroup(rigRoot, "Rig_FullBody");
                Rig rig = Undo.AddComponent<Rig>(rigTransform.gameObject);
                rig.weight = 1f;

                List<string> builtLimbs = new List<string>();
                Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                if (!hips)
                    throw new InvalidOperationException("The candidate Humanoid Avatar has no Hips bone.");
                Transform pelvisBalanceTarget = CreateMarker(
                    targets, "PelvisBalanceTarget", hips.position, Quaternion.identity);
                CreatePelvisBalanceConstraint(
                    rigTransform, hips, pelvisBalanceTarget);

                LimbBinding[] bindings =
                {
                    new LimbBinding("LeftFoot", HumanBodyBones.LeftUpperLeg,
                        HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
                        AvatarIKGoal.LeftFoot, AvatarIKHint.LeftKnee,
                        animatorRoot.forward * 0.28f),
                    new LimbBinding("RightFoot", HumanBodyBones.RightUpperLeg,
                        HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot,
                        AvatarIKGoal.RightFoot, AvatarIKHint.RightKnee,
                        animatorRoot.forward * 0.28f),
                    new LimbBinding("LeftHand", HumanBodyBones.LeftUpperArm,
                        HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
                        AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow,
                        -animatorRoot.right * 0.22f),
                    new LimbBinding("RightHand", HumanBodyBones.RightUpperArm,
                        HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
                        AvatarIKGoal.RightHand, AvatarIKHint.RightElbow,
                        animatorRoot.right * 0.22f)
                };

                foreach (LimbBinding binding in bindings)
                {
                    Transform upper = animator.GetBoneTransform(binding.Upper);
                    Transform lower = animator.GetBoneTransform(binding.Lower);
                    Transform tip = animator.GetBoneTransform(binding.Tip);
                    if (!upper || !lower || !tip)
                        throw new InvalidOperationException(
                            "Required Humanoid limb is missing: " + binding.Name +
                            ". No synthetic bones will be created.");
                    if (!lower.IsChildOf(upper) || !tip.IsChildOf(lower))
                        throw new InvalidOperationException(
                            "Humanoid joint hierarchy is not a valid two-bone chain: " + binding.Name);

                    Transform target = CreateMarker(
                        targets, binding.Name + "Target", tip.position, tip.rotation);
                    Transform hint = CreateMarker(
                        targets, binding.Name + "Hint",
                        lower.position + binding.HintOffset, Quaternion.identity);
                    CreateTwoBoneConstraint(
                        rigTransform, binding.Name, upper, lower, tip, target, hint);
                    builtLimbs.Add(binding.Name);
                }

                int aimConstraintCount = 0;
                aimConstraintCount += TryCreateAim(
                    animator, rigTransform, "Aim_Spine", HumanBodyBones.Spine,
                    aimTarget, new Vector2(-45f, 45f));
                aimConstraintCount += TryCreateAim(
                    animator, rigTransform, "Aim_Chest", HumanBodyBones.Chest,
                    aimTarget, new Vector2(-48f, 48f));
                aimConstraintCount += TryCreateAim(
                    animator, rigTransform, "Aim_UpperChest", HumanBodyBones.UpperChest,
                    aimTarget, new Vector2(-50f, 50f));
                aimConstraintCount += TryCreateAim(
                    animator, rigTransform, "Aim_Neck", HumanBodyBones.Neck,
                    aimTarget, new Vector2(-45f, 45f));
                aimConstraintCount += TryCreateAim(
                    animator, rigTransform, "Aim_Head", HumanBodyBones.Head,
                    aimTarget, new Vector2(-55f, 55f));

                if (aimConstraintCount < 2)
                    throw new InvalidOperationException(
                        "The candidate needs at least Spine and Head for distributed torso aim.");

                List<RigLayer> rigLayers = rigBuilder.layers;
                rigLayers.Add(new RigLayer(rig, true));
                rigBuilder.layers = rigLayers;

                ActorHumanoidContactIK contact = animator.GetComponent<ActorHumanoidContactIK>();
                if (!contact)
                    contact = Undo.AddComponent<ActorHumanoidContactIK>(animator.gameObject);

                ActorAnimationRiggingRuntime runtime =
                    animator.GetComponent<ActorAnimationRiggingRuntime>();
                if (!runtime)
                    runtime = Undo.AddComponent<ActorAnimationRiggingRuntime>(animator.gameObject);

                if (!runtime || !contact)
                    throw new InvalidOperationException("Could not attach the candidate runtime rig drivers.");

                if (rigBuilder.layers.Count == 0)
                    throw new InvalidOperationException("Generated Animation Rigging layer is missing.");

                RigLayer generatedLayer = rigBuilder.layers[rigBuilder.layers.Count - 1];
                TwoBoneIKConstraint[] generatedLimbConstraints =
                    rig.GetComponentsInChildren<TwoBoneIKConstraint>(true);
                MultiAimConstraint[] generatedAimConstraints =
                    rig.GetComponentsInChildren<MultiAimConstraint>(true);
                MultiPositionConstraint[] generatedPositionConstraints =
                    rig.GetComponentsInChildren<MultiPositionConstraint>(true);
                if (generatedLayer == null || generatedLayer.rig != rig ||
                    generatedLimbConstraints.Length != 4 ||
                    Array.Exists(generatedLimbConstraints, item => !item || !item.IsValid()) ||
                    generatedAimConstraints.Length < 2 ||
                    Array.Exists(generatedAimConstraints, item => !item || !item.IsValid()) ||
                    generatedPositionConstraints.Length != 1 ||
                    Array.Exists(generatedPositionConstraints, item => !item || !item.IsValid()))
                    throw new InvalidOperationException(
                        "Generated Animation Rigging layer or one of its authored constraints is invalid.");

                EditorUtility.SetDirty(controller);
                EditorUtility.SetDirty(animator);
                EditorUtility.SetDirty(rigBuilder);
                EditorUtility.SetDirty(rig);
                EditorUtility.SetDirty(contact);
                EditorUtility.SetDirty(runtime);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(contents, CandidateSourcePrefabPath);
                if (!saved)
                    throw new InvalidOperationException("Unity failed to save the staged AjaxRigged candidate.");

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                LastBuildSucceeded = true;

                Debug.Log(
                    "[Ajax Rigging] Candidate layered rig saved. " +
                    "Limb constraints=" + builtLimbs.Count +
                    ", torso/head aim constraints=" + aimConstraintCount +
                    ", Animator IK pass=enabled, Animator.applyRootMotion=false. " +
                    "The live Ajax prefab was not opened or modified. " +
                    "Runtime semantic compilation, PlayMode deformation/contact QA and device profiling remain required.");

                if (!Application.isBatchMode)
                    EditorUtility.DisplayDialog(
                        "Ajax candidate rig constructed",
                        "Created four Two Bone IK limb constraints and " + aimConstraintCount +
                        " distributed spine/chest/head aim constraints. " +
                        "Humanoid contact goals are routed through Animation Rigging; the " +
                        "active Ajax prefab and original character payloads were not modified. " +
                        "Run the candidate PlayMode rig/contact suite before promotion.",
                        "OK");
            }
            catch (Exception exception)
            {
                Debug.LogError("[Ajax Rigging] Candidate build rejected safely: " + exception);
            }
            finally
            {
                if (contents)
                    PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        [MenuItem("DEAD-EARTH/Characters/Build Layered Full Body Rig On Ajax Candidate", true)]
        private static bool ValidateMenu()
        {
            return string.Equals(
                AssetDatabase.GetAssetPath(Selection.activeObject),
                CandidateSourcePrefabPath,
                StringComparison.OrdinalIgnoreCase);
        }

        private static void ValidateCandidateAnimator(Animator animator)
        {
            if (!animator)
                throw new InvalidOperationException("AjaxRigged candidate has no Animator.");
            if (!animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman || !animator.isHuman)
                throw new InvalidOperationException("A valid Humanoid Avatar is mandatory; Generic rigs are not accepted.");
            if (!animator.runtimeAnimatorController)
                throw new InvalidOperationException("The candidate AnimatorController is missing.");
        }

        private static Transform CreateGroup(Transform parent, string name)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent, false);
            group.transform.localPosition = Vector3.zero;
            group.transform.localRotation = Quaternion.identity;
            group.transform.localScale = Vector3.one;
            return group.transform;
        }

        private static Transform CreateMarker(
            Transform parent, string name, Vector3 worldPosition, Quaternion worldRotation)
        {
            Transform marker = CreateGroup(parent, name);
            marker.SetPositionAndRotation(worldPosition, worldRotation);
            return marker;
        }

        private static void CreatePelvisBalanceConstraint(
            Transform rigRoot, Transform hips, Transform target)
        {
            Transform constraintObject = CreateGroup(rigRoot, "Balance_Hips");
            MultiPositionConstraint constraint =
                Undo.AddComponent<MultiPositionConstraint>(constraintObject.gameObject);
            ref MultiPositionConstraintData data = ref constraint.data;
            data.constrainedObject = hips;
            WeightedTransformArray sources = new WeightedTransformArray(0);
            sources.Add(new WeightedTransform(target, 1f));
            data.sourceObjects = sources;
            data.constrainedXAxis = true;
            data.constrainedYAxis = false;
            data.constrainedZAxis = true;
            data.maintainOffset = false;
            constraint.weight = 0f;

            if (!constraint.IsValid())
                throw new InvalidOperationException("Pelvis support balance constraint failed validation.");
            EditorUtility.SetDirty(constraint);
        }

        private static void CreateTwoBoneConstraint(
            Transform rigRoot,
            string limbName,
            Transform upper,
            Transform lower,
            Transform tip,
            Transform target,
            Transform hint)
        {
            Transform constraintObject = CreateGroup(rigRoot, "IK_" + limbName);
            TwoBoneIKConstraint constraint =
                Undo.AddComponent<TwoBoneIKConstraint>(constraintObject.gameObject);
            ref TwoBoneIKConstraintData data = ref constraint.data;
            data.root = upper;
            data.mid = lower;
            data.tip = tip;
            data.target = target;
            data.hint = hint;
            data.targetPositionWeight = 0f;
            data.targetRotationWeight = 0f;
            data.hintWeight = 0f;
            data.maintainTargetPositionOffset = false;
            data.maintainTargetRotationOffset = false;
            constraint.weight = 1f;

            if (!constraint.IsValid())
                throw new InvalidOperationException("Two Bone IK constraint failed validation: " + limbName);
            EditorUtility.SetDirty(constraint);
        }

        private static int TryCreateAim(
            Animator animator,
            Transform rigRoot,
            string constraintName,
            HumanBodyBones boneId,
            Transform target,
            Vector2 limits)
        {
            Transform bone = animator.GetBoneTransform(boneId);
            if (!bone)
                return 0;

            Transform constraintObject = CreateGroup(rigRoot, constraintName);
            MultiAimConstraint constraint =
                Undo.AddComponent<MultiAimConstraint>(constraintObject.gameObject);
            ref MultiAimConstraintData data = ref constraint.data;
            data.constrainedObject = bone;

            WeightedTransformArray sources = new WeightedTransformArray(0);
            sources.Add(new WeightedTransform(target, 1f));
            data.sourceObjects = sources;
            data.aimAxis = MultiAimConstraintData.Axis.Z;
            data.upAxis = MultiAimConstraintData.Axis.Y;
            data.worldUpType = MultiAimConstraintData.WorldUpType.SceneUp;
            data.worldUpAxis = MultiAimConstraintData.Axis.Y;
            data.worldUpObject = null;
            data.constrainedXAxis = true;
            data.constrainedYAxis = true;
            data.constrainedZAxis = true;
            data.maintainOffset = true;
            data.limits = limits;
            constraint.weight = 0f;

            if (!constraint.IsValid())
                throw new InvalidOperationException("Multi Aim constraint failed validation: " + constraintName);
            EditorUtility.SetDirty(constraint);
            return 1;
        }
    }
}
#endif
