using UnityEngine;

namespace DeadEarth.Characters
{
    /// <summary>
    /// Bounded neuromuscular control signals produced from movement and the existing
    /// gameplay physiology model. These are motor-control outputs, not clinical measurements.
    /// </summary>
    public struct ActorNeuroMotorOutput
    {
        public float LeftHipDrive { get; internal set; }
        public float RightHipDrive { get; internal set; }
        public float LeftKneeFlexion { get; internal set; }
        public float RightKneeFlexion { get; internal set; }
        public float LeftAnkleStiffness { get; internal set; }
        public float RightAnkleStiffness { get; internal set; }
        public float AxialBrace { get; internal set; }
        public float VestibularCounterRoll { get; internal set; }
        public float NeckStabilization { get; internal set; }
        public float LeftShoulderStabilization { get; internal set; }
        public float RightShoulderStabilization { get; internal set; }
        public float ProtectiveGuardLeft { get; internal set; }
        public float ProtectiveGuardRight { get; internal set; }
        public float GripActivation { get; internal set; }
        public float CoContraction { get; internal set; }
        public float SlowMotorUnitRecruitment { get; internal set; }
        public float FastMotorUnitRecruitment { get; internal set; }
        public float MotorForceCapacity { get; internal set; }
        public float TremorAmplitude { get; internal set; }
        public float TremorOscillation { get; internal set; }
        public float RespiratoryCoupling { get; internal set; }
        public float EyeCounterYawDegrees { get; internal set; }
        public float EyeCounterPitchDegrees { get; internal set; }
        public float HeadCounterYawDegrees { get; internal set; }
        public float HeadCounterPitchDegrees { get; internal set; }
        public float LandingAbsorption { get; internal set; }
        public float SlipRisk { get; internal set; }
        public float AnticipatoryLeanPitchDegrees { get; internal set; }
        public float AnticipatoryLeanRollDegrees { get; internal set; }
        public float AimStability { get; internal set; }
        public float SupportHandGrip { get; internal set; }
        public float ReloadDexterity { get; internal set; }
        public float WeaponRecoilPitchDegrees { get; internal set; }
        public float WeaponRecoilYawDegrees { get; internal set; }
    }

    /// <summary>
    /// Deterministic neuro-musculoskeletal controller:
    /// central-pattern gait drive, size-principle motor-unit recruitment, reciprocal
    /// inhibition, short-latency stretch/vestibular correction, protective co-contraction,
    /// fatigue-dependent force capacity and low-amplitude physiological tremor.
    ///
    /// The model drives existing authored joints. It never fabricates bones, owns root
    /// motion, or changes the gameplay movement controller.
    /// </summary>
    public sealed class ActorNeuroMotorSystem
    {
        private const float ReferenceRunSpeed = 4.8f;
        private const float StretchReflexTimeConstant = 0.045f;
        private const float PosturalTimeConstant = 0.115f;
        private const float VoluntaryTimeConstant = 0.165f;
        private const float TremorEnvelopeTimeConstant = 0.24f;
        private const float TwoPi = Mathf.PI * 2f;

        private float leftHipState;
        private float rightHipState;
        private float leftKneeState;
        private float rightKneeState;
        private float leftAnkleState;
        private float rightAnkleState;
        private float axialBraceState;
        private float vestibularState;
        private float neckState;
        private float leftShoulderState;
        private float rightShoulderState;
        private float leftGuardState;
        private float rightGuardState;
        private float gripState;
        private float coContractionState;
        private float tremorEnvelopeState;
        private float eyeCounterYawState;
        private float eyeCounterPitchState;
        private float headCounterYawState;
        private float headCounterPitchState;
        private float landingAbsorptionState;
        private float slipRiskState;
        private float anticipatoryPitchState;
        private float anticipatoryRollState;
        private float aimStabilityState;
        private float supportHandGripState;
        private float reloadDexterityState;
        private float firePulseState;

        public ActorNeuroMotorOutput Step(
            float deltaTime,
            float gaitPhaseRadians,
            float groundSpeedMetersPerSecond,
            Vector3 localPlanarVelocity,
            Vector3 localAcceleration,
            float verticalSpeedMetersPerSecond,
            bool grounded,
            ActorAction action,
            float gripIntent,
            ActorPhysiologySnapshot physiology,
            float threat,
            float timeSeconds,
            float actorPhaseOffset)
        {
            return Step(deltaTime, gaitPhaseRadians, groundSpeedMetersPerSecond,
                localPlanarVelocity, localAcceleration, Vector3.zero,
                verticalSpeedMetersPerSecond, grounded, action, gripIntent,
                physiology, threat, timeSeconds, actorPhaseOffset, 0f);
        }

        public ActorNeuroMotorOutput Step(
            float deltaTime,
            float gaitPhaseRadians,
            float groundSpeedMetersPerSecond,
            Vector3 localPlanarVelocity,
            Vector3 localAcceleration,
            Vector3 localAngularVelocityDegreesPerSecond,
            float verticalSpeedMetersPerSecond,
            bool grounded,
            ActorAction action,
            float gripIntent,
            ActorPhysiologySnapshot physiology,
            float threat,
            float timeSeconds,
            float actorPhaseOffset,
            float gazeLockWeight)
        {
            float dt = Mathf.Clamp(FiniteOr(deltaTime, 1f / 60f), 0.0001f, 0.05f);
            float speed = Mathf.Max(0f, FiniteOr(groundSpeedMetersPerSecond, 0f));
            float speed01 = Mathf.Clamp01(speed / ReferenceRunSpeed);
            float fatigue = Clamp01(FiniteOr(physiology.MuscleFatigue, 0f));
            float stress = Clamp01(FiniteOr(physiology.Stress, 0f));
            float adrenaline = Clamp01(FiniteOr(physiology.Adrenaline, 0f));
            float balance = Clamp01(FiniteOr(physiology.Balance, 1f));
            float load = Clamp01(FiniteOr(physiology.CarriedLoad, 0f));
            float wetness = Clamp01(FiniteOr(physiology.SurfaceWetness, 0f));
            float heartRate = Mathf.Clamp(FiniteOr(physiology.HeartRateBpm, 72f), 48f, 190f);
            float cardiacLoad = Clamp01((heartRate - 68f) / 122f);
            float overallInjury = Clamp01(FiniteOr(physiology.OverallInjury, 0f));
            float torsoInjury = Clamp01(FiniteOr(physiology.TorsoInjury, 0f));
            float headInjury = Clamp01(FiniteOr(physiology.HeadInjury, 0f));
            float leftArmInjury = Clamp01(FiniteOr(physiology.LeftArmInjury, 0f));
            float rightArmInjury = Clamp01(FiniteOr(physiology.RightArmInjury, 0f));
            float leftLegInjury = Clamp01(FiniteOr(physiology.LeftLegInjury, 0f));
            float rightLegInjury = Clamp01(FiniteOr(physiology.RightLegInjury, 0f));
            float breathingRate = Mathf.Clamp(
                FiniteOr(physiology.BreathingRatePerMinute, 12f), 8f, 48f);
            float temperature = Mathf.Clamp(
                FiniteOr(physiology.BodyTemperatureC, 36.8f), 34.5f, 38.2f);
            float coldExposure = Clamp01((36.5f - temperature) / 1.5f);
            float threat01 = Clamp01(threat);
            float lateralVelocity = FiniteOr(localPlanarVelocity.x, 0f);
            float lateralAcceleration = FiniteOr(localAcceleration.x, 0f);
            float forwardAcceleration = FiniteOr(localAcceleration.z, 0f);
            float verticalSpeed = FiniteOr(verticalSpeedMetersPerSecond, 0f);
            float phase = FiniteOr(gaitPhaseRadians, 0f) + FiniteOr(actorPhaseOffset, 0f);
            float yawRate = FiniteOr(localAngularVelocityDegreesPerSecond.y, 0f);
            float pitchRate = FiniteOr(localAngularVelocityDegreesPerSecond.x, 0f);
            float gazeWeight = Clamp01(FiniteOr(gazeLockWeight, 0f));

            // Vestibulo-ocular and vestibulo-collic stabilization counter-rotate the
            // eyes/head against rapid actor turns, without taking camera/root ownership.
            float eyeYawTarget = Mathf.Clamp(-yawRate * 0.06f, -8f, 8f) * gazeWeight;
            float eyePitchTarget = Mathf.Clamp(-pitchRate * 0.045f, -5f, 5f) * gazeWeight;
            float headYawTarget = Mathf.Clamp(-yawRate * 0.015f, -2.4f, 2.4f) * gazeWeight;
            float headPitchTarget = Mathf.Clamp(-pitchRate * 0.012f, -1.8f, 1.8f) * gazeWeight;
            eyeCounterYawState = Follow(
                eyeCounterYawState, eyeYawTarget, dt, StretchReflexTimeConstant);
            eyeCounterPitchState = Follow(
                eyeCounterPitchState, eyePitchTarget, dt, StretchReflexTimeConstant);
            headCounterYawState = Follow(
                headCounterYawState, headYawTarget, dt, PosturalTimeConstant);
            headCounterPitchState = Follow(
                headCounterPitchState, headPitchTarget, dt, PosturalTimeConstant);

            bool jumpAction = action == ActorAction.Jump;
            bool aimAction = action == ActorAction.Aim;
            bool fireAction = action == ActorAction.Fire;
            bool reloadAction = action == ActorAction.Reload;
            bool swapAction = action == ActorAction.Swap;
            bool carryAction = action == ActorAction.Carry;
            bool pickupAction = action == ActorAction.Pickup || action == ActorAction.Interact;
            bool impactAction = action == ActorAction.Hit || action == ActorAction.Fall ||
                action == ActorAction.Land || action == ActorAction.Dead;
            bool landingAction = action == ActorAction.Fall || action == ActorAction.Land;
            bool precisionAction = aimAction || action == ActorAction.Listen ||
                action == ActorAction.Inspect || action == ActorAction.Search ||
                action == ActorAction.Signal;

            float actionGuard = action == ActorAction.Hit || action == ActorAction.Fall ||
                action == ActorAction.Land ? 0.22f :
                action == ActorAction.Dead ? 0.08f : 0f;
            threat01 = Mathf.Max(threat01, actionGuard);

            // Feed-forward landing preparation begins while airborne and descending.
            // Slip risk combines traction loss, lateral motion and reduced postural reserve.
            float descentSpeed = Mathf.Max(0f, -verticalSpeed);
            float airborneLandingPrediction = !grounded
                ? SmoothStep(1.0f, 6.0f, descentSpeed) : 0f;
            float landingTarget = action == ActorAction.Land
                ? 0.78f
                : airborneLandingPrediction * (action == ActorAction.Fall ? 1f : 0.82f);
            landingAbsorptionState = Follow(
                landingAbsorptionState, landingTarget, dt, 0.105f);

            float lateralMotionDemand = Clamp01(
                Mathf.Abs(lateralVelocity) / 3.2f +
                Mathf.Abs(lateralAcceleration) / 36f);
            float slipTarget = Clamp01(
                wetness * lateralMotionDemand * speed01 +
                (1f - balance) * 0.18f + wetness * load * 0.08f);
            slipRiskState = Follow(slipRiskState, slipTarget, dt, 0.18f);

            float anticipatoryPitchTarget = Mathf.Clamp(
                -forwardAcceleration * 0.12f + landingAbsorptionState * 1.6f -
                (carryAction ? 0.35f : 0f), -8f, 8f);
            float lateralSlipSign = lateralVelocity > 0.001f ? 1f :
                lateralVelocity < -0.001f ? -1f : 0f;
            float anticipatoryRollTarget = Mathf.Clamp(
                -lateralAcceleration * 0.12f -
                lateralSlipSign * slipRiskState * 1.8f, -8f, 8f);
            anticipatoryPitchState = Follow(
                anticipatoryPitchState, anticipatoryPitchTarget, dt, 0.085f);
            anticipatoryRollState = Follow(
                anticipatoryRollState, anticipatoryRollTarget, dt, 0.075f);

            // Henneman-style size principle: low-threshold slow units recruit first;
            // fast/high-threshold units join only as force demand rises.
            float jumpBurst = jumpAction ? 0.18f : 0f;
            float impactBurst = impactAction ? 0.07f : 0f;
            float forceDemand = Clamp01(0.06f + speed01 * 0.66f + load * 0.13f +
                threat01 * 0.08f + (grounded ? 0f : 0.10f) +
                Mathf.Abs(verticalSpeed) * 0.012f + jumpBurst + impactBurst);
            float fastRecruitmentDemand = Clamp01(forceDemand +
                (jumpAction ? 0.24f : 0f) + (action == ActorAction.Run ? 0.025f : 0f));
            float slowUnits = forceDemand * 0.70f;
            float fastUnits = SmoothStep(0.34f, 1f, fastRecruitmentDemand) * 0.30f;
            float fatiguePenalty = fatigue * (0.20f + fastUnits * 0.58f);
            float forceCapacity = Clamp01(1f - fatiguePenalty - overallInjury * 0.24f);

            float phaseSin = Mathf.Sin(phase);
            float leftSwing = Clamp01(0.5f + 0.5f * phaseSin);
            float rightSwing = 1f - leftSwing;
            float leftFlexor = Mathf.Max(0f, phaseSin);
            float rightFlexor = Mathf.Max(0f, -phaseSin);

            // Alternating spinal locomotor drive. Reciprocal inhibition reduces the
            // antagonist channel while retaining a small tonic stance signal.
            float leftHipTarget = forceDemand * (0.30f + 0.70f * leftSwing) *
                forceCapacity * (1f - leftLegInjury * 0.62f);
            float rightHipTarget = forceDemand * (0.30f + 0.70f * rightSwing) *
                forceCapacity * (1f - rightLegInjury * 0.62f);
            float leftKneeTarget = forceDemand * (0.16f + 0.84f * leftFlexor) *
                forceCapacity * (1f - leftLegInjury * 0.70f) +
                landingAbsorptionState * 0.72f;
            float rightKneeTarget = forceDemand * (0.16f + 0.84f * rightFlexor) *
                forceCapacity * (1f - rightLegInjury * 0.70f) +
                landingAbsorptionState * 0.72f;

            // Fast stretch/vestibular response counters lateral acceleration and drift.
            float vestibularTarget = Mathf.Clamp(
                -lateralAcceleration / 18f -
                lateralVelocity * (0.10f + wetness * 0.06f), -1f, 1f);
            vestibularState = Follow(
                vestibularState, vestibularTarget, dt, StretchReflexTimeConstant);

            float balanceDeficit = 1f - balance;
            float braceTarget = Clamp01(0.07f + load * 0.22f +
                (carryAction ? 0.18f : 0f) + threat01 * 0.15f +
                balanceDeficit * 0.42f + torsoInjury * 0.16f + cardiacLoad * 0.05f +
                landingAbsorptionState * 0.16f + slipRiskState * 0.12f +
                Mathf.Abs(lateralAcceleration) * 0.014f +
                Mathf.Abs(forwardAcceleration) * 0.005f +
                Mathf.Abs(verticalSpeed) * 0.008f + (impactAction ? 0.12f : 0f));
            axialBraceState = Follow(
                axialBraceState, braceTarget, dt, PosturalTimeConstant);

            float coContractionTarget = Clamp01(0.06f + threat01 * 0.18f +
                balanceDeficit * 0.22f + load * 0.12f +
                overallInjury * 0.16f + torsoInjury * 0.12f +
                (carryAction ? 0.12f : 0f) + (aimAction ? 0.08f : 0f) +
                (fireAction ? 0.16f : 0f) + (impactAction ? 0.26f : 0f) +
                landingAbsorptionState * 0.30f + slipRiskState * 0.30f +
                (1f - (grounded ? 1f : 0.78f)) * 0.12f);
            coContractionState = Follow(
                coContractionState, coContractionTarget, dt, PosturalTimeConstant);

            float neckTarget = Clamp01(0.10f + speed01 * 0.07f +
                balanceDeficit * 0.25f + threat01 * 0.08f + headInjury * 0.12f +
                (precisionAction ? 0.18f : 0f));
            neckState = Follow(neckState, neckTarget, dt, StretchReflexTimeConstant);

            // The firing transient is updated before computing the current-frame aim target,
            // so the shot-induced stability deficit feeds the next ballistic decision.
            float recoilTarget = fireAction ? 1f : 0f;
            firePulseState = Follow(firePulseState, recoilTarget, dt,
                fireAction ? 0.022f : 0.095f);

            float aimMovementPenalty = speed01 * 0.17f +
                balanceDeficit * 0.12f +
                Clamp01(Mathf.Abs(lateralVelocity) / 3.2f) * 0.07f +
                Clamp01(Mathf.Abs(lateralAcceleration) / 36f) * 0.05f +
                Clamp01(Mathf.Abs(verticalSpeed) / 4f) * 0.05f +
                (!grounded ? 0.18f : 0f) +
                Clamp01(Mathf.Abs(yawRate) / 260f) * 0.08f +
                firePulseState * 0.15f;
            float aimTarget = aimAction
                ? Clamp01(0.94f - fatigue * 0.30f -
                    Mathf.Max(leftArmInjury, rightArmInjury) * 0.62f -
                    stress * 0.12f - cardiacLoad * 0.08f -
                    aimMovementPenalty)
                : 0f;
            aimStabilityState = Follow(
                aimStabilityState, aimTarget, dt, 0.13f);

            float reloadTarget = reloadAction
                ? Clamp01(0.98f - fatigue * 0.28f -
                    rightArmInjury * 0.52f - leftArmInjury * 0.34f -
                    stress * 0.10f)
                : 0f;
            reloadDexterityState = Follow(
                reloadDexterityState, reloadTarget, dt, 0.17f);

            float supportGripTarget = aimAction ? 0.68f :
                reloadAction ? 0.38f :
                carryAction ? 0.62f :
                pickupAction ? 0.40f :
                swapAction ? 0.28f :
                action == ActorAction.Signal ? 0.22f : 0f;
            supportHandGripState = Follow(
                supportHandGripState, supportGripTarget, dt, VoluntaryTimeConstant);

            // Keep regional guarding lateralized; systemic injury is handled by axial bracing.
            float leftGuardTarget = Clamp01(leftArmInjury * 0.78f + threat01 * 0.08f);
            float rightGuardTarget = Clamp01(rightArmInjury * 0.78f + threat01 * 0.08f);
            leftGuardState = Follow(leftGuardState, leftGuardTarget, dt, PosturalTimeConstant);
            rightGuardState = Follow(rightGuardState, rightGuardTarget, dt, PosturalTimeConstant);

            float shoulderBase = Clamp01(axialBraceState * 0.58f +
                load * 0.13f + threat01 * 0.07f +
                aimStabilityState * 0.28f + (reloadAction ? 0.10f : 0f));
            float leftShoulderTarget = Clamp01(shoulderBase + leftGuardState * 0.25f);
            float rightShoulderTarget = Clamp01(shoulderBase + rightGuardState * 0.25f);
            leftShoulderState = Follow(
                leftShoulderState, leftShoulderTarget, dt, PosturalTimeConstant);
            rightShoulderState = Follow(
                rightShoulderState, rightShoulderTarget, dt, PosturalTimeConstant);

            float gripTarget = Clamp01(Mathf.Max(
                Mathf.Max(Clamp01(gripIntent),
                    stress * 0.08f + adrenaline * 0.05f + load * 0.18f),
                carryAction ? 0.62f : pickupAction ? 0.40f :
                    aimAction ? 0.48f : reloadAction ? 0.42f :
                    swapAction ? 0.26f :
                    action == ActorAction.Signal ? 0.22f : 0f));
            gripState = Follow(gripState, gripTarget, dt, VoluntaryTimeConstant);

            float landingStiffness = landingAction ? 0.24f : 0f;
            float wetTractionCorrection = wetness * 0.10f;
            float leftAnkleTarget = Clamp01(0.08f + (1f - leftSwing) *
                forceDemand * 0.34f + coContractionState * 0.54f +
                leftLegInjury * 0.12f + landingStiffness + wetTractionCorrection +
                landingAbsorptionState * 0.32f + slipRiskState * 0.36f);
            float rightAnkleTarget = Clamp01(0.08f + (1f - rightSwing) *
                forceDemand * 0.34f + coContractionState * 0.54f +
                rightLegInjury * 0.12f + landingStiffness + wetTractionCorrection +
                landingAbsorptionState * 0.32f + slipRiskState * 0.36f);
            leftHipState = Follow(leftHipState, leftHipTarget, dt, VoluntaryTimeConstant);
            rightHipState = Follow(rightHipState, rightHipTarget, dt, VoluntaryTimeConstant);
            leftKneeState = Follow(leftKneeState, leftKneeTarget, dt, StretchReflexTimeConstant);
            rightKneeState = Follow(rightKneeState, rightKneeTarget, dt, StretchReflexTimeConstant);
            leftAnkleState = Follow(leftAnkleState, leftAnkleTarget, dt, StretchReflexTimeConstant);
            rightAnkleState = Follow(rightAnkleState, rightAnkleTarget, dt, StretchReflexTimeConstant);

            // Tremor remains sub-degree at the pose layer and is modulated by stress,
            // adrenaline, fatigue and cold exposure rather than unseeded random jitter.
            float tremorTarget = Clamp01(stress * adrenaline * 0.24f +
                fatigue * 0.12f + coldExposure * 0.34f + cardiacLoad * 0.04f +
                Mathf.Max(leftArmInjury, rightArmInjury) * 0.08f);
            tremorEnvelopeState = Follow(
                tremorEnvelopeState, tremorTarget, dt, TremorEnvelopeTimeConstant);
            float tremorFrequency = Mathf.Lerp(8.5f, 12.0f,
                Clamp01(stress * 0.65f + adrenaline * 0.35f));
            float tremorWave = Mathf.Sin(
                FiniteOr(timeSeconds, 0f) * tremorFrequency * TwoPi +
                FiniteOr(actorPhaseOffset, 0f));
            float respiratoryPhase = FiniteOr(timeSeconds, 0f) *
                (breathingRate / 60f) * TwoPi + FiniteOr(actorPhaseOffset, 0f);
            float respiratoryScale = aimAction ? 0.34f : precisionAction ? 0.45f : 1f;
            respiratoryScale *= 1f - torsoInjury * 0.55f;
            float respiratoryCoupling = Mathf.Sin(respiratoryPhase) *
                0.12f * respiratoryScale;

            ActorNeuroMotorOutput output = new ActorNeuroMotorOutput
            {
                LeftHipDrive = Clamp01(leftHipState),
                RightHipDrive = Clamp01(rightHipState),
                LeftKneeFlexion = Clamp01(leftKneeState),
                RightKneeFlexion = Clamp01(rightKneeState),
                LeftAnkleStiffness = Clamp01(leftAnkleState),
                RightAnkleStiffness = Clamp01(rightAnkleState),
                AxialBrace = Clamp01(axialBraceState),
                VestibularCounterRoll = Mathf.Clamp(vestibularState * 2.4f, -2.4f, 2.4f),
                NeckStabilization = Clamp01(neckState),
                LeftShoulderStabilization = Clamp01(leftShoulderState),
                RightShoulderStabilization = Clamp01(rightShoulderState),
                ProtectiveGuardLeft = Clamp01(leftGuardState),
                ProtectiveGuardRight = Clamp01(rightGuardState),
                GripActivation = Clamp01(gripState),
                CoContraction = Clamp01(coContractionState),
                SlowMotorUnitRecruitment = Clamp01(slowUnits),
                FastMotorUnitRecruitment = Clamp01(fastUnits),
                MotorForceCapacity = Clamp01(forceCapacity),
                TremorAmplitude = Clamp01(tremorEnvelopeState),
                TremorOscillation = Mathf.Clamp(tremorWave, -1f, 1f),
                RespiratoryCoupling = Mathf.Clamp(respiratoryCoupling, -0.12f, 0.12f),
                EyeCounterYawDegrees = Mathf.Clamp(eyeCounterYawState, -8f, 8f),
                EyeCounterPitchDegrees = Mathf.Clamp(eyeCounterPitchState, -5f, 5f),
                HeadCounterYawDegrees = Mathf.Clamp(headCounterYawState, -2.4f, 2.4f),
                HeadCounterPitchDegrees = Mathf.Clamp(headCounterPitchState, -1.8f, 1.8f),
                LandingAbsorption = Clamp01(landingAbsorptionState),
                SlipRisk = Clamp01(slipRiskState),
                AnticipatoryLeanPitchDegrees = Mathf.Clamp(anticipatoryPitchState, -8f, 8f),
                AnticipatoryLeanRollDegrees = Mathf.Clamp(anticipatoryRollState, -8f, 8f),
                AimStability = Clamp01(aimStabilityState),
                SupportHandGrip = Clamp01(supportHandGripState),
                ReloadDexterity = Clamp01(reloadDexterityState),
                WeaponRecoilPitchDegrees = -3.2f * Clamp01(firePulseState),
                WeaponRecoilYawDegrees = Mathf.Sin(
                    FiniteOr(actorPhaseOffset, 0f) * 11f +
                    FiniteOr(gaitPhaseRadians, 0f) * 0.17f) *
                    0.8f * Clamp01(firePulseState)
            };
            return output;
        }

        public void Reset()
        {
            leftHipState = 0f;
            rightHipState = 0f;
            leftKneeState = 0f;
            rightKneeState = 0f;
            leftAnkleState = 0f;
            rightAnkleState = 0f;
            axialBraceState = 0f;
            vestibularState = 0f;
            neckState = 0f;
            leftShoulderState = 0f;
            rightShoulderState = 0f;
            leftGuardState = 0f;
            rightGuardState = 0f;
            gripState = 0f;
            coContractionState = 0f;
            tremorEnvelopeState = 0f;
            eyeCounterYawState = 0f;
            eyeCounterPitchState = 0f;
            headCounterYawState = 0f;
            headCounterPitchState = 0f;
            landingAbsorptionState = 0f;
            slipRiskState = 0f;
            anticipatoryPitchState = 0f;
            anticipatoryRollState = 0f;
            aimStabilityState = 0f;
            supportHandGripState = 0f;
            reloadDexterityState = 0f;
            firePulseState = 0f;
        }

        private static float Follow(float current, float target, float deltaTime, float timeConstant)
        {
            float alpha = 1f - Mathf.Exp(-deltaTime / Mathf.Max(0.001f, timeConstant));
            return Mathf.Lerp(current, target, alpha);
        }

        private static float SmoothStep(float minimum, float maximum, float value)
        {
            float t = Mathf.InverseLerp(minimum, maximum, value);
            return t * t * (3f - 2f * t);
        }

        private static float Clamp01(float value)
        {
            return Mathf.Clamp01(FiniteOr(value, 0f));
        }

        private static float FiniteOr(float value, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;
        }
    }
}
