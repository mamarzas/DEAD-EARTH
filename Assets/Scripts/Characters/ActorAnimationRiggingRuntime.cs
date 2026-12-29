using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Animations.Rigging;

namespace DeadEarth.Characters
{
    /// <summary>
    /// Runtime bridge from semantic actor contacts to Unity Animation Rigging jobs.
    /// The Animator owns authored clips; ThirdPersonExplorer owns root translation;
    /// this component owns only post-animation skeletal constraints.
    /// </summary>
    [DefaultExecutionOrder(-20000)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class ActorAnimationRiggingRuntime : MonoBehaviour
    {
        private const float AimDistanceMeters = 28f;
        private const float AimResponse = 9f;

        private Animator animator;
        private RigBuilder rigBuilder;
        private Rig fullBodyRig;
        private TwoBoneIKConstraint leftFoot;
        private TwoBoneIKConstraint rightFoot;
        private TwoBoneIKConstraint leftHand;
        private TwoBoneIKConstraint rightHand;
        private MultiAimConstraint spineAim;
        private MultiAimConstraint chestAim;
        private MultiAimConstraint upperChestAim;
        private MultiAimConstraint neckAim;
        private MultiAimConstraint headAim;
        private Transform aimTarget;
        private ActorEmbodiment embodiment;
        private float torsoWeight;

        public bool IsReady =>
            rigBuilder && fullBodyRig && rigBuilder.enabled && rigBuilder.graph.IsValid() &&
            leftFoot && rightFoot && leftHand && rightHand &&
            leftFoot.IsValid() && rightFoot.IsValid() &&
            leftHand.IsValid() && rightHand.IsValid();

        private void Awake()
        {
            animator = GetComponent<Animator>();
            rigBuilder = GetComponent<RigBuilder>();
            embodiment = GetComponentInParent<ActorEmbodiment>();
            ResolveRigReferences();
        }

        private void OnEnable()
        {
            ResolveRigReferences();
        }

        private void ResolveRigReferences()
        {
            if (!animator)
                animator = GetComponent<Animator>();
            if (!rigBuilder)
                rigBuilder = GetComponent<RigBuilder>();
            if (!embodiment)
                embodiment = GetComponentInParent<ActorEmbodiment>();

            Transform targets = transform.Find("DE_RuntimeRigTargets");
            if (targets)
                aimTarget = targets.Find("AimTarget");

            Transform rigRoot = transform.Find("DE_RuntimeFullBodyRig/Rig_FullBody");
            if (!rigRoot)
                rigRoot = transform.Find("DE_RuntimeFullBodyRig");
            if (rigRoot)
            {
                fullBodyRig = rigRoot.GetComponent<Rig>();
                TwoBoneIKConstraint[] limbs =
                    rigRoot.GetComponentsInChildren<TwoBoneIKConstraint>(true);
                MultiAimConstraint[] aims =
                    rigRoot.GetComponentsInChildren<MultiAimConstraint>(true);

                for (int i = 0; i < limbs.Length; i++)
                {
                    string key = limbs[i].gameObject.name;
                    if (key == "IK_LeftFoot") leftFoot = limbs[i];
                    else if (key == "IK_RightFoot") rightFoot = limbs[i];
                    else if (key == "IK_LeftHand") leftHand = limbs[i];
                    else if (key == "IK_RightHand") rightHand = limbs[i];
                }

                for (int i = 0; i < aims.Length; i++)
                {
                    string key = aims[i].gameObject.name;
                    if (key == "Aim_Spine") spineAim = aims[i];
                    else if (key == "Aim_Chest") chestAim = aims[i];
                    else if (key == "Aim_UpperChest") upperChestAim = aims[i];
                    else if (key == "Aim_Neck") neckAim = aims[i];
                    else if (key == "Aim_Head") headAim = aims[i];
                }
            }
        }

        /// <summary>
        /// Updates a limb target from the contact/interaction owner. Positions and
        /// rotations are world-space; constraint weights are clamped and finite.
        /// </summary>
        public bool TrySetGoal(
            AvatarIKGoal goal,
            AvatarIKHint hint,
            Vector3 position,
            Vector3 hintPosition,
            Quaternion rotation,
            float positionWeight,
            float rotationWeight)
        {
            TwoBoneIKConstraint constraint = GetConstraint(goal);
            if (!constraint || !constraint.IsValid() ||
                !IsExpectedHint(goal, hint) ||
                !IsFinite(position) || !IsFinite(hintPosition) ||
                !IsFinite(rotation) || QuaternionLengthSquared(rotation) < 0.000001f)
                return false;

            rotation = rotation.normalized;

            ref TwoBoneIKConstraintData data = ref constraint.data;
            Transform target = data.target;
            Transform hintTransform = data.hint;
            if (!target || !hintTransform)
                return false;

            target.SetPositionAndRotation(position, rotation);
            hintTransform.position = hintPosition;

            float p = FiniteClamp01(positionWeight);
            float r = FiniteClamp01(rotationWeight);
            data.targetPositionWeight = p;
            data.targetRotationWeight = r;
            data.hintWeight = p;
            constraint.weight = 1f;
            return true;
        }

        public void ResetLimbWeights()
        {
            ResetConstraint(leftFoot);
            ResetConstraint(rightFoot);
            ResetConstraint(leftHand);
            ResetConstraint(rightHand);
        }

        private static void ResetConstraint(TwoBoneIKConstraint constraint)
        {
            if (!constraint)
                return;
            ref TwoBoneIKConstraintData data = ref constraint.data;
            data.targetPositionWeight = 0f;
            data.targetRotationWeight = 0f;
            data.hintWeight = 0f;
        }

        /// <summary>
        /// The look target is resolved from the actor's semantic focus. Camera focus
        /// uses a forward ray endpoint rather than aiming at the camera's own position.
        /// </summary>
        public void UpdateTorsoAim(ActorAction action)
        {
            if (!aimTarget)
                return;
            if (!embodiment)
                embodiment = GetComponentInParent<ActorEmbodiment>();

            Transform focus = embodiment ? embodiment.CurrentFocusTarget : null;
            Camera focusCamera = focus ? focus.GetComponent<Camera>() : null;
            if (!focusCamera && focus)
                focusCamera = focus.GetComponentInChildren<Camera>(true);

            Vector3 destination;
            if (focusCamera)
            {
                destination = focusCamera.transform.position +
                    focusCamera.transform.forward * AimDistanceMeters;
            }
            else if (focus)
            {
                destination = focus.position;
            }
            else
            {
                destination = transform.position +
                    transform.forward * AimDistanceMeters +
                    Vector3.up * 1.45f;
            }

            Vector3 delta = destination - aimTarget.position;
            float smoothing = 1f - Mathf.Exp(-AimResponse * Mathf.Max(0f, Time.deltaTime));
            if (delta.sqrMagnitude > 0.000001f)
                aimTarget.position += delta * smoothing;

            float desired = action switch
            {
                ActorAction.Aim => 1f,
                ActorAction.Fire => 0.96f,
                ActorAction.Search => 0.54f,
                ActorAction.Listen => 0.36f,
                ActorAction.Interact or ActorAction.Pickup or ActorAction.Carry or ActorAction.Inspect => 0.22f,
                ActorAction.Reload or ActorAction.Swap => 0.18f,
                ActorAction.Jump or ActorAction.Fall or ActorAction.Dead => 0f,
                _ => 0.12f
            };

            torsoWeight = Mathf.MoveTowards(
                torsoWeight, desired, Mathf.Max(0f, Time.deltaTime) * 2.8f);
            SetAimWeight(spineAim, torsoWeight * 0.10f);
            SetAimWeight(chestAim, torsoWeight * 0.22f);
            SetAimWeight(upperChestAim, torsoWeight * 0.34f);
            SetAimWeight(neckAim, torsoWeight * 0.48f);
            SetAimWeight(headAim, torsoWeight * 0.62f);
        }

        private static void SetAimWeight(MultiAimConstraint constraint, float weight)
        {
            if (constraint && constraint.IsValid())
                constraint.weight = FiniteClamp01(weight);
        }

        /// <summary>
        /// Sync transforms and constraint weights to the AnimationStream after the
        /// Humanoid contact callback has authored this frame's targets.
        /// </summary>
        public void SyncAfterHumanoidGoals()
        {
            if (rigBuilder && rigBuilder.enabled)
                rigBuilder.SyncLayers();
        }

        private static bool IsExpectedHint(AvatarIKGoal goal, AvatarIKHint hint)
        {
            switch (goal)
            {
                case AvatarIKGoal.LeftFoot: return hint == AvatarIKHint.LeftKnee;
                case AvatarIKGoal.RightFoot: return hint == AvatarIKHint.RightKnee;
                case AvatarIKGoal.LeftHand: return hint == AvatarIKHint.LeftElbow;
                case AvatarIKGoal.RightHand: return hint == AvatarIKHint.RightElbow;
                default: return false;
            }
        }

        private static float QuaternionLengthSquared(Quaternion value)
        {
            return value.x * value.x + value.y * value.y +
                value.z * value.z + value.w * value.w;
        }

        private void OnDisable()
        {
            ResetLimbWeights();
            SetAimWeight(spineAim, 0f);
            SetAimWeight(chestAim, 0f);
            SetAimWeight(upperChestAim, 0f);
            SetAimWeight(neckAim, 0f);
            SetAimWeight(headAim, 0f);
            torsoWeight = 0f;
            if (rigBuilder && rigBuilder.enabled)
                rigBuilder.SyncLayers();
        }

        private TwoBoneIKConstraint GetConstraint(AvatarIKGoal goal)
        {
            switch (goal)
            {
                case AvatarIKGoal.LeftFoot: return leftFoot;
                case AvatarIKGoal.RightFoot: return rightFoot;
                case AvatarIKGoal.LeftHand: return leftHand;
                case AvatarIKGoal.RightHand: return rightHand;
                default: return null;
            }
        }

        private static float FiniteClamp01(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value)
                ? 0f
                : Mathf.Clamp01(value);
        }

        private static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }

        private static bool IsFinite(Quaternion value)
        {
            return IsFinite(value.x) && IsFinite(value.y) &&
                IsFinite(value.z) && IsFinite(value.w);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
