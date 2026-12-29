using DeadEarth.Characters;
using DeadEarth.Combat;
using UnityEngine;

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

static void Near(float actual, float expected, string message, float tolerance = 0.0001f)
{
    Require(MathF.Abs(actual - expected) <= tolerance,
        $"{message}: expected {expected}, got {actual}");
}

Near(CharacterAnimationTuning.CalculatePlaybackRate(2.2f, 2.2f), 1f,
    "Nominal walk cadence");
Near(CharacterAnimationTuning.CalculatePlaybackRate(1.1f, 2.2f, 0.1f, 2f), 0.5f,
    "Half-speed cadence");
Near(CharacterAnimationTuning.CalculatePlaybackRate(3.3f, 2.2f, 0.1f, 2f), 1.5f,
    "One-and-a-half-speed cadence");
Near(CharacterAnimationTuning.CalculatePlaybackRate(0f, 2.2f),
    CharacterAnimationTuning.MinimumPlaybackRate, "Minimum cadence clamp");
Near(CharacterAnimationTuning.CalculatePlaybackRate(100f, 2.2f),
    CharacterAnimationTuning.MaximumPlaybackRate, "Maximum cadence clamp");
Near(CharacterAnimationTuning.CalculatePlaybackRate(float.NaN, 2.2f), 1f,
    "NaN neutral fallback");
Near(CharacterAnimationTuning.CalculatePlaybackRate(2.2f, float.PositiveInfinity), 1f,
    "Infinity neutral fallback");
Near(CharacterAnimationTuning.CalculatePlaybackRate(2.2f, 0f), 1f,
    "Zero reference neutral fallback");

Require(CharacterAnimationTuning.IsLocomotionState("Walk"), "Walk state detection");
Require(CharacterAnimationTuning.IsLocomotionState("Run"), "Run state detection");
Require(CharacterAnimationTuning.IsLocomotionState("Stalk"), "Stalk state detection");
Require(!CharacterAnimationTuning.IsLocomotionState("Aim"), "Aim is not locomotion");
Require(!CharacterAnimationTuning.IsLocomotionState("Reload"), "Reload is not locomotion");

Near(CharacterAnimationTuning.ReferenceSpeedForState("Walk"), 2.2f,
    "Walk reference speed");
Near(CharacterAnimationTuning.ReferenceSpeedForState("Run"), 3.8f,
    "Run reference speed");
Near(CharacterAnimationTuning.ReferenceSpeedForState("Sprint"), 5.0f,
    "Sprint reference speed");
Near(CharacterAnimationTuning.ReferenceSpeedForState("Stalk"), 1.35f,
    "Crouched reference speed");
Near(CharacterAnimationTuning.AdvanceGaitPhase(0f, 2.2f, 1.1f, 0.5f), 0.5f, "Half gait-cycle phase");
Near(CharacterAnimationTuning.AdvanceGaitPhase(0f, 2.2f, 1.1f, 1f), 0f, "Wrapped gait-cycle phase");
Near(CharacterAnimationTuning.AdvanceGaitPhase(0.95f, 2.2f, 1.1f, 0.2f), 0.15f, "Gait-phase wrap");
Near(CharacterAnimationTuning.AdvanceGaitPhase(0.35f, 0f, 1.1f, 0.2f), 0.35f, "Stationary gait phase hold");
Near(CharacterAnimationTuning.AdvanceGaitPhase(float.NaN, 2.2f, 1.1f, 0.2f), 0.2f, "Non-finite phase falls back to zero before advancing");


var restedPhysiology = new ActorPhysiologyModel();
var restedMotorController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput restedMotor = restedMotorController.Step(
    1f / 60f, 1.1f, 4.5f, Vector3.zero, Vector3.zero, 0f,
    true, ActorAction.Run, 0f, restedPhysiology.Snapshot, 0.1f, 1f, 0f);

var fatiguedPhysiology = new ActorPhysiologyModel();
for (int i = 0; i < 1200; i++)
    fatiguedPhysiology.Step(0.1f, 1f, 0f, 0.2f, 18f, 0f, 0f);
var fatiguedController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput fatiguedMotor = fatiguedController.Step(
    1f / 60f, 1.1f, 4.5f, Vector3.zero, Vector3.zero, 0f,
    true, ActorAction.Run, 0f, fatiguedPhysiology.Snapshot, 0.1f, 1f, 0f);
Require(fatiguedPhysiology.Snapshot.MuscleFatigue > restedPhysiology.Snapshot.MuscleFatigue,
    "Sustained exertion must accumulate fatigue");
Require(fatiguedMotor.MotorForceCapacity < restedMotor.MotorForceCapacity,
    "Fatigue must reduce available motor force capacity");

var healthyArmPhysiology = new ActorPhysiologyModel();
var injuredArmPhysiology = new ActorPhysiologyModel();
injuredArmPhysiology.AddLocalizedInjury(ActorInjuryRegion.RightArm, 0.8f);
var healthyArmController = new ActorNeuroMotorSystem();
var injuredArmController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput healthyArm = healthyArmController.Step(
    1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero, 0f,
    true, ActorAction.Idle, 0f, healthyArmPhysiology.Snapshot, 0f, 0f, 0f);
ActorNeuroMotorOutput injuredArm = injuredArmController.Step(
    1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero, 0f,
    true, ActorAction.Idle, 0f, injuredArmPhysiology.Snapshot, 0f, 0f, 0f);
Require(injuredArm.ProtectiveGuardRight > healthyArm.ProtectiveGuardRight,
    "Right-arm injury must raise ipsilateral protective guarding");
Near(injuredArm.ProtectiveGuardLeft, healthyArm.ProtectiveGuardLeft,
    "Uninjured left arm must not inherit right-arm guarding");

var reflexController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput reflexOutput = default;
for (int i = 0; i < 12; i++)
    reflexOutput = reflexController.Step(
        0.0167f, 0f, 1.2f, new Vector3(0.1f, 0f, 0f),
        new Vector3(4f, 0f, 0f), 0f, true, ActorAction.Walk,
        0f, restedPhysiology.Snapshot, 0.1f, i * 0.0167f, 0f);
Require(reflexOutput.VestibularCounterRoll < 0f,
    "Rightward lateral acceleration must produce opposing counter-roll");

var deterministicA = new ActorNeuroMotorSystem();
var deterministicB = new ActorNeuroMotorSystem();
var deterministicPhysiology = new ActorPhysiologyModel();
deterministicPhysiology.AddStressImpulse(0.4f);
ActorNeuroMotorOutput outputA = default;
ActorNeuroMotorOutput outputB = default;
for (int i = 0; i < 120; i++)
{
    float time = i / 60f;
    outputA = deterministicA.Step(1f / 60f, time * 3.2f, 3.4f,
        new Vector3(0.12f, 0f, 2.8f), new Vector3(0.6f, 0f, 0.25f),
        0f, true, ActorAction.Run, 0.15f, deterministicPhysiology.Snapshot,
        0.25f, time, 0.4f);
    outputB = deterministicB.Step(1f / 60f, time * 3.2f, 3.4f,
        new Vector3(0.12f, 0f, 2.8f), new Vector3(0.6f, 0f, 0.25f),
        0f, true, ActorAction.Run, 0.15f, deterministicPhysiology.Snapshot,
        0.25f, time, 0.4f);
}
Near(outputA.LeftHipDrive, outputB.LeftHipDrive, "Deterministic left hip drive", 0.000001f);
Near(outputA.AxialBrace, outputB.AxialBrace, "Deterministic axial brace", 0.000001f);
Near(outputA.VestibularCounterRoll, outputB.VestibularCounterRoll,
    "Deterministic vestibular response", 0.000001f);
Near(outputA.TremorOscillation, outputB.TremorOscillation,
    "Deterministic tremor phase", 0.000001f);

var malformedController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput malformedOutput = malformedController.Step(
    float.NaN, float.NaN, float.PositiveInfinity,
    new Vector3(float.NaN, 0f, float.PositiveInfinity),
    new Vector3(10000f, 0f, float.NegativeInfinity),
    float.NegativeInfinity, false, ActorAction.Hit, float.NaN,
    restedPhysiology.Snapshot, float.PositiveInfinity, float.NaN, float.NaN);
float[] malformedValues =
{
    malformedOutput.LeftHipDrive, malformedOutput.RightHipDrive,
    malformedOutput.LeftKneeFlexion, malformedOutput.RightKneeFlexion,
    malformedOutput.LeftAnkleStiffness, malformedOutput.RightAnkleStiffness,
    malformedOutput.AxialBrace, malformedOutput.VestibularCounterRoll,
    malformedOutput.NeckStabilization, malformedOutput.LeftShoulderStabilization,
    malformedOutput.RightShoulderStabilization, malformedOutput.ProtectiveGuardLeft,
    malformedOutput.ProtectiveGuardRight, malformedOutput.GripActivation,
    malformedOutput.CoContraction, malformedOutput.SlowMotorUnitRecruitment,
    malformedOutput.FastMotorUnitRecruitment, malformedOutput.MotorForceCapacity,
    malformedOutput.TremorAmplitude, malformedOutput.TremorOscillation,
    malformedOutput.RespiratoryCoupling,
    malformedOutput.EyeCounterYawDegrees,
    malformedOutput.EyeCounterPitchDegrees,
    malformedOutput.HeadCounterYawDegrees,
    malformedOutput.HeadCounterPitchDegrees,
    malformedOutput.LandingAbsorption,
    malformedOutput.SlipRisk,
    malformedOutput.AnticipatoryLeanPitchDegrees,
    malformedOutput.AnticipatoryLeanRollDegrees,
    malformedOutput.AimStability,
    malformedOutput.SupportHandGrip,
    malformedOutput.ReloadDexterity,
    malformedOutput.WeaponRecoilPitchDegrees,
    malformedOutput.WeaponRecoilYawDegrees
};
foreach (float value in malformedValues)
    Require(!float.IsNaN(value) && !float.IsInfinity(value),
        "Malformed inputs must never produce non-finite motor outputs");

var leftHalfCycle = new ActorNeuroMotorSystem();
var rightHalfCycle = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput leftPhase = default;
ActorNeuroMotorOutput rightPhase = default;
for (int i = 0; i < 12; i++)
{
    float time = i / 60f;
    leftPhase = leftHalfCycle.Step(1f / 60f, MathF.PI * 0.5f, 3f,
        Vector3.zero, Vector3.zero, 0f, true, ActorAction.Run,
        0f, restedPhysiology.Snapshot, 0f, time, 0f);
    rightPhase = rightHalfCycle.Step(1f / 60f, MathF.PI * 1.5f, 3f,
        Vector3.zero, Vector3.zero, 0f, true, ActorAction.Run,
        0f, restedPhysiology.Snapshot, 0f, time, 0f);
}
Require(leftPhase.LeftHipDrive > leftPhase.RightHipDrive,
    "Left half-cycle must recruit the left hip more strongly");
Require(rightPhase.RightHipDrive > rightPhase.LeftHipDrive,
    "Right half-cycle must recruit the right hip more strongly");


var idleActionController = new ActorNeuroMotorSystem();
var jumpActionController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput idleActionOutput = idleActionController.Step(
    1f / 60f, 0f, 0.2f, Vector3.zero, Vector3.zero, 0f,
    true, ActorAction.Idle, 0f, restedPhysiology.Snapshot, 0f, 0f, 0f);
ActorNeuroMotorOutput jumpActionOutput = jumpActionController.Step(
    1f / 60f, 0f, 0.2f, Vector3.zero, Vector3.zero, 0f,
    true, ActorAction.Jump, 0f, restedPhysiology.Snapshot, 0f, 0f, 0f);
Require(jumpActionOutput.FastMotorUnitRecruitment > idleActionOutput.FastMotorUnitRecruitment,
    "Jump must recruit additional fast motor units");

var idleCarryController = new ActorNeuroMotorSystem();
var carryController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput idleCarryOutput = default;
ActorNeuroMotorOutput carryOutput = default;
for (int i = 0; i < 20; i++)
{
    float time = i / 60f;
    idleCarryOutput = idleCarryController.Step(1f / 60f, 0f, 0f,
        Vector3.zero, Vector3.zero, 0f, true, ActorAction.Idle,
        0f, restedPhysiology.Snapshot, 0f, time, 0f);
    carryOutput = carryController.Step(1f / 60f, 0f, 0f,
        Vector3.zero, Vector3.zero, 0f, true, ActorAction.Carry,
        0f, restedPhysiology.Snapshot, 0f, time, 0f);
}
Require(carryOutput.GripActivation > idleCarryOutput.GripActivation,
    "Carry must recruit grip flexors");
Require(carryOutput.AxialBrace > idleCarryOutput.AxialBrace,
    "Carry must raise axial bracing");

var walkLandingController = new ActorNeuroMotorSystem();
var landingController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput walkOutput = default;
ActorNeuroMotorOutput landOutput = default;
for (int i = 0; i < 20; i++)
{
    float time = i / 60f;
    walkOutput = walkLandingController.Step(1f / 60f, 0f, 1.2f,
        Vector3.zero, Vector3.zero, -2f, true, ActorAction.Walk,
        0f, restedPhysiology.Snapshot, 0f, time, 0f);
    landOutput = landingController.Step(1f / 60f, 0f, 1.2f,
        Vector3.zero, Vector3.zero, -2f, true, ActorAction.Land,
        0f, restedPhysiology.Snapshot, 0f, time, 0f);
}
Require(landOutput.CoContraction > walkOutput.CoContraction,
    "Landing must trigger protective co-contraction");
Require(landOutput.LeftAnkleStiffness > walkOutput.LeftAnkleStiffness,
    "Landing must stiffen ankle support");

var idlePrecisionController = new ActorNeuroMotorSystem();
var inspectController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput idlePrecisionOutput = idlePrecisionController.Step(
    1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero, 0f,
    true, ActorAction.Idle, 0f, restedPhysiology.Snapshot, 0f, 0.7f, 0f);
ActorNeuroMotorOutput inspectOutput = inspectController.Step(
    1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero, 0f,
    true, ActorAction.Inspect, 0f, restedPhysiology.Snapshot, 0f, 0.7f, 0f);
Require(MathF.Abs(inspectOutput.RespiratoryCoupling) <
    MathF.Abs(idlePrecisionOutput.RespiratoryCoupling),
    "Precision inspection must reduce breathing-induced pose displacement");
Require(inspectOutput.NeckStabilization > idlePrecisionOutput.NeckStabilization,
    "Precision inspection must recruit neck stabilization");


var gazeController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput gazeOutput = default;
for (int i = 0; i < 30; i++)
    gazeOutput = gazeController.Step(
        1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero,
        new Vector3(15f, 120f, 0f), 0f, true, ActorAction.Alert,
        0f, restedPhysiology.Snapshot, 0f, i / 60f, 0f, 1f);
Require(gazeOutput.EyeCounterYawDegrees < -6f,
    "Vestibulo-ocular yaw must oppose actor turn");
Require(gazeOutput.EyeCounterPitchDegrees < -0.5f,
    "Vestibulo-ocular pitch must oppose actor pitch");
Require(gazeOutput.HeadCounterYawDegrees < 0f,
    "Head stabilization must oppose actor yaw");

var predictiveLandingController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput fallingOutput = default;
for (int i = 0; i < 24; i++)
    fallingOutput = predictiveLandingController.Step(
        1f / 60f, 0f, 2f, Vector3.zero, Vector3.zero,
        Vector3.zero, -5.2f, false, ActorAction.Fall, 0f,
        restedPhysiology.Snapshot, 0.2f, i / 60f, 0f, 0.4f);
Require(fallingOutput.LandingAbsorption > 0.55f,
    "Descending actors must pre-activate landing absorption");
Require(fallingOutput.LeftKneeFlexion > 0.15f,
    "Predicted landing must increase knee flexion");
Require(fallingOutput.CoContraction > 0.1f,
    "Predicted landing must brace antagonist muscles");

var dryFootPhysiology = new ActorPhysiologyModel();
var wetFootPhysiology = new ActorPhysiologyModel();
dryFootPhysiology.Step(0.0167f, 0.4f, 0f, 0f, 18f, 0f, 0f);
wetFootPhysiology.Step(0.0167f, 0.4f, 0f, 0f, 18f, 1f, 0f);
var dryFootController = new ActorNeuroMotorSystem();
var wetFootController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput dryFoot = default;
ActorNeuroMotorOutput wetFoot = default;
for (int i = 0; i < 30; i++)
{
    float time = i / 60f;
    dryFoot = dryFootController.Step(1f / 60f, 0.7f, 3f,
        new Vector3(2f, 0f, 0f), new Vector3(8f, 0f, 0f),
        Vector3.zero, 0f, true, ActorAction.Run, 0f,
        dryFootPhysiology.Snapshot, 0f, time, 0f, 0f);
    wetFoot = wetFootController.Step(1f / 60f, 0.7f, 3f,
        new Vector3(2f, 0f, 0f), new Vector3(8f, 0f, 0f),
        Vector3.zero, 0f, true, ActorAction.Run, 0f,
        wetFootPhysiology.Snapshot, 0f, time, 0f, 0f);
}
Require(wetFoot.SlipRisk > dryFoot.SlipRisk + 0.2f,
    "Wet lateral movement must raise slip risk");
Require(wetFoot.CoContraction > dryFoot.CoContraction,
    "Slip risk must recruit protective co-contraction");
Require(wetFoot.LeftAnkleStiffness > dryFoot.LeftAnkleStiffness,
    "Slip risk must recruit ankle stabilization");

var leanController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput leanOutput = leanController.Step(
    1f / 60f, 0f, 1f, new Vector3(0.3f, 0f, 0f),
    new Vector3(6f, 0f, 0f), Vector3.zero, 0f,
    true, ActorAction.Run, 0f, restedPhysiology.Snapshot,
    0f, 0f, 0f, 0f);
Require(leanOutput.AnticipatoryLeanRollDegrees < 0f,
    "Trunk roll must oppose lateral acceleration");

var aimController = new ActorNeuroMotorSystem();
var idleAimController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput aimOutput = default;
ActorNeuroMotorOutput idleAimOutput = default;
for (int i = 0; i < 24; i++)
{
    float time = i / 60f;
    aimOutput = aimController.Step(1f / 60f, 0f, 0f,
        Vector3.zero, Vector3.zero, Vector3.zero, 0f, true,
        ActorAction.Aim, 0f, restedPhysiology.Snapshot, 0f, time, 0f, 1f);
    idleAimOutput = idleAimController.Step(1f / 60f, 0f, 0f,
        Vector3.zero, Vector3.zero, Vector3.zero, 0f, true,
        ActorAction.Idle, 0f, restedPhysiology.Snapshot, 0f, time, 0f, 1f);
}
Require(aimOutput.AimStability > idleAimOutput.AimStability + 0.2f,
    "Aim must raise motor stabilization");
Require(aimOutput.SupportHandGrip > idleAimOutput.SupportHandGrip + 0.2f,
    "Aim must recruit the support-hand grip");
Require(MathF.Abs(aimOutput.RespiratoryCoupling) < MathF.Abs(idleAimOutput.RespiratoryCoupling),
    "Aim must reduce breathing-induced sightline movement");

var injuredReloadPhysiology = new ActorPhysiologyModel();
injuredReloadPhysiology.AddLocalizedInjury(ActorInjuryRegion.RightArm, 0.8f);
for (int i = 0; i < 600; i++)
    injuredReloadPhysiology.Step(0.1f, 1f, 0f, 0.2f, 18f, 0f, 0f);
var restedReloadController = new ActorNeuroMotorSystem();
var injuredReloadController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput restedReload = default;
ActorNeuroMotorOutput injuredReload = default;
for (int i = 0; i < 24; i++)
{
    float time = i / 60f;
    restedReload = restedReloadController.Step(1f / 60f, 0f, 0f,
        Vector3.zero, Vector3.zero, Vector3.zero, 0f, true,
        ActorAction.Reload, 0f, restedPhysiology.Snapshot, 0f, time, 0f, 0f);
    injuredReload = injuredReloadController.Step(1f / 60f, 0f, 0f,
        Vector3.zero, Vector3.zero, Vector3.zero, 0f, true,
        ActorAction.Reload, 0f, injuredReloadPhysiology.Snapshot, 0f, time, 0f, 0f);
}
Require(restedReload.ReloadDexterity > injuredReload.ReloadDexterity,
    "Arm injury and fatigue must reduce reload manual dexterity");
Require(restedReload.SupportHandGrip > 0.1f,
    "Reload must recruit the support-hand grip");

var firingController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput firingOutput = default;
for (int i = 0; i < 8; i++)
    firingOutput = firingController.Step(1f / 60f, 0f, 0f,
        Vector3.zero, Vector3.zero, Vector3.zero, 0f, true,
        ActorAction.Fire, 0f, restedPhysiology.Snapshot, 0f,
        i / 60f, 0.31f, 1f);
Require(firingOutput.WeaponRecoilPitchDegrees < -1.5f,
    "Firing must produce a quick neuromuscular recoil pulse");
ActorNeuroMotorOutput recoveredFire = default;
for (int i = 0; i < 90; i++)
    recoveredFire = firingController.Step(1f / 60f, 0f, 0f,
        Vector3.zero, Vector3.zero, Vector3.zero, 0f, true,
        ActorAction.Idle, 0f, restedPhysiology.Snapshot, 0f,
        1f + i / 60f, 0.31f, 1f);
Near(recoveredFire.WeaponRecoilPitchDegrees, 0f,
    "Weapon recoil must return to baseline", 0.1f);


Near(WeaponAccuracyTuning.ApplyAimStability(3f, 1f, true), 2.34f,
    "Full neuromotor aim stability spread");
Near(WeaponAccuracyTuning.ApplyAimStability(3f, 0f, true), 3.36f,
    "Unstable aim spread");
Near(WeaponAccuracyTuning.ApplyAimStability(3f, 0.5f, true), 2.85f,
    "Midpoint aim spread");
Near(WeaponAccuracyTuning.ApplyAimStability(3f, 1f, false), 3f,
    "Hip-fire spread stays independent of aim stabilisation");
Near(WeaponAccuracyTuning.ApplyAimStability(3f, float.NaN, true), 3.36f,
    "Invalid aim-stability input falls back to unstable hold");
Near(WeaponAccuracyTuning.ApplyAimStability(float.NaN, 1f, true), 0f,
    "Non-finite base spread fails closed");
Require(
    WeaponAccuracyTuning.ApplyAimStability(4f, 0.2f, true) >
    WeaponAccuracyTuning.ApplyAimStability(4f, 0.5f, true),
    "Aim spread must decrease monotonically as neuromotor stability improves");
Require(
    WeaponAccuracyTuning.ApplyAimStability(4f, 0.5f, true) >
    WeaponAccuracyTuning.ApplyAimStability(4f, 0.8f, true),
    "Aim spread must continue decreasing with improved stability");


var steadyAimController = new ActorNeuroMotorSystem();
var movementAimController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput steadyAimOutput = default;
ActorNeuroMotorOutput movementAimOutput = default;
for (int i = 0; i < 30; i++)
{
    float time = i / 60f;
    steadyAimOutput = steadyAimController.Step(
        1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero,
        Vector3.zero, 0f, true, ActorAction.Aim, 0f,
        restedPhysiology.Snapshot, 0f, time, 0f, 1f);
    movementAimOutput = movementAimController.Step(
        1f / 60f, 0f, 4.8f,
        new Vector3(2.4f, 0f, 0f), new Vector3(2f, 0f, 0f),
        Vector3.zero, -1.4f, false, ActorAction.Aim, 0f,
        restedPhysiology.Snapshot, 0f, time, 0f, 1f);
}
Require(steadyAimOutput.AimStability > movementAimOutput.AimStability + 0.12f,
    "Aim stability must degrade under high speed, lateral movement and airborne motion");

var firingStabilityController = new ActorNeuroMotorSystem();
ActorNeuroMotorOutput stableBeforeShot = default;
for (int i = 0; i < 60; i++)
    stableBeforeShot = firingStabilityController.Step(
        1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero,
        Vector3.zero, 0f, true, ActorAction.Aim, 0f,
        restedPhysiology.Snapshot, 0f, i / 60f, 0f, 1f);
ActorNeuroMotorOutput stabilityDuringFire = firingStabilityController.Step(
    1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero,
    Vector3.zero, 0f, true, ActorAction.Fire, 0f,
    restedPhysiology.Snapshot, 0f, 1f, 0f, 1f);
Require(stabilityDuringFire.AimStability < stableBeforeShot.AimStability,
    "Firing must disturb previously stable aim");
Require(stabilityDuringFire.WeaponRecoilPitchDegrees < -1f,
    "Firing must produce a recoil impulse");
ActorNeuroMotorOutput restoredStability = default;
for (int i = 0; i < 90; i++)
    restoredStability = firingStabilityController.Step(
        1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero,
        Vector3.zero, 0f, true, ActorAction.Aim, 0f,
        restedPhysiology.Snapshot, 0f, 1.02f + i / 60f, 0f, 1f);
Require(restoredStability.AimStability > stableBeforeShot.AimStability - 0.03f,
    "Aim control must recover after the recoil transient");

var allocationController = new ActorNeuroMotorSystem();
for (int i = 0; i < 1000; i++)
    allocationController.Step(1f / 60f, i * 0.05f, 3f, Vector3.zero,
        Vector3.right, 0f, true, ActorAction.Run, 0.2f,
        restedPhysiology.Snapshot, 0.2f, i / 60f, 0.1f);
long allocationsBefore = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 5000; i++)
    allocationController.Step(1f / 60f, i * 0.05f, 3f, Vector3.zero,
        Vector3.right, 0f, true, ActorAction.Run, 0.2f,
        restedPhysiology.Snapshot, 0.2f, i / 60f, 0.1f);
long allocationsAfter = GC.GetAllocatedBytesForCurrentThread();
Require(allocationsAfter == allocationsBefore,
    $"Neuromotor Step allocated {allocationsAfter - allocationsBefore} bytes over 5000 frames");


var mmWeights = new MotionMatchingWeights(
    pose: 1f, velocity: 0.5f, trajectory: 2f, contact: 8f, continuity: 0.25f);
var mmCandidates = new[]
{
    new MotionMatchingCandidate(0, 1.00f, 2.00f, 1, MotionContactMask.LeftFoot),
    new MotionMatchingCandidate(1, 0.50f, 2.00f, 1, MotionContactMask.LeftFoot),
    new MotionMatchingCandidate(2, 0.60f, 2.00f, 1, MotionContactMask.RightFoot)
};
float[] mmQueryPose = { 0f, 0f };
float[] mmQueryVelocity = { 1f, 0f };
float[] mmQueryTrajectory = { 0.5f, 0.5f };
float[] mmPoseFeatures =
{
    0.4f, 0.4f,
    0f, 0f,
    0f, 0f
};
float[] mmVelocityFeatures =
{
    1f, 0f,
    1f, 0f,
    1f, 0f
};
float[] mmTrajectoryFeatures =
{
    0.5f, 0.5f,
    0.5f, 0.5f,
    0.5f, 0.5f
};
Require(MotionMatchingSearchCore.TryFindBestMatch(
    mmQueryPose, mmQueryVelocity, mmQueryTrajectory, MotionContactMask.LeftFoot,
    mmPoseFeatures, mmVelocityFeatures, mmTrajectoryFeatures, mmCandidates,
    2, 2, 2, 1, -1, 0f, 0.08f, mmWeights, out MotionMatchingMatch mmMatch),
    "Motion matching must return a valid sample");
Require(mmMatch.SampleIndex == 1 && mmMatch.ClipIndex == 1,
    "Pose, trajectory and contact cost must select the matching locomotion sample");
Require(mmMatch.Contacts == MotionContactMask.LeftFoot,
    "Motion matching result must preserve the matched contact phase");
Require(!MotionMatchingSearchCore.TryFindBestMatch(
    mmQueryPose, mmQueryVelocity, mmQueryTrajectory, MotionContactMask.LeftFoot,
    mmPoseFeatures, mmVelocityFeatures, mmTrajectoryFeatures, mmCandidates,
    3, 2, 2, 1, -1, 0f, 0.08f, mmWeights, out _),
    "Motion matching must fail closed on mismatched feature dimensions");

var continuityCandidates = new[]
{
    new MotionMatchingCandidate(4, 1.02f, 2.00f, 7, MotionContactMask.LeftFoot),
    new MotionMatchingCandidate(5, 0.42f, 2.00f, 7, MotionContactMask.LeftFoot)
};
float[] continuityFeatures = { 0f, 0f, 0f, 0f };
Require(MotionMatchingSearchCore.TryFindBestMatch(
    mmQueryPose, mmQueryVelocity, mmQueryTrajectory, MotionContactMask.LeftFoot,
    continuityFeatures, new float[] { 1f, 0f, 1f, 0f },
    new float[] { 0.5f, 0.5f, 0.5f, 0.5f },
    continuityCandidates, 2, 2, 2, 7, 4, 1.00f, 0.08f,
    mmWeights, out MotionMatchingMatch continuityMatch),
    "Motion matching must find a non-adjacent same-action sample");
Require(continuityMatch.SampleIndex == 1,
    "Minimum same-clip temporal separation must reject near-identical self matches");

const int coarseSampleCount = 512;
const int coarsePoseDimension = 24;
const int coarseVelocityDimension = 24;
const int coarseTrajectoryDimension = 9;
const int expectedCoarseMatchIndex = 417;
var coarseCandidates = new MotionMatchingCandidate[coarseSampleCount];
var coarsePoseFeatures = new float[coarseSampleCount * coarsePoseDimension];
var coarseVelocityFeatures = new float[coarseSampleCount * coarseVelocityDimension];
var coarseTrajectoryFeatures = new float[coarseSampleCount * coarseTrajectoryDimension];
for (int sample = 0; sample < coarseSampleCount; sample++)
{
    coarseCandidates[sample] = new MotionMatchingCandidate(
        sample / 60, (sample % 60) / 30f, 2f, 1, MotionContactMask.LeftFoot);
    float feature = sample == expectedCoarseMatchIndex
        ? 0f : 0.25f + sample * 0.0001f;
    for (int featureIndex = 0; featureIndex < coarsePoseDimension; featureIndex++)
        coarsePoseFeatures[sample * coarsePoseDimension + featureIndex] = feature;
    for (int featureIndex = 0; featureIndex < coarseVelocityDimension; featureIndex++)
        coarseVelocityFeatures[sample * coarseVelocityDimension + featureIndex] = feature;
    for (int featureIndex = 0; featureIndex < coarseTrajectoryDimension; featureIndex++)
        coarseTrajectoryFeatures[sample * coarseTrajectoryDimension + featureIndex] = feature;
}

float[] coarseQueryPose = new float[coarsePoseDimension];
float[] coarseQueryVelocity = new float[coarseVelocityDimension];
float[] coarseQueryTrajectory = new float[coarseTrajectoryDimension];
var coarseWeights = new MotionMatchingWeights(
    pose: 1f, velocity: 0.5f, trajectory: 2f, contact: 8f, continuity: 0.25f);
var coarseShortlistIndices = new int[64];
var coarseShortlistCosts = new float[64];
Require(MotionMatchingSearchCore.TryFindBestMatch(
    coarseQueryPose, coarseQueryVelocity, coarseQueryTrajectory,
    MotionContactMask.LeftFoot, coarsePoseFeatures, coarseVelocityFeatures,
    coarseTrajectoryFeatures, coarseCandidates,
    coarsePoseDimension, coarseVelocityDimension, coarseTrajectoryDimension,
    1, -1, 0f, 0.08f, coarseWeights, out MotionMatchingMatch exhaustiveMotionMatch),
    "Exhaustive motion matching must find the globally exact reference sample");
Require(MotionMatchingSearchCore.TryFindBestMatchCoarse(
    coarseQueryPose, coarseQueryVelocity, coarseQueryTrajectory,
    MotionContactMask.LeftFoot, coarsePoseFeatures, coarseVelocityFeatures,
    coarseTrajectoryFeatures, coarseCandidates,
    coarsePoseDimension, coarseVelocityDimension, coarseTrajectoryDimension,
    1, -1, 0f, 0.08f, coarseWeights,
    coarseShortlistIndices, coarseShortlistCosts,
    out MotionMatchingMatch coarseMotionMatch),
    "Coarse-to-fine mobile motion matching must return a valid sample");
Require(exhaustiveMotionMatch.SampleIndex == expectedCoarseMatchIndex &&
    coarseMotionMatch.SampleIndex == exhaustiveMotionMatch.SampleIndex,
    "The 64-entry sparse shortlist must preserve the exact best match in a 512-sample reference set");
Require(!MotionMatchingSearchCore.TryFindBestMatchCoarse(
    coarseQueryPose, coarseQueryVelocity, coarseQueryTrajectory,
    MotionContactMask.LeftFoot, coarsePoseFeatures, coarseVelocityFeatures,
    coarseTrajectoryFeatures, coarseCandidates,
    coarsePoseDimension, coarseVelocityDimension, coarseTrajectoryDimension,
    1, -1, 0f, 0.08f, coarseWeights,
    Span<int>.Empty, Span<float>.Empty, out _),
    "Coarse search must fail closed when scratch capacity is absent");

// Adversarial case: the globally best sample is deliberately outside the
// 64-entry sparse shortlist. Its even-indexed sparse features are slightly worse,
// but its complete 24D pose error is smaller because all omitted odd channels are 0.
const int adversarialCount = 130;
const int adversarialDimension = 24;
var adversarialCandidates = new MotionMatchingCandidate[adversarialCount];
var adversarialPoseFeatures = new float[adversarialCount * adversarialDimension];
for (int sample = 0; sample < adversarialCount; sample++)
{
    adversarialCandidates[sample] = new MotionMatchingCandidate(
        sample, 0.5f, 2f, 9, MotionContactMask.LeftFoot);

    if (sample < 64)
    {
        for (int feature = 0; feature < adversarialDimension; feature++)
            adversarialPoseFeatures[sample * adversarialDimension + feature] =
                (feature & 1) == 0 ? 0f : 0.1f;
    }
    else if (sample == 64)
    {
        for (int feature = 0; feature < adversarialDimension; feature++)
            adversarialPoseFeatures[sample * adversarialDimension + feature] =
                (feature & 1) == 0 ? 0.05f : 0f;
    }
    else
    {
        for (int feature = 0; feature < adversarialDimension; feature++)
            adversarialPoseFeatures[sample * adversarialDimension + feature] = 0.2f;
    }
}
float[] adversarialQuery = new float[adversarialDimension];
float[] emptyFeatures = Array.Empty<float>();
var adversarialWeights = new MotionMatchingWeights(1f, 0f, 0f, 0f, 0f);
var adversarialShortlistIndices = new int[64];
var adversarialShortlistCosts = new float[64];
Require(MotionMatchingSearchCore.TryFindBestMatch(
    adversarialQuery, emptyFeatures, emptyFeatures,
    MotionContactMask.LeftFoot,
    adversarialPoseFeatures, emptyFeatures, emptyFeatures,
    adversarialCandidates, adversarialDimension, 0, 0,
    9, -1, 0f, 0f, adversarialWeights,
    out MotionMatchingMatch adversarialExhaustive),
    "Adversarial exhaustive Motion Matching reference must produce a winner");
Require(adversarialExhaustive.SampleIndex == 64,
    "Adversarial reference setup must place the exact winner outside the sparse shortlist");
Require(MotionMatchingSearchCore.TryFindBestMatchCoarse(
    adversarialQuery, emptyFeatures, emptyFeatures,
    MotionContactMask.LeftFoot,
    adversarialPoseFeatures, emptyFeatures, emptyFeatures,
    adversarialCandidates, adversarialDimension, 0, 0,
    9, -1, 0f, 0f, adversarialWeights,
    adversarialShortlistIndices, adversarialShortlistCosts,
    out MotionMatchingMatch adversarialCoarse),
    "Branch-and-bound coarse search must recover the adversarial global winner");
Require(adversarialCoarse.SampleIndex == adversarialExhaustive.SampleIndex,
    "Sparse shortlist must not discard a globally better candidate with an unsampled-channel advantage");

// Warm the same caller-owned feature buffers, then verify the runtime query
// path itself performs no managed allocations once its scratch arrays exist.
for (int warmup = 0; warmup < 16; warmup++)
{
    Require(MotionMatchingSearchCore.TryFindBestMatchCoarse(
        coarseQueryPose, coarseQueryVelocity, coarseQueryTrajectory,
        MotionContactMask.LeftFoot, coarsePoseFeatures, coarseVelocityFeatures,
        coarseTrajectoryFeatures, coarseCandidates,
        coarsePoseDimension, coarseVelocityDimension, coarseTrajectoryDimension,
        1, -1, 0f, 0.08f, coarseWeights,
        coarseShortlistIndices, coarseShortlistCosts, out _),
        "Motion Matching allocation warmup search must return a valid result");
}

long motionMatchingAllocationStart = GC.GetAllocatedBytesForCurrentThread();
for (int query = 0; query < 1000; query++)
{
    Require(MotionMatchingSearchCore.TryFindBestMatchCoarse(
        coarseQueryPose, coarseQueryVelocity, coarseQueryTrajectory,
        MotionContactMask.LeftFoot, coarsePoseFeatures, coarseVelocityFeatures,
        coarseTrajectoryFeatures, coarseCandidates,
        coarsePoseDimension, coarseVelocityDimension, coarseTrajectoryDimension,
        1, -1, 0f, 0.08f, coarseWeights,
        coarseShortlistIndices, coarseShortlistCosts, out _),
        "Motion Matching allocation profile query must return a valid result");
}
long motionMatchingAllocatedBytes =
    GC.GetAllocatedBytesForCurrentThread() - motionMatchingAllocationStart;
Require(motionMatchingAllocatedBytes == 0L,
    "Motion Matching coarse runtime query must allocate 0 managed bytes after initialization; got " +
    motionMatchingAllocatedBytes);

var inertialOffset0 = 0f;
var inertialVelocity0 = 0f;
MotionMatchingInertialization.EvaluateCriticalDampedOffset(
    0.35f, -0.8f, 0f, 0.18f, out inertialOffset0, out inertialVelocity0);
Near(inertialOffset0, 0.35f, "Inertialization must preserve the initial pose offset");
Near(inertialVelocity0, -0.8f, "Inertialization must preserve the initial pose velocity");
MotionMatchingInertialization.EvaluateCriticalDampedOffset(
    0.35f, -0.8f, 0.18f, 0.18f, out float inertialOffsetAtSettle, out float inertialVelocityAtSettle);
Require(MathF.Abs(inertialOffsetAtSettle) < 0.011f,
    "Critical damping must reduce pose offset to approximately one percent at settle time");
Require(float.IsFinite(inertialOffsetAtSettle) && float.IsFinite(inertialVelocityAtSettle),
    "Inertialization must remain finite at the settling boundary");
MotionMatchingInertialization.EvaluateCriticalDampedOffset(
    float.NaN, 0f, 0.1f, 0.18f, out float invalidInertialOffset, out float invalidInertialVelocity);
Near(invalidInertialOffset, 0f, "Non-finite inertialization input must fail closed");
Near(invalidInertialVelocity, 0f, "Non-finite inertialization velocity must fail closed");

Console.WriteLine("Ajax animation tuning: 17 deterministic contracts passed.");
Console.WriteLine("Ajax neuro-musculoskeletal controller: 20 behavioral contracts passed; 5000-step allocation check passed.");
Console.WriteLine("Weapon aim-accuracy transfer: 8 deterministic math contracts passed.");
Console.WriteLine("Motion matching search: 512-sample parity, adversarial exact branch-and-bound recovery, 1,000-query zero-allocation check and critically-damped inertialization validated.");

