using NUnit.Framework;
using UnityEngine;
using DeadEarth.Characters;

namespace DeadEarth.Tests
{
    public sealed class ActorNeuroMotorSystemTests
    {
        private static ActorPhysiologySnapshot RestingPhysiology()
        {
            return new ActorPhysiologyModel().Snapshot;
        }

        [Test]
        public void OutputsStayFiniteAndBoundedUnderExtremeInputs()
        {
            var model = new ActorPhysiologyModel();
            model.AddStressImpulse(1f);
            model.AddImpactImpulse(1f);
            var controller = new ActorNeuroMotorSystem();

            ActorNeuroMotorOutput output = controller.Step(
                4f, float.NaN, float.PositiveInfinity,
                new Vector3(float.NaN, 0f, float.PositiveInfinity),
                new Vector3(10000f, 0f, -10000f),
                float.NegativeInfinity, false, ActorAction.Hit, 100f,
                model.Snapshot, 100f, float.NaN, 0.5f);

            Assert.That(output.LeftHipDrive, Is.InRange(0f, 1f));
            Assert.That(output.RightHipDrive, Is.InRange(0f, 1f));
            Assert.That(output.LeftKneeFlexion, Is.InRange(0f, 1f));
            Assert.That(output.RightKneeFlexion, Is.InRange(0f, 1f));
            Assert.That(output.LeftAnkleStiffness, Is.InRange(0f, 1f));
            Assert.That(output.RightAnkleStiffness, Is.InRange(0f, 1f));
            Assert.That(output.AxialBrace, Is.InRange(0f, 1f));
            Assert.That(output.VestibularCounterRoll, Is.InRange(-2.4f, 2.4f));
            Assert.That(output.NeckStabilization, Is.InRange(0f, 1f));
            Assert.That(output.GripActivation, Is.InRange(0f, 1f));
            Assert.That(output.TremorAmplitude, Is.InRange(0f, 1f));
            Assert.That(output.TremorOscillation, Is.InRange(-1f, 1f));
            Assert.That(output.RespiratoryCoupling, Is.InRange(-0.12f, 0.12f));
            Assert.That(output.EyeCounterYawDegrees, Is.InRange(-8f, 8f));
            Assert.That(output.EyeCounterPitchDegrees, Is.InRange(-5f, 5f));
            Assert.That(output.HeadCounterYawDegrees, Is.InRange(-2.4f, 2.4f));
            Assert.That(output.HeadCounterPitchDegrees, Is.InRange(-1.8f, 1.8f));
            Assert.That(output.LandingAbsorption, Is.InRange(0f, 1f));
            Assert.That(output.SlipRisk, Is.InRange(0f, 1f));
            Assert.That(output.AnticipatoryLeanPitchDegrees, Is.InRange(-8f, 8f));
            Assert.That(output.AnticipatoryLeanRollDegrees, Is.InRange(-8f, 8f));
            Assert.That(output.AimStability, Is.InRange(0f, 1f));
            Assert.That(output.SupportHandGrip, Is.InRange(0f, 1f));
            Assert.That(output.ReloadDexterity, Is.InRange(0f, 1f));
            Assert.That(output.WeaponRecoilPitchDegrees, Is.InRange(-3.2f, 0f));
            Assert.That(output.WeaponRecoilYawDegrees, Is.InRange(-0.8f, 0.8f));
            Assert.That(output.MotorForceCapacity, Is.InRange(0f, 1f));
        }

        [Test]
        public void SustainedFatigueReducesAvailableMotorForceCapacity()
        {
            var fatigued = new ActorPhysiologyModel();
            for (int i = 0; i < 1200; i++)
                fatigued.Step(0.1f, 1f, 0f, 0.2f, 18f, 0f, 0f);

            var restedController = new ActorNeuroMotorSystem();
            var fatiguedController = new ActorNeuroMotorSystem();
            ActorPhysiologySnapshot restedState = RestingPhysiology();
            ActorPhysiologySnapshot fatiguedState = fatigued.Snapshot;

            ActorNeuroMotorOutput rested = restedController.Step(
                1f / 60f, 1.1f, 4.5f, Vector3.zero, Vector3.zero, 0f,
                true, ActorAction.Run, 0f, restedState, 0.1f, 1f, 0f);
            ActorNeuroMotorOutput tired = fatiguedController.Step(
                1f / 60f, 1.1f, 4.5f, Vector3.zero, Vector3.zero, 0f,
                true, ActorAction.Run, 0f, fatiguedState, 0.1f, 1f, 0f);

            Assert.Greater(fatiguedState.MuscleFatigue, restedState.MuscleFatigue);
            Assert.Less(tired.MotorForceCapacity, rested.MotorForceCapacity);
        }

        [Test]
        public void LocalizedRightArmInjuryRaisesRightProtectiveGuardOnly()
        {
            var healthy = new ActorPhysiologyModel();
            var injured = new ActorPhysiologyModel();
            injured.AddLocalizedInjury(ActorInjuryRegion.RightArm, 0.8f);

            var healthyController = new ActorNeuroMotorSystem();
            var injuredController = new ActorNeuroMotorSystem();
            ActorNeuroMotorOutput baseline = healthyController.Step(
                0.0167f, 0f, 0f, Vector3.zero, Vector3.zero, 0f,
                true, ActorAction.Idle, 0f, healthy.Snapshot, 0f, 0f, 0f);
            ActorNeuroMotorOutput guarded = injuredController.Step(
                0.0167f, 0f, 0f, Vector3.zero, Vector3.zero, 0f,
                true, ActorAction.Idle, 0f, injured.Snapshot, 0f, 0f, 0f);

            Assert.Greater(guarded.ProtectiveGuardRight, baseline.ProtectiveGuardRight);
            Assert.That(guarded.ProtectiveGuardLeft,
                Is.EqualTo(baseline.ProtectiveGuardLeft).Within(0.0001f));
        }

        [Test]
        public void LateralAccelerationProducesOpposingVestibularCounterRoll()
        {
            var controller = new ActorNeuroMotorSystem();
            ActorPhysiologySnapshot state = RestingPhysiology();
            ActorNeuroMotorOutput output = default;
            for (int i = 0; i < 12; i++)
            {
                output = controller.Step(
                    0.0167f, 0f, 1.2f, new Vector3(0.1f, 0f, 0f),
                    new Vector3(4f, 0f, 0f), 0f, true,
                    ActorAction.Walk, 0f, state, 0.1f, i * 0.0167f, 0f);
            }

            Assert.Less(output.VestibularCounterRoll, 0f);
        }

        [Test]
        public void MotorControllerIsDeterministicForIdenticalSignalHistory()
        {
            var first = new ActorNeuroMotorSystem();
            var second = new ActorNeuroMotorSystem();
            var physiology = new ActorPhysiologyModel();
            physiology.AddStressImpulse(0.4f);
            ActorNeuroMotorOutput a = default;
            ActorNeuroMotorOutput b = default;

            for (int i = 0; i < 120; i++)
            {
                float time = i / 60f;
                a = first.Step(1f / 60f, time * 3.2f, 3.4f,
                    new Vector3(0.12f, 0f, 2.8f),
                    new Vector3(0.6f, 0f, 0.25f), 0f, true,
                    ActorAction.Run, 0.15f, physiology.Snapshot, 0.25f, time, 0.4f);
                b = second.Step(1f / 60f, time * 3.2f, 3.4f,
                    new Vector3(0.12f, 0f, 2.8f),
                    new Vector3(0.6f, 0f, 0.25f), 0f, true,
                    ActorAction.Run, 0.15f, physiology.Snapshot, 0.25f, time, 0.4f);
            }

            Assert.That(a.LeftHipDrive, Is.EqualTo(b.LeftHipDrive).Within(0.000001f));
            Assert.That(a.AxialBrace, Is.EqualTo(b.AxialBrace).Within(0.000001f));
            Assert.That(a.VestibularCounterRoll,
                Is.EqualTo(b.VestibularCounterRoll).Within(0.000001f));
            Assert.That(a.TremorOscillation,
                Is.EqualTo(b.TremorOscillation).Within(0.000001f));
        }

        [Test]
        public void LocomotorHipDriveAlternatesAcrossOpposingHalfCycles()
        {
            var physiology = new ActorPhysiologyModel();
            var leftSwing = new ActorNeuroMotorSystem();
            var rightSwing = new ActorNeuroMotorSystem();
            ActorNeuroMotorOutput left = default;
            ActorNeuroMotorOutput right = default;

            for (int i = 0; i < 12; i++)
            {
                left = leftSwing.Step(1f / 60f, Mathf.PI * 0.5f, 3f,
                    Vector3.zero, Vector3.zero, 0f, true, ActorAction.Run,
                    0f, physiology.Snapshot, 0f, i / 60f, 0f);
                right = rightSwing.Step(1f / 60f, Mathf.PI * 1.5f, 3f,
                    Vector3.zero, Vector3.zero, 0f, true, ActorAction.Run,
                    0f, physiology.Snapshot, 0f, i / 60f, 0f);
            }

            Assert.Greater(left.LeftHipDrive, left.RightHipDrive);
            Assert.Greater(right.RightHipDrive, right.LeftHipDrive);
        }


        [Test]
        public void JumpActionIncreasesFastMotorUnitRecruitment()
        {
            var physiology = RestingPhysiology();
            var idleController = new ActorNeuroMotorSystem();
            var jumpController = new ActorNeuroMotorSystem();
            ActorNeuroMotorOutput idle = idleController.Step(
                1f / 60f, 0f, 0.2f, Vector3.zero, Vector3.zero, 0f,
                true, ActorAction.Idle, 0f, physiology, 0f, 0f, 0f);
            ActorNeuroMotorOutput jump = jumpController.Step(
                1f / 60f, 0f, 0.2f, Vector3.zero, Vector3.zero, 0f,
                true, ActorAction.Jump, 0f, physiology, 0f, 0f, 0f);

            Assert.Greater(jump.FastMotorUnitRecruitment, idle.FastMotorUnitRecruitment);
        }

        [Test]
        public void CarryActionRaisesGripAndAxialBracing()
        {
            var physiology = RestingPhysiology();
            var idleController = new ActorNeuroMotorSystem();
            var carryController = new ActorNeuroMotorSystem();
            ActorNeuroMotorOutput idle = default;
            ActorNeuroMotorOutput carry = default;
            for (int i = 0; i < 20; i++)
            {
                idle = idleController.Step(1f / 60f, 0f, 0f,
                    Vector3.zero, Vector3.zero, 0f, true, ActorAction.Idle,
                    0f, physiology, 0f, i / 60f, 0f);
                carry = carryController.Step(1f / 60f, 0f, 0f,
                    Vector3.zero, Vector3.zero, 0f, true, ActorAction.Carry,
                    0f, physiology, 0f, i / 60f, 0f);
            }

            Assert.Greater(carry.GripActivation, idle.GripActivation);
            Assert.Greater(carry.AxialBrace, idle.AxialBrace);
        }

        [Test]
        public void LandingActionIncreasesImpactCoContractionAndAnkleStiffness()
        {
            var physiology = RestingPhysiology();
            var walkController = new ActorNeuroMotorSystem();
            var landController = new ActorNeuroMotorSystem();
            ActorNeuroMotorOutput walk = default;
            ActorNeuroMotorOutput land = default;
            for (int i = 0; i < 20; i++)
            {
                float time = i / 60f;
                walk = walkController.Step(1f / 60f, 0f, 1.2f,
                    Vector3.zero, Vector3.zero, -2f, true, ActorAction.Walk,
                    0f, physiology, 0f, time, 0f);
                land = landController.Step(1f / 60f, 0f, 1.2f,
                    Vector3.zero, Vector3.zero, -2f, true, ActorAction.Land,
                    0f, physiology, 0f, time, 0f);
            }

            Assert.Greater(land.CoContraction, walk.CoContraction);
            Assert.Greater(land.LeftAnkleStiffness, walk.LeftAnkleStiffness);
        }

        [Test]
        public void PrecisionActionsReduceRespiratoryMotionAndStabilizeNeck()
        {
            var physiology = RestingPhysiology();
            var idleController = new ActorNeuroMotorSystem();
            var inspectController = new ActorNeuroMotorSystem();
            ActorNeuroMotorOutput idle = idleController.Step(
                1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero, 0f,
                true, ActorAction.Idle, 0f, physiology, 0f, 0.7f, 0f);
            ActorNeuroMotorOutput inspect = inspectController.Step(
                1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero, 0f,
                true, ActorAction.Inspect, 0f, physiology, 0f, 0.7f, 0f);

            Assert.Less(Mathf.Abs(inspect.RespiratoryCoupling),
                Mathf.Abs(idle.RespiratoryCoupling));
            Assert.Greater(inspect.NeckStabilization, idle.NeckStabilization);
        }

        [Test]
        public void VestibuloOcularResponseCounterRotatesAgainstActorTurn()
        {
            var controller = new ActorNeuroMotorSystem();
            ActorNeuroMotorOutput output = default;
            for (int i = 0; i < 30; i++)
            {
                output = controller.Step(
                    1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero,
                    new Vector3(15f, 120f, 0f), 0f, true, ActorAction.Alert,
                    0f, RestingPhysiology(), 0f, i / 60f, 0f, 1f);
            }

            Assert.Less(output.EyeCounterYawDegrees, -6f);
            Assert.Less(output.EyeCounterPitchDegrees, -0.5f);
            Assert.Less(output.HeadCounterYawDegrees, 0f);
        }

        [Test]
        public void PredictiveLandingAbsorptionActivatesBeforeGroundContact()
        {
            var controller = new ActorNeuroMotorSystem();
            ActorNeuroMotorOutput falling = default;
            for (int i = 0; i < 24; i++)
                falling = controller.Step(
                    1f / 60f, 0f, 2f, Vector3.zero, Vector3.zero,
                    Vector3.zero, -5.2f, false, ActorAction.Fall, 0f,
                    RestingPhysiology(), 0.2f, i / 60f, 0f, 0.4f);

            Assert.Greater(falling.LandingAbsorption, 0.55f);
            Assert.Greater(falling.LeftKneeFlexion, 0.15f);
            Assert.Greater(falling.CoContraction, 0.1f);

            ActorNeuroMotorOutput recovered = default;
            for (int i = 0; i < 90; i++)
                recovered = controller.Step(
                    1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero,
                    Vector3.zero, 0f, true, ActorAction.Idle, 0f,
                    RestingPhysiology(), 0f, 1f + i / 60f, 0f, 0.4f);
            Assert.Less(recovered.LandingAbsorption, 0.1f);
        }

        [Test]
        public void WetLateralMovementRaisesSlipRiskAndProtectiveStiffness()
        {
            var dryModel = new ActorPhysiologyModel();
            var wetModel = new ActorPhysiologyModel();
            dryModel.Step(0.0167f, 0.4f, 0f, 0f, 18f, 0f, 0f);
            wetModel.Step(0.0167f, 0.4f, 0f, 0f, 18f, 1f, 0f);

            var dryController = new ActorNeuroMotorSystem();
            var wetController = new ActorNeuroMotorSystem();
            ActorNeuroMotorOutput dry = default;
            ActorNeuroMotorOutput wet = default;
            for (int i = 0; i < 30; i++)
            {
                dry = dryController.Step(
                    1f / 60f, 0.7f, 3f, new Vector3(2f, 0f, 0f),
                    new Vector3(8f, 0f, 0f), Vector3.zero, 0f,
                    true, ActorAction.Run, 0f, dryModel.Snapshot,
                    0f, i / 60f, 0f, 0f);
                wet = wetController.Step(
                    1f / 60f, 0.7f, 3f, new Vector3(2f, 0f, 0f),
                    new Vector3(8f, 0f, 0f), Vector3.zero, 0f,
                    true, ActorAction.Run, 0f, wetModel.Snapshot,
                    0f, i / 60f, 0f, 0f);
            }

            Assert.Greater(wet.SlipRisk, dry.SlipRisk + 0.2f);
            Assert.Greater(wet.CoContraction, dry.CoContraction);
            Assert.Greater(wet.LeftAnkleStiffness, dry.LeftAnkleStiffness);
        }

        [Test]
        public void PredictiveTrunkLeanOpposesLateralAcceleration()
        {
            var controller = new ActorNeuroMotorSystem();
            ActorNeuroMotorOutput output = controller.Step(
                1f / 60f, 0f, 1f, new Vector3(0.3f, 0f, 0f),
                new Vector3(6f, 0f, 0f), Vector3.zero, 0f,
                true, ActorAction.Run, 0f, RestingPhysiology(),
                0f, 0f, 0f, 0f);

            Assert.Less(output.AnticipatoryLeanRollDegrees, 0f);
        }

        [Test]
        public void AimActionBuildsSteadyHoldAndReducesBreathingMotion()
        {
            var physiology = RestingPhysiology();
            var idleController = new ActorNeuroMotorSystem();
            var aimController = new ActorNeuroMotorSystem();
            ActorNeuroMotorOutput idle = default;
            ActorNeuroMotorOutput aim = default;
            for (int i = 0; i < 24; i++)
            {
                float time = i / 60f;
                idle = idleController.Step(1f / 60f, 0f, 0f,
                    Vector3.zero, Vector3.zero, Vector3.zero, 0f,
                    true, ActorAction.Idle, 0f, physiology, 0f, time, 0f, 1f);
                aim = aimController.Step(1f / 60f, 0f, 0f,
                    Vector3.zero, Vector3.zero, Vector3.zero, 0f,
                    true, ActorAction.Aim, 0f, physiology, 0f, time, 0f, 1f);
            }

            Assert.Greater(aim.AimStability, idle.AimStability + 0.2f);
            Assert.Greater(aim.SupportHandGrip, idle.SupportHandGrip + 0.2f);
            Assert.Less(Mathf.Abs(aim.RespiratoryCoupling),
                Mathf.Abs(idle.RespiratoryCoupling));
        }

        [Test]
        public void ReloadActionUsesInjuryAndFatigueToReduceManualDexterity()
        {
            var rested = RestingPhysiology();
            var injuredModel = new ActorPhysiologyModel();
            injuredModel.AddLocalizedInjury(ActorInjuryRegion.RightArm, 0.8f);
            for (int i = 0; i < 600; i++)
                injuredModel.Step(0.1f, 1f, 0f, 0.2f, 18f, 0f, 0f);

            var restedController = new ActorNeuroMotorSystem();
            var injuredController = new ActorNeuroMotorSystem();
            ActorNeuroMotorOutput restedReload = default;
            ActorNeuroMotorOutput injuredReload = default;
            for (int i = 0; i < 24; i++)
            {
                float time = i / 60f;
                restedReload = restedController.Step(1f / 60f, 0f, 0f,
                    Vector3.zero, Vector3.zero, Vector3.zero, 0f, true,
                    ActorAction.Reload, 0f, rested, 0f, time, 0f, 0f);
                injuredReload = injuredController.Step(1f / 60f, 0f, 0f,
                    Vector3.zero, Vector3.zero, Vector3.zero, 0f, true,
                    ActorAction.Reload, 0f, injuredModel.Snapshot, 0f, time, 0f, 0f);
            }

            Assert.Greater(restedReload.ReloadDexterity, injuredReload.ReloadDexterity);
            Assert.Greater(restedReload.SupportHandGrip, 0.1f);
        }

        [Test]
        public void FireActionProducesFastRecoilPulseThatRecovers()
        {
            var controller = new ActorNeuroMotorSystem();
            ActorNeuroMotorOutput firing = default;
            for (int i = 0; i < 8; i++)
                firing = controller.Step(1f / 60f, 0f, 0f,
                    Vector3.zero, Vector3.zero, Vector3.zero, 0f, true,
                    ActorAction.Fire, 0f, RestingPhysiology(), 0f,
                    i / 60f, 0.31f, 1f);

            Assert.Less(firing.WeaponRecoilPitchDegrees, -1.5f);
            Assert.LessOrEqual(Mathf.Abs(firing.WeaponRecoilYawDegrees), 0.8f);

            ActorNeuroMotorOutput recovered = default;
            for (int i = 0; i < 90; i++)
                recovered = controller.Step(1f / 60f, 0f, 0f,
                    Vector3.zero, Vector3.zero, Vector3.zero, 0f, true,
                    ActorAction.Idle, 0f, RestingPhysiology(), 0f,
                    1f + i / 60f, 0.31f, 1f);

            Assert.That(recovered.WeaponRecoilPitchDegrees,
                Is.EqualTo(0f).Within(0.1f));
            Assert.That(recovered.WeaponRecoilYawDegrees,
                Is.EqualTo(0f).Within(0.1f));
        }

        [Test]
        public void AimStabilityDropsDuringFastLateralMovementAndAirborneMotion()
        {
            var physiology = RestingPhysiology();
            var steadyController = new ActorNeuroMotorSystem();
            var movingController = new ActorNeuroMotorSystem();
            ActorNeuroMotorOutput steady = default;
            ActorNeuroMotorOutput moving = default;

            for (int i = 0; i < 30; i++)
            {
                float time = i / 60f;
                steady = steadyController.Step(
                    1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero,
                    Vector3.zero, 0f, true, ActorAction.Aim, 0f,
                    physiology, 0f, time, 0f, 1f);
                moving = movingController.Step(
                    1f / 60f, 0f, 4.8f,
                    new Vector3(2.4f, 0f, 0f),
                    new Vector3(2f, 0f, 0f),
                    Vector3.zero, -1.4f, false, ActorAction.Aim, 0f,
                    physiology, 0f, time, 0f, 1f);
            }

            Assert.Greater(steady.AimStability, moving.AimStability + 0.12f);
        }

        [Test]
        public void FiringImpulseTemporarilyReducesAimStabilityAndThenRecovers()
        {
            var controller = new ActorNeuroMotorSystem();
            var physiology = RestingPhysiology();
            ActorNeuroMotorOutput beforeShot = default;
            for (int i = 0; i < 60; i++)
                beforeShot = controller.Step(
                    1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero,
                    Vector3.zero, 0f, true, ActorAction.Aim, 0f,
                    physiology, 0f, i / 60f, 0f, 1f);

            ActorNeuroMotorOutput duringFire = controller.Step(
                1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero,
                Vector3.zero, 0f, true, ActorAction.Fire, 0f,
                physiology, 0f, 1f, 0f, 1f);
            Assert.Less(duringFire.AimStability, beforeShot.AimStability);
            Assert.Less(duringFire.WeaponRecoilPitchDegrees, -1f);

            ActorNeuroMotorOutput recovering = default;
            for (int i = 0; i < 90; i++)
                recovering = controller.Step(
                    1f / 60f, 0f, 0f, Vector3.zero, Vector3.zero,
                    Vector3.zero, 0f, true, ActorAction.Aim, 0f,
                    physiology, 0f, 1.02f + i / 60f, 0f, 1f);

            Assert.Greater(recovering.AimStability, beforeShot.AimStability - 0.03f);
        }

        [Test]
        public void ResetRemovesPreviousMotorState()
        {
            var controller = new ActorNeuroMotorSystem();
            ActorPhysiologySnapshot state = RestingPhysiology();
            for (int i = 0; i < 20; i++)
                controller.Step(0.0167f, 1f, 3f, Vector3.zero, Vector3.right,
                    0f, true, ActorAction.Run, 1f, state, 0.8f, i * 0.0167f, 0f);

            controller.Reset();
            ActorNeuroMotorOutput output = controller.Step(
                0.0167f, 0f, 0f, Vector3.zero, Vector3.zero, 0f,
                true, ActorAction.Idle, 0f, state, 0f, 0f, 0f);

            Assert.Less(output.AxialBrace, 0.1f);
            Assert.Less(output.GripActivation, 0.1f);
        }
    }
}
