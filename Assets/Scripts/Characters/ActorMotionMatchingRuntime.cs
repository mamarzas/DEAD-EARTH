using UnityEngine;

namespace DeadEarth.Characters
{
    /// <summary>
    /// Runtime query adapter for the offline-baked motion matching database.
    /// FieldActor remains responsible for semantic state selection and root
    /// translation. This component only chooses a compatible in-place motion clip.
    /// </summary>
    [DefaultExecutionOrder(12000)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class ActorMotionMatchingRuntime : MonoBehaviour
    {
        private const float SearchIntervalSeconds = 0.10f;
        private const float TransitionSeconds = 0.12f;
        private const float MinimumSearchSpeed = 0.12f;
        private const float MinimumClipSwitchIntervalSeconds = 0.28f;
        private const float MinimumTimeReanchorIntervalSeconds = 0.48f;
        private const float MaximumSamplePhaseError = 0.16f;
        private const int CandidateShortlistCapacity = 64;

        [SerializeField] private MotionMatchingDatabase database;
        [SerializeField, Min(0f)] private float poseWeight = 1f;
        [SerializeField, Min(0f)] private float velocityWeight = 0.35f;
        [SerializeField, Min(0f)] private float trajectoryWeight = 1.8f;
        [SerializeField, Min(0f)] private float contactWeight = 4.5f;
        [SerializeField, Min(0f)] private float continuityWeight = 0.65f;
        [SerializeField, Min(0.01f)] private float minimumSameClipSeparation = 0.12f;

        private Animator animator;
        private ActorEmbodiment embodiment;
        private ThirdPersonExplorer movement;
        private ActorHumanoidContactIK contactIk;
        private Transform[] poseTransforms;
        private MotionMatchingCandidate[] candidates;
        private int[] fullStateHashes;
        private int[] shortStateHashes;
        private int[] shortlistIndices;
        private float[] shortlistCosts;
        private float[] pose;
        private float[] velocity;
        private float[] trajectory;
        private float[] previousPose;
        private bool hasPreviousPose;
        private Quaternion previousRootRotation;
        private bool hasPreviousRootRotation;
        private float nextSearchTime;
        private int currentClipIndex = -1;
        private float lastClipSwitchTime = float.NegativeInfinity;
        private float lastTimeReanchorTime = float.NegativeInfinity;

        public bool IsDatabaseReady { get; private set; }
        public MotionMatchingDatabase Database => database;
        public int CurrentClipIndex => currentClipIndex;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            embodiment = GetComponentInParent<ActorEmbodiment>();
            movement = GetComponentInParent<ThirdPersonExplorer>();
            contactIk = GetComponent<ActorHumanoidContactIK>();
        }

        private void OnEnable()
        {
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            IsDatabaseReady = false;
            if (!animator)
                animator = GetComponent<Animator>();
            if (!embodiment)
                embodiment = GetComponentInParent<ActorEmbodiment>();
            if (!movement)
                movement = GetComponentInParent<ThirdPersonExplorer>();
            if (!contactIk)
                contactIk = GetComponent<ActorHumanoidContactIK>();
            if (!database || !animator || !animator.avatar ||
                !animator.avatar.isValid || !animator.avatar.isHuman)
                return;
            if (!database.Validate(out string error))
            {
                Debug.LogWarning("[Motion Matching] Database rejected: " + error, this);
                return;
            }
            if (!database.MatchesRig(animator))
            {
                Debug.LogWarning(
                    "[Motion Matching] Baked rig signature does not match the live Animator Avatar map.",
                    this);
                return;
            }

            HumanBodyBones[] bones = database.PoseBones;
            poseTransforms = new Transform[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                poseTransforms[i] = animator.GetBoneTransform(bones[i]);
                if (!poseTransforms[i])
                {
                    Debug.LogWarning("[Motion Matching] Avatar is missing mapped pose bone " +
                        bones[i] + "; search disabled.", this);
                    return;
                }
            }

            try
            {
                candidates = database.CreateCandidateCache();
                MotionMatchingClipRecord[] clips = database.Clips;
                fullStateHashes = new int[clips.Length];
                shortStateHashes = new int[clips.Length];
                string layerPath = animator.GetLayerName(0);
                for (int i = 0; i < clips.Length; i++)
                {
                    if (clips[i] == null || string.IsNullOrWhiteSpace(clips[i].stateName))
                        throw new System.InvalidOperationException(
                            "Motion Matching clip state name is missing at index " + i + ".");
                    shortStateHashes[i] = Animator.StringToHash(clips[i].stateName);
                    fullStateHashes[i] = Animator.StringToHash(
                        layerPath + "." + clips[i].stateName);
                }

                int shortlistCapacity = Mathf.Min(CandidateShortlistCapacity, candidates.Length);
                shortlistIndices = new int[shortlistCapacity];
                shortlistCosts = new float[shortlistCapacity];
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[Motion Matching] Candidate cache rejected: " +
                    exception.Message, this);
                return;
            }

            pose = new float[database.PoseDimension];
            velocity = new float[database.VelocityDimension];
            trajectory = new float[database.TrajectoryDimension];
            previousPose = new float[database.PoseDimension];
            IsDatabaseReady = true;
        }

        public void Bind(MotionMatchingDatabase value)
        {
            database = value;
            InitializeDatabase();
        }

        private void Update()
        {
            if (!IsDatabaseReady || !animator || !animator.isHuman ||
                !animator.runtimeAnimatorController || !embodiment)
                return;

            ActorAction action = embodiment.CurrentAction;
            if (!embodiment.IsGrounded ||
                (action != ActorAction.Walk && action != ActorAction.Run &&
                 action != ActorAction.Crouch))
            {
                hasPreviousPose = false;
                hasPreviousRootRotation = false;
                return;
            }

            float speed = movement ? movement.MeasuredGroundSpeed : embodiment.GroundSpeed;
            if (speed < MinimumSearchSpeed)
            {
                hasPreviousPose = false;
                return;
            }

            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            CapturePose();
            if (hasPreviousPose)
            {
                for (int i = 0; i < pose.Length; i++)
                    velocity[i] = (pose[i] - previousPose[i]) / deltaTime;
            }
            else
            {
                System.Array.Clear(velocity, 0, velocity.Length);
            }

            // Preserve raw, root-relative pose for the next finite-difference step.
            // Query normalization is applied only after the history buffer is updated.
            System.Array.Copy(pose, previousPose, pose.Length);
            hasPreviousPose = true;
            Vector3 worldPlanarVelocity = movement
                ? movement.PlanarVelocity
                : transform.forward * speed;
            BuildTrajectory(worldPlanarVelocity, deltaTime);
            database.NormalizeQuery(pose, velocity, trajectory);

            if (Time.time < nextSearchTime)
                return;
            nextSearchTime = Time.time + SearchIntervalSeconds;

            int actionTag = action == ActorAction.Crouch ? 3 :
                action == ActorAction.Run ? 2 : 1;
            MotionMatchingWeights weights = new MotionMatchingWeights(
                poseWeight, velocityWeight, trajectoryWeight,
                contactWeight, continuityWeight);

            MotionContactMask contacts = contactIk
                ? contactIk.CurrentContactMask : MotionContactMask.None;

            float currentClipTime = 0f;
            if (currentClipIndex >= 0 && currentClipIndex < database.Clips.Length)
            {
                MotionMatchingClipRecord currentClip = database.Clips[currentClipIndex];
                AnimatorStateInfo playback = animator.IsInTransition(0)
                    ? animator.GetNextAnimatorStateInfo(0)
                    : animator.GetCurrentAnimatorStateInfo(0);
                int currentShortHash = shortStateHashes[currentClipIndex];
                int currentFullHash = fullStateHashes[currentClipIndex];
                if (playback.shortNameHash == currentShortHash ||
                    playback.fullPathHash == currentFullHash)
                    currentClipTime = Mathf.Repeat(playback.normalizedTime, 1f) *
                        currentClip.durationSeconds;
            }

            if (!MotionMatchingSearchCore.TryFindBestMatchCoarse(
                pose, velocity, trajectory, contacts,
                database.PoseFeatures, database.VelocityFeatures,
                database.TrajectoryFeatures, candidates,
                database.PoseDimension, database.VelocityDimension,
                database.TrajectoryDimension, actionTag,
                currentClipIndex, currentClipTime,
                minimumSameClipSeparation, weights,
                shortlistIndices, shortlistCosts,
                out MotionMatchingMatch match))
                return;

            ApplyMatch(match);
        }

        private void CapturePose()
        {
            Transform root = animator.transform;
            Quaternion inverseRoot = Quaternion.Inverse(root.rotation);
            int cursor = 0;

            for (int i = 0; i < poseTransforms.Length; i++)
            {
                Transform bone = poseTransforms[i];
                Vector3 localPosition = root.InverseTransformPoint(bone.position);
                Quaternion localRotation = inverseRoot * bone.rotation;
                Vector3 rotationVector = QuaternionToRotationVector(localRotation);

                pose[cursor++] = localPosition.x;
                pose[cursor++] = localPosition.y;
                pose[cursor++] = localPosition.z;
                pose[cursor++] = rotationVector.x;
                pose[cursor++] = rotationVector.y;
                pose[cursor++] = rotationVector.z;
            }
        }

        private void BuildTrajectory(Vector3 worldPlanarVelocity, float deltaTime)
        {
            Transform root = animator.transform;
            float yawRate = 0f;
            if (hasPreviousRootRotation)
                yawRate = Mathf.DeltaAngle(
                    previousRootRotation.eulerAngles.y, root.eulerAngles.y) / deltaTime;
            previousRootRotation = root.rotation;
            hasPreviousRootRotation = true;

            Vector3 localVelocity = root.InverseTransformDirection(worldPlanarVelocity);
            localVelocity.y = 0f;
            const float h0 = 0.20f;
            const float h1 = 0.40f;
            const float h2 = 0.60f;
            WriteTrajectoryHorizon(0, localVelocity, yawRate, h0);
            WriteTrajectoryHorizon(3, localVelocity, yawRate, h1);
            WriteTrajectoryHorizon(6, localVelocity, yawRate, h2);
        }

        private void WriteTrajectoryHorizon(
            int offset, Vector3 localVelocity, float yawRate, float horizon)
        {
            trajectory[offset] = localVelocity.x * horizon;
            trajectory[offset + 1] = localVelocity.z * horizon;
            trajectory[offset + 2] = yawRate * Mathf.Deg2Rad * horizon;
        }

        private void ApplyMatch(MotionMatchingMatch match)
        {
            if (match.ClipIndex < 0 || match.ClipIndex >= database.Clips.Length)
                return;

            MotionMatchingClipRecord clip = database.Clips[match.ClipIndex];
            int stateHash = fullStateHashes[match.ClipIndex];
            int shortStateHash = shortStateHashes[match.ClipIndex];
            if (!animator.HasState(0, stateHash))
                return;

            AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
            bool currentMatches = current.fullPathHash == stateHash ||
                current.shortNameHash == shortStateHash;
            bool inTransition = animator.IsInTransition(0);
            bool nextMatches = false;
            AnimatorStateInfo next = default;
            if (inTransition)
            {
                next = animator.GetNextAnimatorStateInfo(0);
                nextMatches = next.fullPathHash == stateHash ||
                    next.shortNameHash == shortStateHash;
            }

            // CrossFadeInFixedTime's fourth argument is an absolute state offset
            // in seconds, not normalized time. Keep both representations explicit:
            // seconds for the Animator call and normalized phase for circular comparison.
            float targetFixedTimeOffset = Mathf.Repeat(
                match.TimeSeconds, Mathf.Max(0.01f, clip.durationSeconds));
            float targetNormalizedTime = targetFixedTimeOffset /
                Mathf.Max(0.01f, clip.durationSeconds);
            bool changingClip = currentClipIndex != match.ClipIndex;
            if (changingClip && currentClipIndex >= 0 &&
                currentClipIndex < database.Clips.Length &&
                database.Clips[currentClipIndex].actionTag == clip.actionTag &&
                Time.time - lastClipSwitchTime < MinimumClipSwitchIntervalSeconds &&
                !currentMatches && !nextMatches)
            {
                return;
            }

            if (!currentMatches && !nextMatches)
            {
                animator.CrossFadeInFixedTime(
                    stateHash, TransitionSeconds, 0, targetFixedTimeOffset);
                lastClipSwitchTime = Time.time;
            }
            else if (currentMatches && !inTransition)
            {
                // A same-clip match can still select a distant phase in that clip.
                // Re-anchor only when the circular phase error is large enough and
                // the previous correction has settled; this prevents 10 Hz search
                // updates from repeatedly restarting the same state.
                float currentPhase = Mathf.Repeat(current.normalizedTime, 1f);
                float phaseError = Mathf.Abs(Mathf.DeltaAngle(
                    currentPhase * 360f, targetNormalizedTime * 360f)) / 360f;
                if (phaseError > MaximumSamplePhaseError &&
                    Time.time - lastTimeReanchorTime >= MinimumTimeReanchorIntervalSeconds)
                {
                    animator.CrossFadeInFixedTime(
                        stateHash, TransitionSeconds * 0.55f, 0, targetFixedTimeOffset);
                    lastTimeReanchorTime = Time.time;
                }
            }

            currentClipIndex = match.ClipIndex;
        }

        private static Vector3 QuaternionToRotationVector(Quaternion rotation)
        {
            rotation.ToAngleAxis(out float angleDegrees, out Vector3 axis);
            if (angleDegrees > 180f)
                angleDegrees -= 360f;
            if (axis.sqrMagnitude < 0.000001f || float.IsNaN(angleDegrees) ||
                float.IsInfinity(angleDegrees))
                return Vector3.zero;
            return axis.normalized * (angleDegrees * Mathf.Deg2Rad);
        }

        private void OnDisable()
        {
            IsDatabaseReady = false;
            hasPreviousPose = false;
            hasPreviousRootRotation = false;
            currentClipIndex = -1;
            fullStateHashes = null;
            shortStateHashes = null;
            shortlistIndices = null;
            shortlistCosts = null;
            lastClipSwitchTime = float.NegativeInfinity;
            lastTimeReanchorTime = float.NegativeInfinity;
            nextSearchTime = 0f;
        }
    }
}
