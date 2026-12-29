using DeadEarth.Combat;
using UnityEngine;

namespace DeadEarth.Characters
{
    /// <summary>
    /// Humanoid full-body contact constraints. Unity's Humanoid IK pass solves coupled
    /// arm/leg chains from authored goals and hints; this component never owns root motion.
    /// </summary>
    [DefaultExecutionOrder(11000)]
    [DisallowMultipleComponent]
    public sealed class ActorHumanoidContactIK : MonoBehaviour
    {
        [Header("Ground contact")]
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField, Min(0.01f)] private float probeRadius = 0.045f;
        [SerializeField, Min(0.01f)] private float probeUp = 0.22f;
        [SerializeField, Min(0.01f)] private float probeDown = 0.36f;
        [SerializeField, Range(0f, 0.2f)] private float soleOffsetMeters = 0.095f;
        [SerializeField, Range(0.1f, 1f)] private float minimumGroundNormalY = 0.55f;
        [SerializeField, Range(0.01f, 0.5f)] private float contactCaptureGap = 0.19f;
        [SerializeField, Range(0.05f, 1.5f)] private float contactReleaseSpeed = 0.92f;
        [SerializeField, Range(0.05f, 1f)] private float contactCaptureSpeed = 0.34f;
        [SerializeField, Range(0.1f, 1f)] private float maximumLockReachScale = 1.04f;
        [SerializeField, Range(1f, 1.25f)] private float maximumArmReachScale = 1.06f;
        [SerializeField, Range(0.1f, 1f)] private float footPositionWeight = 0.92f;
        [SerializeField, Range(0.1f, 1f)] private float footRotationWeight = 0.78f;
        [SerializeField, Min(0.1f)] private float weightResponse = 16f;

        [Header("Authored hand contacts")]
        [SerializeField, Range(0f, 1f)] private float interactionHandWeight = 0.96f;
        [SerializeField, Range(0f, 1f)] private float weaponSupportHandWeight = 0.92f;

        private static readonly AvatarIKGoal[] IkGoals =
        {
            AvatarIKGoal.LeftFoot, AvatarIKGoal.RightFoot,
            AvatarIKGoal.LeftHand, AvatarIKGoal.RightHand
        };
        private static readonly AvatarIKHint[] IkHints =
        {
            AvatarIKHint.LeftKnee, AvatarIKHint.RightKnee,
            AvatarIKHint.LeftElbow, AvatarIKHint.RightElbow
        };

        private readonly RaycastHit[] groundHits = new RaycastHit[8];
        private Animator animator;
        private ActorEmbodiment embodiment;
        private Transform actorRoot;
        private WeaponController weaponController;
        private ActorAnimationRiggingRuntime animationRiggingRuntime;
        private FootState leftFootState;
        private FootState rightFootState;

        public MotionContactMask CurrentContactMask
        {
            get
            {
                MotionContactMask mask = MotionContactMask.None;
                if (leftFootState.locked) mask |= MotionContactMask.LeftFoot;
                if (rightFootState.locked) mask |= MotionContactMask.RightFoot;
                return mask;
            }
        }

        public bool HasLeftFootLock => leftFootState.locked;
        public bool HasRightFootLock => rightFootState.locked;
        public Vector3 LeftFootLockedWorldPosition => leftFootState.lockedPosition;
        public Vector3 RightFootLockedWorldPosition => rightFootState.lockedPosition;

        private struct FootState
        {
            public bool hasLocalSample;
            public bool locked;
            public Vector3 previousWorldPosition;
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
            if (!actorRoot)
                actorRoot = embodiment ? embodiment.transform : transform.root;
            if (!weaponController)
                weaponController = GetComponentInParent<WeaponController>();
            if (!animationRiggingRuntime)
                animationRiggingRuntime = GetComponent<ActorAnimationRiggingRuntime>();
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0)
                return;
            ResolveOwners();
            if (!IsValidHumanoid())
            {
                ResetFootStates();
                return;
            }

            ResetIKWeights();
            ActorAction action = embodiment ? embodiment.CurrentAction : ActorAction.Idle;
            bool airborneAction = action == ActorAction.Jump ||
                action == ActorAction.Fall || action == ActorAction.Dead;
            bool grounded = embodiment && embodiment.IsGrounded && !airborneAction;
            if (animationRiggingRuntime && animationRiggingRuntime.IsReady)
                animationRiggingRuntime.UpdateTorsoAim(action);

            ApplyFoot(
                HumanBodyBones.LeftUpperLeg,
                HumanBodyBones.LeftLowerLeg,
                HumanBodyBones.LeftFoot,
                AvatarIKGoal.LeftFoot,
                AvatarIKHint.LeftKnee,
                ref leftFootState,
                grounded);

            ApplyFoot(
                HumanBodyBones.RightUpperLeg,
                HumanBodyBones.RightLowerLeg,
                HumanBodyBones.RightFoot,
                AvatarIKGoal.RightFoot,
                AvatarIKHint.RightKnee,
                ref rightFootState,
                grounded);

            ApplyAuthoredHandGoals(action);
            if (animationRiggingRuntime && animationRiggingRuntime.IsReady)
                animationRiggingRuntime.SyncAfterHumanoidGoals();
        }

        private bool IsValidHumanoid()
        {
            return animator && animator.enabled && animator.isHuman &&
                animator.avatar && animator.avatar.isValid && animator.avatar.isHuman &&
                animator.runtimeAnimatorController;
        }

        private void ApplyFoot(
            HumanBodyBones upperBone,
            HumanBodyBones lowerBone,
            HumanBodyBones footBone,
            AvatarIKGoal goal,
            AvatarIKHint hint,
            ref FootState state,
            bool grounded)
        {
            Transform upper = animator.GetBoneTransform(upperBone);
            Transform lower = animator.GetBoneTransform(lowerBone);
            Transform foot = animator.GetBoneTransform(footBone);
            if (!grounded || !upper || !lower || !foot)
            {
                state.locked = false;
                state.weight = Mathf.MoveTowards(state.weight, 0f, Time.deltaTime * weightResponse);
                return;
            }

            // A planted foot is nearly stationary in world space even while the
            // actor root advances. Actor-local velocity would invert this signal.
            Vector3 currentWorldFootPosition = foot.position;
            float delta = Mathf.Max(Time.deltaTime, 0.0001f);
            float worldFootSpeed = state.hasLocalSample
                ? Vector3.Distance(currentWorldFootPosition, state.previousWorldPosition) / delta
                : 0f;
            state.previousWorldPosition = currentWorldFootPosition;
            state.hasLocalSample = true;

            if (!TryFindGround(foot.position, out RaycastHit groundHit))
            {
                state.locked = false;
                state.weight = Mathf.MoveTowards(state.weight, 0f, Time.deltaTime * weightResponse);
                return;
            }

            float groundGap = Vector3.Dot(foot.position - groundHit.point, groundHit.normal);
            Vector3 correctedPosition = foot.position -
                groundHit.normal * (groundGap - soleOffsetMeters);
            Quaternion correctedRotation =
                Quaternion.FromToRotation(foot.up, groundHit.normal) * foot.rotation;

            if (!state.locked && worldFootSpeed <= contactCaptureSpeed &&
                groundGap >= -0.08f && groundGap <= contactCaptureGap)
            {
                state.locked = true;
                state.lockedPosition = correctedPosition;
                state.lockedRotation = correctedRotation;
            }

            if (state.locked)
            {
                float legReach = Vector3.Distance(upper.position, lower.position) +
                    Vector3.Distance(lower.position, foot.position);
                bool overReach = legReach > 0.01f &&
                    Vector3.Distance(upper.position, state.lockedPosition) >
                    legReach * maximumLockReachScale;
                bool liftOff = worldFootSpeed >= contactReleaseSpeed &&
                    groundGap > contactCaptureGap * 0.72f;
                if (overReach || liftOff)
                    state.locked = false;
            }

            Vector3 targetPosition = state.locked ? state.lockedPosition : correctedPosition;
            Quaternion targetRotation = state.locked ? state.lockedRotation : correctedRotation;
            state.weight = Mathf.MoveTowards(state.weight, 1f,
                Time.deltaTime * weightResponse);

            SetGoal(goal, hint, targetPosition, lower.position,
                targetRotation, footPositionWeight * state.weight,
                footRotationWeight * state.weight);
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
                    ApplyHandTarget(
                        AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow,
                        HumanBodyBones.LeftHand, interaction.LeftHand,
                        interaction.LeftElbowHint, interactionHandWeight);
                    ApplyHandTarget(
                        AvatarIKGoal.RightHand, AvatarIKHint.RightElbow,
                        HumanBodyBones.RightHand, interaction.RightHand,
                        interaction.RightElbowHint, interactionHandWeight);
                    return;
                }
            }

            bool weaponPose = action == ActorAction.Idle || action == ActorAction.Aim ||
                action == ActorAction.Fire || action == ActorAction.Walk ||
                action == ActorAction.Run || action == ActorAction.Crouch ||
                action == ActorAction.Listen || action == ActorAction.Search;
            if (!weaponPose || !weaponController || weaponController.IsReloading ||
                !weaponController.WeaponVisualRoot)
                return;

            ActorWeaponGripTargets grips =
                weaponController.WeaponVisualRoot.GetComponentInChildren<ActorWeaponGripTargets>(true);
            Transform currentLeftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            if (grips && grips.LeftSupportHand &&
                (!currentLeftHand || !grips.LeftSupportHand.IsChildOf(currentLeftHand)))
            {
                ApplyHandTarget(
                    AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow,
                    HumanBodyBones.LeftHand, grips.LeftSupportHand,
                    grips.LeftElbowHint, weaponSupportHandWeight);
            }
        }

        private void ApplyHandTarget(
            AvatarIKGoal goal,
            AvatarIKHint hint,
            HumanBodyBones handBone,
            Transform target,
            Transform elbowHint,
            float weight)
        {
            Transform hand = animator.GetBoneTransform(handBone);
            HumanBodyBones upperArmBone = goal == AvatarIKGoal.LeftHand
                ? HumanBodyBones.LeftUpperArm
                : HumanBodyBones.RightUpperArm;
            HumanBodyBones lowerArmBone = goal == AvatarIKGoal.LeftHand
                ? HumanBodyBones.LeftLowerArm
                : HumanBodyBones.RightLowerArm;
            Transform upperArm = animator.GetBoneTransform(upperArmBone);
            Transform lowerArm = animator.GetBoneTransform(lowerArmBone);
            if (!target || !hand || !upperArm || !lowerArm)
                return;

            // Fade the hand constraint before the target exceeds the measured
            // two-segment arm reach. This prevents a distant socket from
            // asking the Humanoid solver to over-extend the shoulder/elbow.
            float armReach = Vector3.Distance(upperArm.position, lowerArm.position) +
                Vector3.Distance(lowerArm.position, hand.position);
            if (armReach <= 0.01f)
                return;
            float reachRatio = Vector3.Distance(upperArm.position, target.position) / armReach;
            if (float.IsNaN(reachRatio) || float.IsInfinity(reachRatio) ||
                reachRatio >= maximumArmReachScale)
                return;
            float reachFade = Mathf.Clamp01(
                (maximumArmReachScale - reachRatio) /
                Mathf.Max(0.001f, maximumArmReachScale - 1f));
            float boundedWeight = Mathf.Clamp01(weight) * reachFade;
            if (boundedWeight <= 0.01f)
                return;

            Vector3 hintPosition = elbowHint
                ? elbowHint.position
                : hand.position + transform.right *
                    (goal == AvatarIKGoal.LeftHand ? -0.22f : 0.22f);

            SetGoal(goal, hint, target.position, hintPosition,
                target.rotation, boundedWeight, boundedWeight);
        }

        private void SetGoal(
            AvatarIKGoal goal,
            AvatarIKHint hint,
            Vector3 position,
            Vector3 hintPosition,
            Quaternion rotation,
            float positionWeight,
            float rotationWeight)
        {
            float p = Mathf.Clamp01(positionWeight);
            float r = Mathf.Clamp01(rotationWeight);
            if (animationRiggingRuntime && animationRiggingRuntime.IsReady &&
                animationRiggingRuntime.TrySetGoal(
                    goal, hint, position, hintPosition, rotation, p, r))
                return;

            animator.SetIKPositionWeight(goal, p);
            animator.SetIKRotationWeight(goal, r);
            animator.SetIKPosition(goal, position);
            animator.SetIKRotation(goal, rotation);
            animator.SetIKHintPositionWeight(hint, p);
            animator.SetIKHintPosition(hint, hintPosition);
        }

        private void ResetIKWeights()
        {
            if (animationRiggingRuntime && animationRiggingRuntime.IsReady)
                animationRiggingRuntime.ResetLimbWeights();

            for (int i = 0; i < IkGoals.Length; i++)
            {
                animator.SetIKPositionWeight(IkGoals[i], 0f);
                animator.SetIKRotationWeight(IkGoals[i], 0f);
            }

            for (int i = 0; i < IkHints.Length; i++)
                animator.SetIKHintPositionWeight(IkHints[i], 0f);
        }

        private void ResetFootStates()
        {
            leftFootState = default;
            rightFootState = default;
        }

        private void OnDisable()
        {
            ResetFootStates();
            if (animationRiggingRuntime)
                animationRiggingRuntime.ResetLimbWeights();
        }
    }
}
