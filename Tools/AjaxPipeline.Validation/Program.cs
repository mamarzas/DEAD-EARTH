using DeadEarth.Characters;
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
    malformedOutput.RespiratoryCoupling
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

Console.WriteLine("Ajax animation tuning: 17 deterministic contracts passed.");
Console.WriteLine("Ajax neuro-musculoskeletal controller: 7 behavioral contracts passed; 5000-step allocation check passed.");

