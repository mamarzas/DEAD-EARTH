using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using DeadEarth.Combat;
using DeadEarth.Input;
using DeadEarth.Audio;

namespace DeadEarth.Characters
{
    public enum ActorAction
    {
        Idle, Walk, Run, Crouch, Sit, Alert,
        Interact, Pickup, Carry, Jump, Fall, Land, Hit, Dead,
        Listen, Inspect, Search, Signal, Escort, Reflect,
        Aim, Fire, Reload, Swap
    }

    /// <summary>Optional contract for world interactions that should trigger authored body language.</summary>
    public interface IActorEmbodimentCue
    {
        ActorAction EmbodiedAction { get; }
        float EmbodiedDuration { get; }
        bool EmbodiedCueValid { get; }
        Transform EmbodiedFocusTarget { get; }
    }

    /// <summary>
    /// Lightweight procedural body layer for runtime actors. It adds gait, balance,
    /// posture, grip, look and impact response on top of authored clips.
    /// No external animation package or per-frame allocations are required.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    [DisallowMultipleComponent]
    public sealed class ActorEmbodiment : MonoBehaviour
    {
        [Header("Rig")]
        [SerializeField] private ActorSpecies preferredSpecies = ActorSpecies.Auto;
        [SerializeField] private bool autoBindOnAwake = true;
        [SerializeField] private bool proceduralLayerEnabled = true;

        [Header("Locomotion tuning")]
        [SerializeField, Min(0.1f)] private float referenceRunSpeed = 4.8f;
        [SerializeField, Range(0f, 60f)] private float walkLegSwing = 22f;
        [SerializeField, Range(0f, 80f)] private float runLegSwing = 42f;
        [SerializeField, Range(0f, 50f)] private float armCounterSwing = 24f;
        [SerializeField, Range(0f, 0.1f)] private float pelvisBob = 0.025f;
        [SerializeField, Range(0f, 20f)] private float accelerationLean = 8f;
        [SerializeField, Range(0f, 30f)] private float crouchBend = 22f;
        [SerializeField, Range(0f, 1f)] private float secondaryMotion = 0.55f;
        [SerializeField, Range(0f, 1f)] private float authoredLocomotionOverlayWeight = 0.18f;

        [Header("Action pose tuning")]
        [SerializeField, Range(0f, 12f)] private float focusPosture = 5f;
        [SerializeField, Range(0f, 60f)] private float gripCurl = 25f;
        [SerializeField] private Vector3 fingerCurlAxis = Vector3.right;
        [SerializeField] private Vector3 thumbOppositionEuler = new Vector3(0f, 10f, 12f);
        [SerializeField, Range(0.5f, 1.5f)] private float distalFingerMultiplier = 0.9f;

        [Header("Runtime")]
        [SerializeField, Min(0.05f)] private float groundProbeDistance = 0.28f;
        [SerializeField, Min(0.1f)] private float poseBlendSpeed = 8f;

        private readonly Dictionary<ActorBone, PoseChannel> boneChannels =
            new Dictionary<ActorBone, PoseChannel>();
        private readonly Dictionary<Transform, FingerChannel> fingerChannels =
            new Dictionary<Transform, FingerChannel>();

        private Transform visualRoot;
        private Transform lookTarget;
        private Transform temporaryLookTarget;
        private float temporaryLookUntil;
        private Animator animator;
        private Animation legacyAnimation;
        private CharacterController characterController;
        private NavMeshAgent navAgent;
        private ThirdPersonExplorer playerMovement;
        private HealthComponent health;
        private ActorAnatomyRig anatomy;

        private ActorAction action = ActorAction.Idle;
        private ActorAction overrideAction = ActorAction.Idle;
        private float overrideActionUntil;
        private bool hasActionOverride;
        private Vector3 previousPosition;
        private Vector3 localPlanarVelocity;
        private Vector3 previousLocalPlanarVelocity;
        private Vector3 localAcceleration;
        private Vector3 localAngularVelocityDegreesPerSecond;
        private Quaternion previousActorRotation = Quaternion.identity;
        private bool hasRotationSample;
        private Vector3 impactDirectionLocal;
        private Transform lastHitBone;
        private float verticalSpeed;
        private float gaitPhase;
        private float crouchWeight;
        private float sitWeight;
        private float focusWeight;
        private float interactWeight;
        private float carryWeight;
        private float listenWeight;
        private float inspectWeight;
        private float searchWeight;
        private float signalWeight;
        private float escortWeight;
        private float reflectWeight;
        private float aimWeight;
        private float fireWeight;
        private float reloadWeight;
        private float swapWeight;
        private float weaponReloadProgress;
        private float idlePhase;
        private float airWeight;
        private float deathWeight;
        private float impactPulse;
        private float landingPulse;
        private float headLag;
        private float narrativeTension;
        private float narrativeTensionTarget;
        private float narrativeConfidence;
        private float narrativeConfidenceTarget;
        private float threatLevel;
        private float threatLevelUntil;
        private readonly ActorPhysiologyModel physiology = new ActorPhysiologyModel();
        private readonly ActorNeuroMotorSystem neuroMotor = new ActorNeuroMotorSystem();
        private ActorNeuroMotorOutput lastNeuroMotor;
        private float ambientTemperatureC = 18f;
        private float surfaceWetness;
        private float carriedLoad;
        private bool grounded;
        private bool wasGrounded;
        private bool hasPositionSample;
        private bool isBound;

        private sealed class PoseChannel
        {
            private bool initialized;
            private Quaternion lastWrittenRotation;
            private Vector3 lastWrittenPosition;
            private Quaternion lastOffsetRotation = Quaternion.identity;
            private Vector3 lastOffsetPosition;

            public void Apply(Transform target, Vector3 eulerOffset, Vector3 positionOffset)
            {
                if (!target)
                    return;

                Quaternion currentRotation = target.localRotation;
                Vector3 currentPosition = target.localPosition;
                Quaternion baselineRotation = currentRotation;
                Vector3 baselinePosition = currentPosition;

                if (initialized)
                {
                    bool externallyChanged =
                        Quaternion.Angle(currentRotation, lastWrittenRotation) > 0.01f ||
                        (currentPosition - lastWrittenPosition).sqrMagnitude > 0.0000001f;

                    // Animation clips are evaluated before LateUpdate. If a clip wrote a
                    // fresh pose, use it; otherwise remove our previous additive layer.
                    // This prevents procedural offsets accumulating on unanimated bones.
                    if (!externallyChanged)
                    {
                        baselineRotation = currentRotation * Quaternion.Inverse(lastOffsetRotation);
                        baselinePosition = currentPosition - lastOffsetPosition;
                    }
                }

                Quaternion offsetRotation = Quaternion.Euler(eulerOffset);
                target.localRotation = baselineRotation * offsetRotation;
                target.localPosition = baselinePosition + positionOffset;

                lastWrittenRotation = target.localRotation;
                lastWrittenPosition = target.localPosition;
                lastOffsetRotation = offsetRotation;
                lastOffsetPosition = positionOffset;
                initialized = true;
            }

            public void Restore(Transform target)
            {
                if (!target || !initialized)
                    return;

                if (Quaternion.Angle(target.localRotation, lastWrittenRotation) <= 0.01f)
                    target.localRotation = target.localRotation * Quaternion.Inverse(lastOffsetRotation);

                if ((target.localPosition - lastWrittenPosition).sqrMagnitude <= 0.0000001f)
                    target.localPosition -= lastOffsetPosition;

                initialized = false;
                lastOffsetRotation = Quaternion.identity;
                lastOffsetPosition = Vector3.zero;
            }
        }

        private sealed class FingerChannel
        {
            public readonly PoseChannel Pose = new PoseChannel();
            public readonly float DigitWeight;
            public readonly float SegmentWeight;
            public readonly bool IsThumb;
            public readonly float Side;

            public FingerChannel(Transform finger, float distalMultiplier)
            {
                string name = ActorAnatomyRig.Normalize(finger.name);
                IsThumb = name.Contains("thumb");
                Side = name.Contains("right") || name.StartsWith("r") ? -1f : 1f;

                DigitWeight = IsThumb ? 0.58f :
                    name.Contains("index") ? 0.9f :
                    name.Contains("middle") ? 1f :
                    name.Contains("ring") ? 0.95f :
                    name.Contains("little") || name.Contains("pinky") ? 0.86f : 0.9f;

                SegmentWeight = name.Contains("distal") || name.EndsWith("3")
                    ? distalMultiplier
                    : name.Contains("intermediate") || name.EndsWith("2") ? 1f : 0.82f;
            }
        }

        public ActorSpecies Species => anatomy != null ? anatomy.Species : ActorSpecies.Unknown;
        public float RigCompleteness => anatomy != null ? anatomy.Completeness : 0f;
        public ActorAction CurrentAction => EffectiveAction;
        public Transform CurrentFocusTarget => HasTemporaryLookTarget ? temporaryLookTarget : lookTarget;
        public bool IsGrounded => grounded;
        public float GroundSpeed => new Vector2(localPlanarVelocity.x, localPlanarVelocity.z).magnitude;
        public ActorPhysiologySnapshot Physiology => physiology.Snapshot;
        public float AimStability => lastNeuroMotor.AimStability;
        public float GaitPhaseNormalized => Mathf.Repeat(gaitPhase / (Mathf.PI * 2f), 1f);

        public Transform GetFootBone(bool left)
        {
            if (anatomy == null) return null;
            Transform foot = anatomy.Get(left ? ActorBone.LeftFoot : ActorBone.RightFoot);
            if (!foot) foot = anatomy.Get(left ? ActorBone.FrontLeftFoot : ActorBone.FrontRightFoot);
            if (!foot) foot = anatomy.Get(left ? ActorBone.HindLeftFoot : ActorBone.HindRightFoot);
            return foot;
        }

        public Transform GetMappedBone(ActorBone bone)
        {
            return anatomy != null ? anatomy.Get(bone) : null;
        }

        private void Awake()
        {
            if (autoBindOnAwake && !isBound)
                AutoBind();
        }

        private void AutoBind()
        {
            Animator foundAnimator = GetComponentInChildren<Animator>(true);
            Animation foundLegacyAnimation = GetComponentInChildren<Animation>(true);
            Transform root = foundAnimator ? foundAnimator.transform :
                foundLegacyAnimation ? foundLegacyAnimation.transform : transform;

            Bind(root,
                GetComponent<CharacterController>(),
                GetComponent<NavMeshAgent>(),
                GetComponent<ThirdPersonExplorer>(),
                GetComponent<HealthComponent>(),
                gameObject.name);
        }

        /// <summary>Bind the visible skeleton and the actor's current movement/health sources.</summary>
        public void Bind(
            Transform skeletonRoot,
            CharacterController controller = null,
            NavMeshAgent agent = null,
            ThirdPersonExplorer movement = null,
            HealthComponent healthSource = null,
            string identity = null,
            ActorSpecies speciesOverride = ActorSpecies.Auto)
        {
            // Every embodied actor receives the same spatial audio interface. No character
            // name or faction checks are used, so future NPC/enemy types inherit it too.
            CharacterAudioEmitter.Ensure(gameObject);

            if (health)
                health.Damaged -= HandleDamage;

            visualRoot = skeletonRoot ? skeletonRoot : transform;
            animator = visualRoot.GetComponentInChildren<Animator>(true);
            legacyAnimation = visualRoot.GetComponentInChildren<Animation>(true);
            characterController = controller ? controller : GetComponent<CharacterController>();
            navAgent = agent ? agent : GetComponent<NavMeshAgent>();
            playerMovement = movement ? movement : GetComponent<ThirdPersonExplorer>();
            health = healthSource ? healthSource : GetComponent<HealthComponent>();
            if (health)
                health.Damaged += HandleDamage;

            ActorSpecies resolvedSpecies = speciesOverride == ActorSpecies.Auto
                ? preferredSpecies : speciesOverride;
            ActorAnatomyRig resolvedAnatomy = ActorAnatomyRig.Build(visualRoot, animator, resolvedSpecies,
                string.IsNullOrEmpty(identity) ? visualRoot.name : identity);

            RestoreAllChannels();
            anatomy = resolvedAnatomy;
            boneChannels.Clear();
            fingerChannels.Clear();

            foreach (KeyValuePair<ActorBone, Transform> pair in anatomy.MappedBones)
                if (pair.Value)
                    boneChannels[pair.Key] = new PoseChannel();

            for (int i = 0; i < anatomy.FingerBones.Count; i++)
            {
                Transform finger = anatomy.FingerBones[i];
                if (finger && !fingerChannels.ContainsKey(finger))
                    fingerChannels.Add(finger, new FingerChannel(finger, distalFingerMultiplier));
            }

            neuroMotor.Reset();
            lastNeuroMotor = default;
            previousPosition = transform.position;
            hasPositionSample = true;
            previousActorRotation = transform.rotation;
            hasRotationSample = true;
            localAngularVelocityDegreesPerSecond = Vector3.zero;
            idlePhase = (GetInstanceID() & 1023) * 0.00613592315f;
            isBound = true;
        }

        public void SetMotionSources(
            CharacterController controller,
            NavMeshAgent agent,
            ThirdPersonExplorer movement)
        {
            characterController = controller;
            navAgent = agent;
            playerMovement = movement;
        }

        public void SetLookTarget(Transform target)
        {
            lookTarget = target;
        }

        /// <summary>
        /// Sets a restrained, persistent emotional undertone without replacing locomotion
        /// or short interaction actions. Both values are normalized from zero to one.
        /// </summary>
        public void SetNarrativeTone(float tension, float confidence)
        {
            narrativeTensionTarget = Mathf.Clamp01(tension);
            narrativeConfidenceTarget = Mathf.Clamp01(confidence);
        }

        /// <summary>
        /// Supplies ambient conditions and carried load to the physiology model.
        /// Wetness and load are normalized from zero to one.
        /// </summary>
        public void SetEnvironment(float ambientTemperature, float wetness, float load)
        {
            ambientTemperatureC = Mathf.Clamp(ambientTemperature, -40f, 55f);
            surfaceWetness = Mathf.Clamp01(wetness);
            carriedLoad = Mathf.Clamp01(load);
        }

        /// <summary>
        /// Sets the actual normalized progress of the WeaponController reload transaction.
        /// This lets hand and forearm submotions follow the injury-adjusted reload duration.
        /// </summary>
        public void SetWeaponReloadProgress(float normalizedProgress)
        {
            weaponReloadProgress = Mathf.Clamp01(
                float.IsNaN(normalizedProgress) || float.IsInfinity(normalizedProgress)
                    ? 0f : normalizedProgress);
        }

        /// <summary>Injects a short stress response, for example from a nearby blast or threat cue.</summary>
        public void AddStressImpulse(float amount)
        {
            physiology.AddStressImpulse(amount);
        }

        /// <summary>Applies a short-lived threat signal from nearby hostile activity.</summary>
        public void SetThreatLevel(float level, float duration = 1.5f)
        {
            threatLevel = Mathf.Max(threatLevel, Mathf.Clamp01(level));
            threatLevelUntil = Mathf.Max(threatLevelUntil,
                Time.time + Mathf.Clamp(duration, 0.1f, 10f));
        }

        public void SetAction(ActorAction next)
        {
            action = next;
            if (next == ActorAction.Hit)
                impactPulse = Mathf.Max(impactPulse, 0.35f);
            if (next == ActorAction.Land)
                landingPulse = Mathf.Max(landingPulse, 0.55f);
        }

        /// <summary>
        /// Temporarily overrides the actor controller's base state. Useful for authored
        /// pickup, sit, carry and recovery interactions without fighting FieldActor.Update.
        /// </summary>
        public void TriggerAction(ActorAction next, float duration, Transform focusTarget = null)
        {
            overrideAction = next;
            overrideActionUntil = Time.time + Mathf.Clamp(duration, 0.05f, 60f);
            hasActionOverride = true;
            temporaryLookTarget = focusTarget;
            temporaryLookUntil = focusTarget ? overrideActionUntil : 0f;
            if (next == ActorAction.Hit)
                impactPulse = Mathf.Max(impactPulse, 0.35f);
            if (next == ActorAction.Land)
                landingPulse = Mathf.Max(landingPulse, 0.55f);
        }

        public void ClearActionOverride()
        {
            hasActionOverride = false;
            temporaryLookTarget = null;
            temporaryLookUntil = 0f;
        }

        private bool HasTemporaryLookTarget =>
            temporaryLookTarget && Time.time < temporaryLookUntil;

        private ActorAction EffectiveAction =>
            hasActionOverride && Time.time < overrideActionUntil ? overrideAction : action;

        /// <summary>Starts a short, non-graphic body response to the gameplay damage event.</summary>
        public void ApplyImpact(DamageInfo damage)
        {
            if (!visualRoot || anatomy == null)
                return;

            impactPulse = Mathf.Clamp01(Mathf.Max(impactPulse, 0.28f + damage.Amount / 55f));
            physiology.AddImpactImpulse(Mathf.Clamp01(0.28f + damage.Amount / 65f));
            Vector3 incoming = damage.Direction;
            if (incoming.sqrMagnitude < 0.0001f && damage.Point != Vector3.zero)
                incoming = (damage.Point - visualRoot.position).normalized;

            impactDirectionLocal = incoming.sqrMagnitude > 0.0001f
                ? visualRoot.InverseTransformDirection(-incoming.normalized)
                : Vector3.back;

            lastHitBone = FindNearestMappedBone(damage.Point);
            physiology.AddLocalizedInjury(
                ResolveInjuryRegion(lastHitBone),
                Mathf.Clamp01(damage.Amount / 90f));
        }

        public void RecoverInjuries(float amount)
        {
            physiology.RecoverLocalizedInjuries(amount);
        }

        private ActorInjuryRegion ResolveInjuryRegion(Transform hitBone)
        {
            if (!hitBone || anatomy == null)
                return ActorInjuryRegion.Torso;

            foreach (KeyValuePair<ActorBone, Transform> pair in anatomy.MappedBones)
            {
                if (pair.Value != hitBone)
                    continue;

                switch (pair.Key)
                {
                    case ActorBone.Head:
                    case ActorBone.Neck:
                    case ActorBone.Muzzle:
                        return ActorInjuryRegion.Head;

                    case ActorBone.LeftUpperArm:
                    case ActorBone.LeftLowerArm:
                    case ActorBone.LeftHand:
                        return ActorInjuryRegion.LeftArm;

                    case ActorBone.RightUpperArm:
                    case ActorBone.RightLowerArm:
                    case ActorBone.RightHand:
                        return ActorInjuryRegion.RightArm;

                    case ActorBone.LeftThigh:
                    case ActorBone.LeftShin:
                    case ActorBone.LeftFoot:
                    case ActorBone.FrontLeftThigh:
                    case ActorBone.FrontLeftShin:
                    case ActorBone.FrontLeftFoot:
                    case ActorBone.HindLeftThigh:
                    case ActorBone.HindLeftShin:
                    case ActorBone.HindLeftFoot:
                        return ActorInjuryRegion.LeftLeg;

                    case ActorBone.RightThigh:
                    case ActorBone.RightShin:
                    case ActorBone.RightFoot:
                    case ActorBone.FrontRightThigh:
                    case ActorBone.FrontRightShin:
                    case ActorBone.FrontRightFoot:
                    case ActorBone.HindRightThigh:
                    case ActorBone.HindRightShin:
                    case ActorBone.HindRightFoot:
                        return ActorInjuryRegion.RightLeg;

                    default:
                        return ActorInjuryRegion.Torso;
                }
            }

            return ActorInjuryRegion.Torso;
        }

        private Transform FindNearestMappedBone(Vector3 worldPoint)
        {
            if (damagePointIsUnset(worldPoint) || anatomy == null)
                return anatomy != null ? anatomy.Get(ActorBone.Chest) : null;

            Transform nearest = null;
            float best = float.PositiveInfinity;
            foreach (KeyValuePair<ActorBone, Transform> pair in anatomy.MappedBones)
            {
                Transform candidate = pair.Value;
                if (!candidate)
                    continue;

                float distance = (candidate.position - worldPoint).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = candidate;
                }
            }

            return nearest;
        }

        private static bool damagePointIsUnset(Vector3 point)
        {
            return point == Vector3.zero;
        }

        private void LateUpdate()
        {
            if (!proceduralLayerEnabled || !isBound || !visualRoot || anatomy == null)
                return;

            float deltaTime = Mathf.Max(0.0001f, Time.deltaTime);
            SampleMotion(deltaTime);

            float exertion = Mathf.Clamp01(GroundSpeed / Mathf.Max(0.1f, referenceRunSpeed));
            float injury = health
                ? 1f - Mathf.Clamp01(health.CurrentHealth / Mathf.Max(1f, health.MaximumHealth))
                : 0f;
            if (Time.time >= threatLevelUntil)
                threatLevel = Mathf.MoveTowards(threatLevel, 0f, deltaTime * 0.48f);
            physiology.Step(deltaTime, exertion, injury,
                Mathf.Max(narrativeTensionTarget, threatLevel),
                ambientTemperatureC, surfaceWetness, carriedLoad);
            if (!HasTemporaryLookTarget)
            {
                temporaryLookTarget = null;
                temporaryLookUntil = 0f;
            }
            ActorAction effectiveAction = EffectiveAction;
            BlendActionWeights(deltaTime, effectiveAction);

            impactPulse = Mathf.MoveTowards(impactPulse, 0f, deltaTime * 2.8f);
            landingPulse = Mathf.MoveTowards(landingPulse, 0f, deltaTime * 3.8f);

            float speed = GroundSpeed;
            ActorPhysiologySnapshot bodyState = physiology.Snapshot;
            float speed01 = Mathf.Clamp01(speed / Mathf.Max(0.1f, referenceRunSpeed));
            speed01 *= 1f - bodyState.MuscleFatigue * 0.12f;
            speed01 *= 1f - deathWeight;
            float runWeight = effectiveAction == ActorAction.Run ? 1f : Mathf.InverseLerp(2.4f, referenceRunSpeed, speed);
            bool authoredLocomotion = animator && animator.runtimeAnimatorController &&
                (animator.HasState(0, Animator.StringToHash("Walk")) ||
                 animator.HasState(0, Animator.StringToHash("Run")));
            float locomotionOverlay = authoredLocomotion ? authoredLocomotionOverlayWeight : 1f;
            // Do not play a second full gait over the retargeted humanoid clips.
            // Retain a restrained procedural secondary-motion layer for balance,
            // breathing, impact, injury, load and narrative posture.
            float legSwing = Mathf.Lerp(walkLegSwing, runLegSwing, runWeight) *
                speed01 * locomotionOverlay;
            float gaitRate = Mathf.Lerp(1.35f, 3.6f, speed01) * Mathf.Lerp(0.9f, 1.15f, runWeight);
            if (speed > 0.07f && grounded)
                gaitPhase = Mathf.Repeat(gaitPhase + deltaTime * gaitRate * Mathf.PI * 2f, Mathf.PI * 2f);

            float gait = Mathf.Sin(gaitPhase);
            float oppositeGait = -gait;
            float forward = Mathf.Clamp(localPlanarVelocity.z / Mathf.Max(0.1f, referenceRunSpeed), -1f, 1f);
            float side = Mathf.Clamp(localPlanarVelocity.x / Mathf.Max(0.1f, referenceRunSpeed), -1f, 1f);
            float gripIntent = Mathf.Max(
                Mathf.Max(interactWeight * 0.85f - inspectWeight * 0.55f, carryWeight),
                Mathf.Max(inspectWeight * 0.22f, signalWeight * 0.24f));
            lastNeuroMotor = neuroMotor.Step(
                deltaTime, gaitPhase, speed, localPlanarVelocity, localAcceleration,
                localAngularVelocityDegreesPerSecond, verticalSpeed, grounded,
                effectiveAction, gripIntent, bodyState,
                Mathf.Max(narrativeTension, threatLevel), Time.time, idlePhase,
                Mathf.Max(0.35f, focusWeight));
            speed01 *= Mathf.Lerp(0.88f, 1f, lastNeuroMotor.MotorForceCapacity);

            float recoil = impactPulse;
            float lateralRecoil = impactDirectionLocal.x * recoil;
            float pitchRecoil = impactDirectionLocal.z * recoil;

            if (anatomy.Species == ActorSpecies.Quadruped)
                ApplyQuadrupedPose(gait, oppositeGait, legSwing, speed01, forward, side, recoil);
            else
                ApplyHumanoidPose(gait, oppositeGait, legSwing, speed01, forward, side,
                    recoil, lateralRecoil, pitchRecoil, lastNeuroMotor);

            ApplyFingerPose(lastNeuroMotor);
        }

        private void SampleMotion(float deltaTime)
        {
            Vector3 worldVelocity = Vector3.zero;
            bool hasMovementSource = false;

            if (characterController)
            {
                worldVelocity = characterController.velocity;
                grounded = characterController.isGrounded;
                hasMovementSource = true;
            }
            else if (navAgent && navAgent.enabled && navAgent.isOnNavMesh)
            {
                worldVelocity = navAgent.velocity;
                grounded = true;
                hasMovementSource = true;
            }

            if (!hasMovementSource)
            {
                Vector3 position = transform.position;
                worldVelocity = hasPositionSample ? (position - previousPosition) / deltaTime : Vector3.zero;
                grounded = Physics.Raycast(position + Vector3.up * 0.08f, Vector3.down,
                    groundProbeDistance, ~0, QueryTriggerInteraction.Ignore);
                previousPosition = position;
                hasPositionSample = true;
            }

            verticalSpeed = worldVelocity.y;
            Vector3 planar = new Vector3(worldVelocity.x, 0f, worldVelocity.z);
            Vector3 localPlanar = transform.InverseTransformDirection(planar);
            localPlanarVelocity = new Vector3(localPlanar.x, 0f, localPlanar.z);
            localAcceleration = (localPlanarVelocity - previousLocalPlanarVelocity) / deltaTime;
            localAcceleration = Vector3.ClampMagnitude(localAcceleration, 30f);
            previousLocalPlanarVelocity = localPlanarVelocity;
            SampleAngularVelocity(deltaTime);

            if (!wasGrounded && grounded && verticalSpeed < -1f)
                landingPulse = Mathf.Clamp01(Mathf.Abs(verticalSpeed) / 14f);

            wasGrounded = grounded;
            headLag = Mathf.Lerp(headLag, -localAcceleration.z * secondaryMotion,
                1f - Mathf.Exp(-poseBlendSpeed * deltaTime));
        }

        private void SampleAngularVelocity(float deltaTime)
        {
            Quaternion currentRotation = transform.rotation;
            if (!hasRotationSample)
            {
                previousActorRotation = currentRotation;
                hasRotationSample = true;
                localAngularVelocityDegreesPerSecond = Vector3.zero;
                return;
            }

            Quaternion deltaRotation = currentRotation * Quaternion.Inverse(previousActorRotation);
            deltaRotation.ToAngleAxis(out float angleDegrees, out Vector3 axis);
            if (angleDegrees > 180f)
                angleDegrees -= 360f;

            Vector3 angularWorld = axis.sqrMagnitude > 0.000001f
                ? axis.normalized * (angleDegrees / Mathf.Max(0.0001f, deltaTime))
                : Vector3.zero;
            localAngularVelocityDegreesPerSecond = Vector3.ClampMagnitude(
                transform.InverseTransformDirection(angularWorld), 540f);
            previousActorRotation = currentRotation;
        }

        private void BlendActionWeights(float deltaTime, ActorAction effectiveAction)
        {
            MobileInputService mobile = MobileInputService.Instance;
            bool inputCrouch = mobile && mobile.Crouch;
            float crouchTarget = inputCrouch || effectiveAction == ActorAction.Crouch ? 1f : 0f;
            float sitTarget = effectiveAction == ActorAction.Sit ? 1f : 0f;
            // Only actors with an actual visual target track it. Suspicion/listening
            // and search use local head sweeps rather than staring through cover.
            bool hasVisualFocus = HasTemporaryLookTarget || lookTarget;
            float focusTarget = effectiveAction == ActorAction.Alert ||
                effectiveAction == ActorAction.Aim ||
                (effectiveAction == ActorAction.Escort && hasVisualFocus) ||
                (effectiveAction == ActorAction.Inspect && HasTemporaryLookTarget) ||
                (effectiveAction == ActorAction.Signal && hasVisualFocus) ? 1f : 0f;
            float interactTarget = effectiveAction == ActorAction.Interact ||
                effectiveAction == ActorAction.Pickup || effectiveAction == ActorAction.Inspect ? 1f : 0f;
            float carryTarget = effectiveAction == ActorAction.Carry ? 1f : 0f;
            float listenTarget = effectiveAction == ActorAction.Listen ? 1f : 0f;
            float inspectTarget = effectiveAction == ActorAction.Inspect ? 1f : 0f;
            float searchTarget = effectiveAction == ActorAction.Search ? 1f : 0f;
            float signalTarget = effectiveAction == ActorAction.Signal ? 1f : 0f;
            float escortTarget = effectiveAction == ActorAction.Escort ? 1f : 0f;
            float reflectTarget = effectiveAction == ActorAction.Reflect ? 1f : 0f;
            float aimTarget = effectiveAction == ActorAction.Aim ? 1f : 0f;
            float fireTarget = effectiveAction == ActorAction.Fire ? 1f : 0f;
            float reloadTarget = effectiveAction == ActorAction.Reload ? 1f : 0f;
            float swapTarget = effectiveAction == ActorAction.Swap ? 1f : 0f;
            float airTarget = !grounded || effectiveAction == ActorAction.Jump || effectiveAction == ActorAction.Fall ? 1f : 0f;
            float deathTarget = effectiveAction == ActorAction.Dead ? 1f : 0f;

            float blend = 1f - Mathf.Exp(-poseBlendSpeed * deltaTime);
            narrativeTension = Mathf.Lerp(narrativeTension, narrativeTensionTarget, blend);
            narrativeConfidence = Mathf.Lerp(narrativeConfidence, narrativeConfidenceTarget, blend);
            crouchWeight = Mathf.Lerp(crouchWeight, crouchTarget, blend);
            sitWeight = Mathf.Lerp(sitWeight, sitTarget, blend);
            focusWeight = Mathf.Lerp(focusWeight, focusTarget, blend);
            interactWeight = Mathf.Lerp(interactWeight, interactTarget, blend);
            carryWeight = Mathf.Lerp(carryWeight, carryTarget, blend);
            listenWeight = Mathf.Lerp(listenWeight, listenTarget, blend);
            inspectWeight = Mathf.Lerp(inspectWeight, inspectTarget, blend);
            searchWeight = Mathf.Lerp(searchWeight, searchTarget, blend);
            signalWeight = Mathf.Lerp(signalWeight, signalTarget, blend);
            escortWeight = Mathf.Lerp(escortWeight, escortTarget, blend);
            reflectWeight = Mathf.Lerp(reflectWeight, reflectTarget, blend);
            aimWeight = Mathf.Lerp(aimWeight, aimTarget, blend);
            fireWeight = Mathf.Lerp(fireWeight, fireTarget, blend);
            reloadWeight = Mathf.Lerp(reloadWeight, reloadTarget, blend);
            swapWeight = Mathf.Lerp(swapWeight, swapTarget, blend);
            airWeight = Mathf.Lerp(airWeight, airTarget, blend);
            deathWeight = Mathf.Lerp(deathWeight, deathTarget, blend);
        }

        private void ApplyHumanoidPose(
            float gait,
            float oppositeGait,
            float legSwing,
            float speed01,
            float forward,
            float side,
            float recoil,
            float lateralRecoil,
            float pitchRecoil,
            ActorNeuroMotorOutput motor)
        {
            float crouch = Mathf.Clamp01(crouchWeight + sitWeight);
            float accelerationPitch = Mathf.Clamp(localAcceleration.z / 16f, -1f, 1f);
            float lean = forward * accelerationLean + accelerationPitch * accelerationLean * 0.45f;
            float sway = secondaryMotion *
                (Mathf.Clamp(localAcceleration.x / 16f, -1f, 1f) * 3.5f) *
                (1f - motor.CoContraction * 0.28f);
            ActorPhysiologySnapshot bodyState = physiology.Snapshot;

            float pelvisPitch = -lean * 0.32f + motor.AxialBrace * 1.1f +
                motor.AnticipatoryLeanPitchDegrees * 0.35f + crouch * crouchBend * 0.28f +
                inspectWeight * 4f + reflectWeight * 5f +
                narrativeTension * 0.7f - narrativeConfidence * 0.25f +
                landingPulse * 5f + recoil * pitchRecoil * 5f +
                bodyState.CarriedLoad * 0.9f;
            float pelvisRoll = -side * 2.5f - sway +
                (1f - bodyState.Balance) * 2.2f *
                Mathf.Sin(gaitPhase * 0.5f + idlePhase) +
                motor.VestibularCounterRoll * 0.55f +
                motor.AnticipatoryLeanRollDegrees * 0.35f;
            Apply(ActorBone.Pelvis,
                new Vector3(pelvisPitch, Mathf.Sin(gaitPhase * 0.5f) * speed01 * 1.8f,
                    pelvisRoll),
                new Vector3(0f, Mathf.Abs(Mathf.Sin(gaitPhase * 2f)) * pelvisBob * speed01 -
                    landingPulse * 0.012f, 0f));

            float leftLegInjury = bodyState.LeftLegInjury;
            float rightLegInjury = bodyState.RightLegInjury;
            float leftArmInjury = bodyState.LeftArmInjury;
            float rightArmInjury = bodyState.RightArmInjury;
            float limpAsymmetry = (leftLegInjury - rightLegInjury) * 2.8f;

            Apply(ActorBone.Spine,
                new Vector3(lean * 0.42f + crouch * crouchBend * 0.30f -
                    sitWeight * 10f + inspectWeight * 7f + reflectWeight * 5f +
                    escortWeight * 1.5f + narrativeTension * 1.6f -
                    narrativeConfidence * 0.75f + physiology.Snapshot.MuscleFatigue * 2.4f +
                    bodyState.CarriedLoad * 2.8f + motor.AxialBrace * 1.4f +
                    motor.AnticipatoryLeanPitchDegrees * 0.65f +
                    (1f - bodyState.Balance) * 1.8f + deathWeight * 12f,
                    -side * 1.2f, side * 2.4f + sway * 0.55f + limpAsymmetry +
                    motor.VestibularCounterRoll * 0.38f +
                    motor.AnticipatoryLeanRollDegrees * 0.58f));

            float focus = focusWeight * focusPosture;
            float ascent = Mathf.Clamp01(verticalSpeed / 6f);
            float descent = Mathf.Clamp01(-verticalSpeed / 8f);
            float interact = interactWeight * 20f;
            float carry = carryWeight * 12f;
            float listen = listenWeight;
            float inspect = inspectWeight;
            float signal = signalWeight;
            float reflect = reflectWeight;
            bool authoredAimPose = animator && animator.runtimeAnimatorController &&
                animator.HasState(0, Animator.StringToHash("Aim"));
            bool authoredReloadPose = animator && animator.runtimeAnimatorController &&
                animator.HasState(0, Animator.StringToHash("Reload"));
            float aimPose = aimWeight * 18f * (authoredAimPose ? 0.18f : 1f);
            float reloadPose = reloadWeight * (authoredReloadPose ? 0.16f : 1f);
            float reloadReach = reloadPose *
                Mathf.Clamp01(1f - Mathf.Abs(weaponReloadProgress - 0.18f) / 0.22f);
            float reloadInsert = reloadPose *
                Mathf.Clamp01(1f - Mathf.Abs(weaponReloadProgress - 0.60f) / 0.27f);
            float reloadBolt = reloadPose *
                Mathf.Clamp01(1f - Mathf.Abs(weaponReloadProgress - 0.84f) / 0.17f);
            float swapPose = swapWeight * 0.65f;
            float armSwing = legSwing * (armCounterSwing / 24f) * speed01 *
                (1f - motor.CoContraction * 0.18f) *
                (1f - motor.AimStability * 0.78f);
            float idleStillness = Mathf.Clamp01(1f - speed01 * 1.6f);
            float breathingRadiansPerSecond = bodyState.BreathingRatePerMinute *
                (Mathf.PI * 2f / 60f);
            float idleBreath = Mathf.Sin(Time.time * breathingRadiansPerSecond + idlePhase) *
                (0.35f + narrativeTension * 0.18f + bodyState.MuscleFatigue * 0.24f) *
                idleStillness;
            float infectedHang = anatomy.Species == ActorSpecies.Infected ? 7f : 0f;
            float coldExposure = Mathf.Clamp01((36.5f - bodyState.BodyTemperatureC) / 1.5f);
            float coldShiver = Mathf.Sin(Time.time * 18f + idlePhase) * coldExposure * 0.65f;
            Apply(ActorBone.Chest,
                new Vector3(-lean * 0.24f + focus * 0.25f + inspect * 3f +
                    reflect * 2.5f + idleBreath + narrativeTension * 1.35f -
                    narrativeConfidence * 0.75f + bodyState.TorsoInjury * 3.2f -
                    bodyState.CarriedLoad * 0.45f -
                    recoil * pitchRecoil * 8f - ascent * 2f +
                    motor.WeaponRecoilPitchDegrees * 0.22f - fireWeight * 1.6f +
                    deathWeight * 4f,
                    lateralRecoil * 4f + motor.WeaponRecoilYawDegrees,
                    -side * 1.5f - sway * 0.35f + coldShiver +
                    motor.RespiratoryCoupling +
                    motor.TremorOscillation * motor.TremorAmplitude *
                    (1f - motor.AimStability * 0.72f) * 0.20f +
                    (1f - bodyState.Balance) * Mathf.Sin(Time.time * 1.7f + idlePhase) * 1.8f));
            ApplyHeadPose(recoil, lateralRecoil, motor);

            float hitAngle = recoil * 5f;
            bool hasRegionalHit = lastHitBone;
            float leftArmHit = hasRegionalHit &&
                (lastHitBone == anatomy.Get(ActorBone.LeftUpperArm) ||
                 lastHitBone == anatomy.Get(ActorBone.LeftLowerArm))
                ? -impactDirectionLocal.x * hitAngle : 0f;
            float rightArmHit = hasRegionalHit &&
                (lastHitBone == anatomy.Get(ActorBone.RightUpperArm) ||
                 lastHitBone == anatomy.Get(ActorBone.RightLowerArm))
                ? impactDirectionLocal.x * hitAngle : 0f;
            float leftLegHit = hasRegionalHit &&
                (lastHitBone == anatomy.Get(ActorBone.LeftThigh) ||
                 lastHitBone == anatomy.Get(ActorBone.LeftShin))
                ? impactDirectionLocal.z * hitAngle : 0f;
            float rightLegHit = hasRegionalHit &&
                (lastHitBone == anatomy.Get(ActorBone.RightThigh) ||
                 lastHitBone == anatomy.Get(ActorBone.RightShin))
                ? impactDirectionLocal.z * hitAngle : 0f;

            float leftListen = listen * 13f;
            float rightInspect = inspect * 9f;
            float rightSignal = signal * 26f;
            Apply(ActorBone.LeftUpperArm,
                new Vector3(-gait * armSwing - interact * 0.45f - carry -
                    airWeight * (3f + ascent * 8f) + descent * 3f -
                    leftListen + inspect * 8f - reflect * 2f -
                    aimPose * 0.62f - reloadReach * 7f - reloadInsert * 12f -
                    swapPose * 5f,
                    0f, -carry * 0.35f - infectedHang + leftArmHit -
                    listen * 7f + narrativeTension * 1.15f + coldShiver + leftArmInjury * 4f -
                    motor.LeftShoulderStabilization * 1.6f +
                    motor.TremorOscillation * motor.TremorAmplitude *
                    (1f - motor.AimStability * 0.72f) * 0.45f));
            Apply(ActorBone.RightUpperArm,
                new Vector3(gait * armSwing - interact - carry -
                    airWeight * (3f + ascent * 8f) + descent * 3f -
                    rightInspect - rightSignal - reflect * 2f -
                    aimPose * 0.78f + reloadBolt * 3f - swapPose * 6f - fireWeight * 1.6f,
                    0f, carry * 0.35f + infectedHang + rightArmHit +
                    signal * 9f + narrativeTension * 1.15f - coldShiver - rightArmInjury * 4f -
                    motor.RightShoulderStabilization * 1.6f -
                    motor.WeaponRecoilPitchDegrees * 0.30f -
                    motor.TremorOscillation * motor.TremorAmplitude *
                    (1f - motor.AimStability * 0.72f) * 0.45f));
            Apply(ActorBone.LeftLowerArm,
                new Vector3(interactWeight * 18f + carryWeight * 20f +
                    listen * 18f + inspect * 14f + narrativeTension * 1.6f + leftArmInjury * 13f +
                    aimPose * 0.92f + reloadReach * 18f + reloadInsert * 26f +
                    swapPose * 10f + motor.ReloadDexterity * reloadPose * 3.5f +
                    motor.GripActivation * 2.2f + motor.SupportHandGrip * 2.5f +
                    motor.ProtectiveGuardLeft * 2.5f, 0f, 0f));
            Apply(ActorBone.RightLowerArm,
                new Vector3(interactWeight * 26f + carryWeight * 20f +
                    inspect * 16f - signal * 8f + narrativeTension * 1.6f + rightArmInjury * 13f +
                    aimPose * 0.72f + reloadInsert * 9f + reloadBolt * 18f +
                    swapPose * 9f + motor.ReloadDexterity * reloadPose * 2.0f +
                    motor.GripActivation * 2.2f + motor.SupportHandGrip * 1.2f +
                    motor.ProtectiveGuardRight * 2.5f, 0f, 0f));

            float crouchLeg = crouch * crouchBend;
            float neuralHipDifferential = motor.LeftHipDrive - motor.RightHipDrive;
            float leftLeg = gait * legSwing * (1f - leftLegInjury * 0.34f) +
                neuralHipDifferential * 1.8f;
            float rightLeg = oppositeGait * legSwing * (1f - rightLegInjury * 0.34f) -
                neuralHipDifferential * 1.8f;
            Apply(ActorBone.LeftThigh, new Vector3(leftLeg + crouchLeg + sitWeight * 18f +
                leftLegHit + airWeight * (ascent * 5f - descent * 4f) + leftLegInjury * 3f, 0f, -side * 1.2f));
            Apply(ActorBone.RightThigh, new Vector3(rightLeg + crouchLeg + sitWeight * 18f +
                rightLegHit + airWeight * (ascent * 5f - descent * 4f) + rightLegInjury * 3f, 0f, -side * 1.2f));
            Apply(ActorBone.LeftShin, new Vector3(Mathf.Max(0f, -leftLeg) * 0.72f +
                crouch * crouchBend * 0.9f + sitWeight * 28f +
                motor.LeftKneeFlexion * 1.7f +
                motor.LandingAbsorption * 8f, 0f, 0f));
            Apply(ActorBone.RightShin, new Vector3(Mathf.Max(0f, -rightLeg) * 0.72f +
                crouch * crouchBend * 0.9f + sitWeight * 28f +
                motor.RightKneeFlexion * 1.7f +
                motor.LandingAbsorption * 8f, 0f, 0f));
            Apply(ActorBone.LeftFoot, new Vector3(Mathf.Max(0f, leftLeg) * 0.25f -
                airWeight * 8f + landingPulse * 9f + leftLegInjury * 2f +
                motor.LeftAnkleStiffness * 1.2f +
                motor.LandingAbsorption * 4f + motor.SlipRisk * 2f, 0f, side * 1.2f));
            Apply(ActorBone.RightFoot, new Vector3(Mathf.Max(0f, rightLeg) * 0.25f -
                airWeight * 8f + landingPulse * 9f + rightLegInjury * 2f +
                motor.RightAnkleStiffness * 1.2f +
                motor.LandingAbsorption * 4f + motor.SlipRisk * 2f, 0f, side * 1.2f));

        }

        private void ApplyQuadrupedPose(
            float gait,
            float oppositeGait,
            float legSwing,
            float speed01,
            float forward,
            float side,
            float recoil)
        {
            ActorPhysiologySnapshot bodyState = physiology.Snapshot;
            float stride = legSwing * 0.82f * (1f - bodyState.MuscleFatigue * 0.12f);
            float leftStride = stride * (1f - bodyState.LeftLegInjury * 0.34f);
            float rightStride = stride * (1f - bodyState.RightLegInjury * 0.34f);
            float frontLeft = gait * leftStride;
            float frontRight = oppositeGait * rightStride;
            float hindLeft = oppositeGait * leftStride;
            float hindRight = gait * rightStride;

            float crouch = Mathf.Clamp01(crouchWeight + sitWeight);
            float ascent = Mathf.Clamp01(verticalSpeed / 6f);
            float descent = Mathf.Clamp01(-verticalSpeed / 8f);
            float frontFlex = crouch * 5f + sitWeight * 6f;
            float hindFlex = crouch * 12f + sitWeight * 22f;

            Apply(ActorBone.Pelvis, new Vector3(-forward * 3f +
                Mathf.Sin(gaitPhase) * speed01 * 2f + crouch * 7f + sitWeight * 10f -
                landingPulse * 3f + (1f - bodyState.Balance) * Mathf.Sin(gaitPhase) * 1.5f,
                0f, -side * 2f));
            Apply(ActorBone.Spine, new Vector3(-forward * 5f +
                Mathf.Sin(gaitPhase * 2f) * speed01 * 3f + crouch * 5f + sitWeight * 7f +
                narrativeTension * 1.1f - narrativeConfidence * 0.35f +
                bodyState.MuscleFatigue * 1.6f + bodyState.CarriedLoad * 1.2f,
                0f, -side * 3f));
            Apply(ActorBone.Chest, new Vector3(forward * 2f - crouch * 2f +
                narrativeTension * 0.6f - narrativeConfidence * 0.25f,
                0f, side * 1.5f));
            ApplyHeadPose(recoil, 0f);

            Apply(ActorBone.FrontLeftThigh, new Vector3(frontLeft + frontFlex +
                airWeight * (ascent * 4f - descent * 3f) + bodyState.LeftLegInjury * 3f, 0f, 0f));
            Apply(ActorBone.FrontRightThigh, new Vector3(frontRight + frontFlex +
                airWeight * (ascent * 4f - descent * 3f) + bodyState.RightLegInjury * 3f, 0f, 0f));
            Apply(ActorBone.HindLeftThigh, new Vector3(hindLeft + hindFlex +
                airWeight * (ascent * 5f - descent * 4f) + bodyState.LeftLegInjury * 3f, 0f, 0f));
            Apply(ActorBone.HindRightThigh, new Vector3(hindRight + hindFlex +
                airWeight * (ascent * 5f - descent * 4f) + bodyState.RightLegInjury * 3f, 0f, 0f));

            Apply(ActorBone.FrontLeftShin, new Vector3(Mathf.Max(0f, -frontLeft) * 0.65f +
                crouch * 7f + sitWeight * 10f + airWeight * ascent * 3f, 0f, 0f));
            Apply(ActorBone.FrontRightShin, new Vector3(Mathf.Max(0f, -frontRight) * 0.65f +
                crouch * 7f + sitWeight * 10f + airWeight * ascent * 3f, 0f, 0f));
            Apply(ActorBone.HindLeftShin, new Vector3(Mathf.Max(0f, -hindLeft) * 0.72f +
                crouch * 12f + sitWeight * 18f + airWeight * ascent * 4f, 0f, 0f));
            Apply(ActorBone.HindRightShin, new Vector3(Mathf.Max(0f, -hindRight) * 0.72f +
                crouch * 12f + sitWeight * 18f + airWeight * ascent * 4f, 0f, 0f));

            Apply(ActorBone.FrontLeftFoot, new Vector3(Mathf.Max(0f, frontLeft) * 0.2f -
                airWeight * 5f + landingPulse * 4f, 0f, 0f));
            Apply(ActorBone.FrontRightFoot, new Vector3(Mathf.Max(0f, frontRight) * 0.2f -
                airWeight * 5f + landingPulse * 4f, 0f, 0f));
            Apply(ActorBone.HindLeftFoot, new Vector3(Mathf.Max(0f, hindLeft) * 0.2f -
                airWeight * 6f + landingPulse * 5f, 0f, 0f));
            Apply(ActorBone.HindRightFoot, new Vector3(Mathf.Max(0f, hindRight) * 0.2f -
                airWeight * 6f + landingPulse * 5f, 0f, 0f));

            float tailSway = Mathf.Sin(gaitPhase - 0.65f) * secondaryMotion *
                (4f + speed01 * 8f);
            float tailSettle = 1f - Mathf.Clamp01(reflectWeight * 0.72f +
                listenWeight * 0.18f + narrativeTension * 0.2f);
            Apply(ActorBone.TailBase, new Vector3(0f, tailSway * 0.45f * tailSettle,
                side * 2f - reflectWeight * 2f));
            Apply(ActorBone.TailMid, new Vector3(0f, tailSway * 0.75f * tailSettle,
                side * 3f - reflectWeight * 2.5f));
            Apply(ActorBone.TailTip, new Vector3(0f, tailSway * tailSettle,
                side * 4f - reflectWeight * 3f));
        }

        private void ApplyHeadPose(float recoil, float lateralRecoil, ActorNeuroMotorOutput motor)
        {
            ActorPhysiologySnapshot bodyState = physiology.Snapshot;
            float idleDrift = Mathf.Sin(Time.time * 0.43f + idlePhase) *
                (0.85f + narrativeTension * 0.55f) * Mathf.Clamp01(1f - GroundSpeed / 1.5f);
            float threatScan = bodyState.Stress *
                Mathf.Sin(Time.time * 1.35f + idlePhase) * 2.1f;
            float lookYaw = searchWeight *
                Mathf.Sin(Time.time * 1.8f + idlePhase) * 17f +
                narrativeTension * Mathf.Sin(Time.time * 0.72f + idlePhase) * 3.2f +
                (1f - searchWeight) * idleDrift + threatScan;
            float headGuard = bodyState.HeadInjury * 4f;
            float lookPitch = inspectWeight * 5f + reflectWeight * 7f +
                narrativeTension * 1.1f - narrativeConfidence * 0.55f + headGuard;
            float listenTilt = listenWeight * 6f;
            Transform activeLookTarget = HasTemporaryLookTarget
                ? temporaryLookTarget : lookTarget;
            if (activeLookTarget && visualRoot && focusWeight > 0.05f)
            {
                Vector3 origin = anatomy.Get(ActorBone.Head)
                    ? anatomy.Get(ActorBone.Head).position
                    : visualRoot.position + Vector3.up * 1.45f;
                Vector3 direction = activeLookTarget.position - origin;
                if (direction.sqrMagnitude > 0.001f)
                {
                    Vector3 local = visualRoot.InverseTransformDirection(direction.normalized);
                    float targetYaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                    float targetPitch = -Mathf.Atan2(local.y,
                        Mathf.Sqrt(local.x * local.x + local.z * local.z)) * Mathf.Rad2Deg;
                    float targetWeight = HasTemporaryLookTarget
                        ? 0.72f : Mathf.Max(0.35f, escortWeight);
                    lookYaw += Mathf.Clamp(targetYaw, -32f, 32f) * targetWeight;
                    lookPitch += Mathf.Clamp(targetPitch, -18f, 18f) * targetWeight;
                }
            }

            Apply(ActorBone.Neck, new Vector3(headLag * 0.6f + lookPitch * 0.28f -
                motor.NeckStabilization * motor.VestibularCounterRoll * 0.10f +
                motor.HeadCounterPitchDegrees * 0.35f,
                lookYaw * 0.35f + motor.HeadCounterYawDegrees * 0.35f,
                listenTilt - lateralRecoil * recoil * 4f));
            Apply(ActorBone.Head, new Vector3(-headLag * 0.35f + lookPitch * 0.65f +
                recoil * impactDirectionLocal.z * 7f + motor.HeadCounterPitchDegrees,
                lookYaw * 0.65f + motor.HeadCounterYawDegrees,
                listenTilt * 1.5f - lateralRecoil * recoil * 6f));
            Vector3 eyePose = new Vector3(
                motor.EyeCounterPitchDegrees - lookPitch * 0.12f,
                motor.EyeCounterYawDegrees + lookYaw * 0.12f, 0f);
            Apply(ActorBone.LeftEye, eyePose);
            Apply(ActorBone.RightEye, eyePose);
            Apply(ActorBone.Muzzle, new Vector3(lookPitch * 0.25f, lookYaw * 0.2f, 0f));
        }

        private void ApplyFingerPose(ActorNeuroMotorOutput motor)
        {
            float grip = Mathf.Max(
                Mathf.Max(interactWeight * 0.85f - inspectWeight * 0.55f, carryWeight),
                inspectWeight * 0.22f);
            ActorPhysiologySnapshot bodyState = physiology.Snapshot;
            grip = Mathf.Max(grip, narrativeTension * 0.12f);
            grip = Mathf.Max(grip, bodyState.Stress * 0.10f + bodyState.Adrenaline * 0.08f);
            grip = Mathf.Max(grip, motor.GripActivation);
            grip = Mathf.Max(grip, motor.SupportHandGrip);
            grip = Mathf.Max(grip, motor.ReloadDexterity * reloadWeight * 0.22f);
            if (grip <= 0.001f)
            {
                foreach (KeyValuePair<Transform, FingerChannel> pair in fingerChannels)
                    pair.Value.Pose.Apply(pair.Key, Vector3.zero, Vector3.zero);
                return;
            }

            Vector3 curlAxis = fingerCurlAxis.sqrMagnitude > 0.0001f
                ? fingerCurlAxis.normalized : Vector3.right;

            foreach (KeyValuePair<Transform, FingerChannel> pair in fingerChannels)
            {
                FingerChannel finger = pair.Value;
                Vector3 euler = curlAxis * (grip * gripCurl *
                    finger.DigitWeight * finger.SegmentWeight);
                if (finger.IsThumb)
                    euler += new Vector3(
                        thumbOppositionEuler.x,
                        thumbOppositionEuler.y * finger.Side,
                        thumbOppositionEuler.z) * grip;

                finger.Pose.Apply(pair.Key, euler, Vector3.zero);
            }
        }

        private void Apply(ActorBone bone, Vector3 eulerOffset, Vector3 positionOffset = default)
        {
            if (anatomy == null)
                return;

            Transform target = anatomy.Get(bone);
            if (!target)
                return;

            if (boneChannels.TryGetValue(bone, out PoseChannel channel))
                channel.Apply(target, eulerOffset, positionOffset);
        }

        private void HandleDamage(float current, float maximum, DamageInfo damage)
        {
            ApplyImpact(damage);
        }

        private void RestoreAllChannels()
        {
            foreach (KeyValuePair<ActorBone, PoseChannel> pair in boneChannels)
                if (anatomy != null)
                    pair.Value.Restore(anatomy.Get(pair.Key));

            foreach (KeyValuePair<Transform, FingerChannel> pair in fingerChannels)
                pair.Value.Pose.Restore(pair.Key);
        }

        private void OnEnable()
        {
            previousActorRotation = transform.rotation;
            hasRotationSample = true;
            localAngularVelocityDegreesPerSecond = Vector3.zero;
        }

        private void OnDisable()
        {
            RestoreAllChannels();
            neuroMotor.Reset();
            lastNeuroMotor = default;
            weaponReloadProgress = 0f;
            localAngularVelocityDegreesPerSecond = Vector3.zero;
            hasRotationSample = false;
        }

        private void OnDestroy()
        {
            RestoreAllChannels();
            if (health)
                health.Damaged -= HandleDamage;
        }

        public string BuildDiagnostics()
        {
            if (anatomy == null)
                return "Anatomy rig is not bound.";

            ActorPhysiologySnapshot state = physiology.Snapshot;
            return anatomy.BuildReport() +
                "\nMovement source: " + (characterController ? "CharacterController" :
                    navAgent ? "NavMeshAgent" : "root transform sampling") +
                "\nAnimation source: " + (animator ? "Animator" :
                    legacyAnimation ? "Legacy Animation" : "procedural pose only") +
                "\nNeuroBody: HR " + state.HeartRateBpm.ToString("0") + " bpm | breathing " +
                    state.BreathingRatePerMinute.ToString("0") + "/min | fatigue " +
                    (state.MuscleFatigue * 100f).ToString("0") + "% | stress " +
                    (state.Stress * 100f).ToString("0") + "% | balance " +
                    (state.Balance * 100f).ToString("0") + "% | temp " +
                    state.BodyTemperatureC.ToString("0.0") + " C" +
                "\nNeuroMotor: slow " + (lastNeuroMotor.SlowMotorUnitRecruitment * 100f).ToString("0") +
                "% | fast " + (lastNeuroMotor.FastMotorUnitRecruitment * 100f).ToString("0") +
                "% | capacity " + (lastNeuroMotor.MotorForceCapacity * 100f).ToString("0") +
                "% | brace " + (lastNeuroMotor.AxialBrace * 100f).ToString("0") +
                "% | tremor " + (lastNeuroMotor.TremorAmplitude * 100f).ToString("0") +
                "% | gaze " + lastNeuroMotor.EyeCounterYawDegrees.ToString("0.0") + " deg" +
                " | landing " + (lastNeuroMotor.LandingAbsorption * 100f).ToString("0") +
                "% | slip " + (lastNeuroMotor.SlipRisk * 100f).ToString("0") + "%";
        }
    }
}
