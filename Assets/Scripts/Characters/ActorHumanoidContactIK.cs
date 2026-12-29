using DeadEarth.Combat;
using UnityEngine;

namespace DeadEarth.Characters
{
    /// <summary>
    /// Humanoid two-bone contact solver. It runs after ActorEmbodiment's procedural
    /// pose pass so final foot/hand contacts are not overwritten by later pose layers.
    /// It never owns root motion and only drives explicitly-authored hand targets.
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
        [SerializeField, Range(0.1f, 1f)] private float footPositionWeight = 0.92f;
        [SerializeField, Range(0.1f, 1f)] private float footRotationWeight = 0.78f;
        [SerializeField, Min(0.1f)] private float weightResponse = 16f;

        [Header("Authored hand contacts")]
        [SerializeField, Range(0f, 1f)] private float interactionHandWeight = 0.96f;
        [SerializeField, Range(0f, 1f)] private float weaponSupportHandWeight = 0.92f;

        private readonly RaycastHit[] groundHits = new RaycastHit[8];
        private Animator animator;
        private ActorEmbodiment embodiment;
        private Transform actorRoot;
        private WeaponController weaponController;
        private FootState leftFootState;
        private FootState rightFootState;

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
            if (!actorRoot && embodiment)
                actorRoot = embodiment.transform;
            if (!weaponController)
                weaponController = GetComponentInParent<WeaponController>();
        }

        private void LateUpdate()
        {
            ResolveOwners();
            if (!IsValidHumanoid())
            {
                ResetFootStates();
                return;
            }

            ActorAction action = embodiment ? embodiment.CurrentAction : ActorAction.Idle;
            bool airborneAction = action == ActorAction.Jump ||
                action == ActorAction.Fall || action == ActorAction.Dead;
            bool grounded = embodiment && embodiment.IsGrounded && !airborneAction;

            ApplyFoot(
                HumanBodyBones.LeftUpperLeg,
                HumanBodyBones.LeftLowerLeg,
                HumanBodyBones.LeftFoot,
                ref leftFootState,
                grounded);

            ApplyFoot(
                HumanBodyBones.RightUpperLeg,
                HumanBodyBones.RightLowerLeg,
                HumanBodyBones.RightFoot,
                ref rightFootState,
                grounded);

            ApplyAuthoredHandGoals(action);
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

            SolveTwoBone(
                upper, lower, foot, targetPosition, lower.position,
                footPositionWeight * state.weight, targetRotation,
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
                        HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm,
                        HumanBodyBones.LeftHand, interaction.LeftHand,
                        interaction.LeftElbowHint, interactionHandWeight);
                    ApplyHandTarget(
                        HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm,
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
                    HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm,
                    HumanBodyBones.LeftHand, grips.LeftSupportHand,
                    grips.LeftElbowHint, weaponSupportHandWeight);
            }
        }

        private void ApplyHandTarget(
            HumanBodyBones upperBone,
            HumanBodyBones lowerBone,
            HumanBodyBones handBone,
            Transform target,
            Transform elbowHint,
            float weight)
        {
            if (!target)
                return;

            Transform upper = animator.GetBoneTransform(upperBone);
            Transform lower = animator.GetBoneTransform(lowerBone);
            Transform hand = animator.GetBoneTransform(handBone);
            if (!upper || !lower || !hand)
                return;

            SolveTwoBone(
                upper, lower, hand, target.position,
                elbowHint ? elbowHint.position : lower.position,
                weight, target.rotation, weight);
        }

        /// <summary>
        /// Law-of-cosines 2-bone solve in world space. Rotations are blended from the
        /// post-Animator/post-Embodiment pose; root transforms are never translated.
        /// </summary>
        private static void SolveTwoBone(
            Transform root,
            Transform mid,
            Transform tip,
            Vector3 targetPosition,
            Vector3 bendHint,
            float positionWeight,
            Quaternion targetRotation,
            float rotationWeight)
        {
            float weight = Mathf.Clamp01(positionWeight);
            if (!root || !mid || !tip || weight <= 0.0001f)
                return;

            Vector3 rootPosition = root.position;
            Vector3 midVector = mid.position - rootPosition;
            Vector3 tipVector = tip.position - mid.position;
            float upperLength = midVector.magnitude;
            float lowerLength = tipVector.magnitude;
            if (upperLength <= 0.001f || lowerLength <= 0.001f)
                return;

            Vector3 toTarget = targetPosition - rootPosition;
            float rawDistance = toTarget.magnitude;
            if (rawDistance <= 0.001f)
                return;

            float minimumDistance = Mathf.Abs(upperLength - lowerLength) + 0.001f;
            float maximumDistance = upperLength + lowerLength - 0.001f;
            float distance = Mathf.Clamp(rawDistance, minimumDistance, maximumDistance);
            Vector3 direction = toTarget / rawDistance;
            Vector3 reachableTarget = rootPosition + direction * distance;

            Vector3 bendDirection = Vector3.ProjectOnPlane(bendHint - rootPosition, direction);
            if (bendDirection.sqrMagnitude < 0.0001f)
                bendDirection = Vector3.ProjectOnPlane(midVector, direction);
            if (bendDirection.sqrMagnitude < 0.0001f)
                bendDirection = Vector3.Cross(direction, root.up);
            if (bendDirection.sqrMagnitude < 0.0001f)
                bendDirection = Vector3.Cross(direction, Vector3.forward);
            bendDirection.Normalize();

            float along = (upperLength * upperLength - lowerLength * lowerLength +
                distance * distance) / (2f * distance);
            float height = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
            Vector3 desiredMid = rootPosition + direction * along + bendDirection * height;

            Quaternion rootDelta = Quaternion.FromToRotation(midVector, desiredMid - rootPosition);
            root.rotation = Quaternion.Slerp(root.rotation, rootDelta * root.rotation, weight);

            Vector3 currentTipVector = tip.position - mid.position;
            Vector3 desiredTipVector = reachableTarget - mid.position;
            if (currentTipVector.sqrMagnitude > 0.0001f &&
                desiredTipVector.sqrMagnitude > 0.0001f)
            {
                Quaternion midDelta = Quaternion.FromToRotation(currentTipVector, desiredTipVector);
                mid.rotation = Quaternion.Slerp(mid.rotation, midDelta * mid.rotation, weight);
            }

            float boundedRotationWeight = Mathf.Clamp01(rotationWeight);
            if (boundedRotationWeight > 0f)
                tip.rotation = Quaternion.Slerp(tip.rotation, targetRotation, boundedRotationWeight);
        }

        private void ResetFootStates()
        {
            leftFootState = default;
            rightFootState = default;
        }

        private void OnDisable()
        {
            ResetFootStates();
        }
    }
}
