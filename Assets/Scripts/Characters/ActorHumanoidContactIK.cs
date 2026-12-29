using DeadEarth.Combat;
using UnityEngine;

namespace DeadEarth.Characters
{
    /// <summary>
    /// Humanoid contact layer using Unity's native Animator IK pass. It never owns
    /// root motion and only drives hand targets that have been explicitly authored.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ActorHumanoidContactIK : MonoBehaviour
    {
        [Header("Ground contact")]
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField, Min(0.01f)] private float probeRadius = 0.045f;
        [SerializeField, Min(0.01f)] private float probeUp = 0.22f;
        [SerializeField, Min(0.01f)] private float probeDown = 0.36f;
        [SerializeField, Range(0f, 0.2f)] private float soleOffsetMeters = 0.035f;
        [SerializeField, Range(0.1f, 1f)] private float minimumGroundNormalY = 0.55f;
        [SerializeField, Range(0.01f, 0.5f)] private float contactCaptureGap = 0.19f;
        [SerializeField, Range(0.05f, 1.5f)] private float contactReleaseSpeed = 0.92f;
        [SerializeField, Range(0.05f, 1f)] private float contactCaptureSpeed = 0.34f;
        [SerializeField, Range(0.1f, 1f)] private float maximumLockReachScale = 1.04f;
        [SerializeField, Range(0.1f, 1f)] private float footPositionWeight = 0.92f;
        [SerializeField, Range(0.1f, 1f)] private float footRotationWeight = 0.78f;
        [SerializeField, Min(0.1f)] private float weightResponse = 16f;

        [Header("Authored hand contacts")]
        [SerializeField, Range(0f, 1f)] private float interactionHandWeight = 0.96f;
        [SerializeField, Range(0f, 1f)] private float weaponSupportHandWeight = 0.92f;
        [SerializeField, Range(0f, 1f)] private float elbowHintWeight = 0.7f;

        private readonly RaycastHit[] groundHits = new RaycastHit[8];
        private Animator animator;
        private ActorEmbodiment embodiment;
        private Transform actorRoot;
        private WeaponController weaponController;
        private float leftLegReach;
        private float rightLegReach;
        private FootState leftFootState;
        private FootState rightFootState;

        private struct FootState
        {
            public bool hasLocalSample;
            public bool locked;
            public Vector3 previousLocalPosition;
            public Vector3 lockedPosition;
            public Quaternion lockedRotation;
            public float weight;
        }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            ResolveOwners();
        }

        private void ResolveOwners()
        {
            if (!animator)
                animator = GetComponent<Animator>();
            if (!embodiment)
                embodiment = GetComponentInParent<ActorEmbodiment>();
            if (!actorRoot && embodiment)
                actorRoot = embodiment.transform;
            if (!weaponController)
                weaponController = GetComponentInParent<WeaponController>();

            if (animator && animator.isHuman)
            {
                if (leftLegReach <= 0f)
                    leftLegReach = MeasureLegReach(
                        HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
                if (rightLegReach <= 0f)
                    rightLegReach = MeasureLegReach(
                        HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
            }
        }

        private float MeasureLegReach(
            HumanBodyBones upperBone, HumanBodyBones lowerBone, HumanBodyBones footBone)
        {
            Transform upper = animator.GetBoneTransform(upperBone);
            Transform lower = animator.GetBoneTransform(lowerBone);
            Transform foot = animator.GetBoneTransform(footBone);
            if (!upper || !lower || !foot)
                return 0f;

            return Vector3.Distance(upper.position, lower.position) +
                Vector3.Distance(lower.position, foot.position);
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0)
                return;

            ResolveOwners();
            if (!IsValidHumanoid())
            {
                ClearAllWeights();
                ResetFootStates();
                return;
            }

            ActorAction action = embodiment ? embodiment.CurrentAction : ActorAction.Idle;
            bool airborneAction = action == ActorAction.Jump ||
                action == ActorAction.Fall || action == ActorAction.Dead;
            bool grounded = embodiment && embodiment.IsGrounded && !airborneAction;

            ApplyFoot(AvatarIKGoal.LeftFoot, HumanBodyBones.LeftFoot,
                HumanBodyBones.LeftUpperLeg, ref leftFootState, leftLegReach, grounded);
            ApplyFoot(AvatarIKGoal.RightFoot, HumanBodyBones.RightFoot,
                HumanBodyBones.RightUpperLeg, ref rightFootState, rightLegReach, grounded);
            ApplyAuthoredHandGoals(action);
        }

        private bool IsValidHumanoid()
        {
            return animator && animator.enabled && animator.isHuman &&
                animator.avatar && animator.avatar.isValid && animator.avatar.isHuman &&
                animator.runtimeAnimatorController;
        }

        private void ApplyFoot(
            AvatarIKGoal goal,
            HumanBodyBones footBone,
            HumanBodyBones upperLegBone,
            ref FootState state,
            float legReach,
            bool grounded)
        {
            animator.SetIKPositionWeight(goal, 0f);
            animator.SetIKRotationWeight(goal, 0f);

            Transform footTransform = animator.GetBoneTransform(footBone);
            if (!grounded || !footTransform)
            {
                state.locked = false;
                state.weight = Mathf.MoveTowards(state.weight, 0f, Time.deltaTime * weightResponse);
                return;
            }

            Vector3 localFootPosition = footTransform.localPosition;
            float delta = Mathf.Max(Time.deltaTime, 0.0001f);
            float localFootSpeed = state.hasLocalSample
                ? Vector3.Distance(localFootPosition, state.previousLocalPosition) / delta
                : 0f;
            state.previousLocalPosition = localFootPosition;
            state.hasLocalSample = true;

            Vector3 animatedPosition = animator.GetIKPosition(goal);
            Quaternion animatedRotation = animator.GetIKRotation(goal);
            if (!TryFindGround(animatedPosition, out RaycastHit groundHit))
            {
                state.locked = false;
                state.weight = Mathf.MoveTowards(state.weight, 0f, Time.deltaTime * weightResponse);
                return;
            }

            float groundGap = Vector3.Dot(animatedPosition - groundHit.point, groundHit.normal);
            Vector3 correctedPosition = animatedPosition -
                groundHit.normal * (groundGap - soleOffsetMeters);
            Quaternion correctedRotation =
                Quaternion.FromToRotation(animatedRotation * Vector3.up, groundHit.normal) *
                animatedRotation;

            if (!state.locked && localFootSpeed <= contactCaptureSpeed &&
                groundGap >= -0.08f && groundGap <= contactCaptureGap)
            {
                state.locked = true;
                state.lockedPosition = correctedPosition;
                state.lockedRotation = correctedRotation;
            }

            if (state.locked)
            {
                Transform upperLeg = animator.GetBoneTransform(upperLegBone);
                float maxReach = legReach > 0.01f ? legReach * maximumLockReachScale : 0f;
                bool overReach = upperLeg && maxReach > 0f &&
                    Vector3.Distance(upperLeg.position, state.lockedPosition) > maxReach;
                bool liftOff = localFootSpeed >= contactReleaseSpeed &&
                    groundGap > contactCaptureGap * 0.72f;
                if (overReach || liftOff || !grounded)
                    state.locked = false;
            }

            Vector3 targetPosition = state.locked ? state.lockedPosition : correctedPosition;
            Quaternion targetRotation = state.locked ? state.lockedRotation : correctedRotation;
            state.weight = Mathf.MoveTowards(state.weight, 1f,
                Time.deltaTime * weightResponse);

            animator.SetIKPosition(goal, targetPosition);
            animator.SetIKRotation(goal, targetRotation);
            animator.SetIKPositionWeight(goal, footPositionWeight * state.weight);
            animator.SetIKRotationWeight(goal, footRotationWeight * state.weight);
        }

        private bool TryFindGround(Vector3 footPosition, out RaycastHit bestHit)
        {
            bestHit = default;
            Vector3 origin = footPosition + Vector3.up * probeUp;
            float distance = probeUp + probeDown;
            int count = Physics.SphereCastNonAlloc(
                origin, probeRadius, Vector3.down, groundHits, distance,
                groundMask, QueryTriggerInteraction.Ignore);

            float nearest = float.PositiveInfinity;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = groundHits[i];
                Collider collider = candidate.collider;
                if (!collider || collider.isTrigger)
                    continue;

                Transform hitTransform = collider.transform;
                if (actorRoot && (hitTransform == actorRoot || hitTransform.IsChildOf(actorRoot)))
                    continue;
                if (candidate.normal.y < minimumGroundNormalY || candidate.distance >= nearest)
                    continue;

                nearest = candidate.distance;
                bestHit = candidate;
                found = true;
            }

            return found;
        }

        private void ApplyAuthoredHandGoals(ActorAction action)
        {
            SetHandWeightsToZero();

            if (!embodiment || action == ActorAction.Reload ||
                action == ActorAction.Swap || action == ActorAction.Jump ||
                action == ActorAction.Fall || action == ActorAction.Dead)
                return;

            bool interactionAction = action == ActorAction.Interact ||
                action == ActorAction.Pickup || action == ActorAction.Carry ||
                action == ActorAction.Inspect;
            if (interactionAction && embodiment.CurrentFocusTarget)
            {
                ActorInteractionIKTarget interaction =
                    embodiment.CurrentFocusTarget.GetComponentInParent<ActorInteractionIKTarget>();
                if (interaction)
                {
                    ApplyHandTarget(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow,
                        interaction.LeftHand, interaction.LeftElbowHint, interactionHandWeight);
                    ApplyHandTarget(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow,
                        interaction.RightHand, interaction.RightElbowHint, interactionHandWeight);
                    return;
                }
            }

            bool weaponPose = action == ActorAction.Aim || action == ActorAction.Fire ||
                action == ActorAction.Walk || action == ActorAction.Run ||
                action == ActorAction.Crouch;
            if (!weaponPose || !weaponController || weaponController.IsReloading ||
                !weaponController.WeaponVisualRoot)
                return;

            ActorWeaponGripTargets grips =
                weaponController.WeaponVisualRoot.GetComponentInChildren<ActorWeaponGripTargets>(true);
            Transform currentLeftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            if (grips && grips.LeftSupportHand &&
                (!currentLeftHand || !grips.LeftSupportHand.IsChildOf(currentLeftHand)))
            {
                ApplyHandTarget(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow,
                    grips.LeftSupportHand, grips.LeftElbowHint, weaponSupportHandWeight);
            }
        }

        private void ApplyHandTarget(
            AvatarIKGoal goal,
            AvatarIKHint hint,
            Transform target,
            Transform hintTarget,
            float weight)
        {
            if (!target)
                return;

            float boundedWeight = Mathf.Clamp01(weight);
            animator.SetIKPosition(goal, target.position);
            animator.SetIKRotation(goal, target.rotation);
            animator.SetIKPositionWeight(goal, boundedWeight);
            animator.SetIKRotationWeight(goal, boundedWeight);

            if (hintTarget)
            {
                animator.SetIKHintPosition(hint, hintTarget.position);
                animator.SetIKHintPositionWeight(hint, elbowHintWeight * boundedWeight);
            }
        }

        private void SetHandWeightsToZero()
        {
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
            animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
            animator.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
            animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
            animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f);
        }

        private void ClearAllWeights()
        {
            if (!animator)
                return;

            animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, 0f);
            animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, 0f);
            animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, 0f);
            animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, 0f);
            SetHandWeightsToZero();
        }

        private void ResetFootStates()
        {
            leftFootState = default;
            rightFootState = default;
        }

        private void OnDisable()
        {
            ClearAllWeights();
            ResetFootStates();
        }
    }
}
