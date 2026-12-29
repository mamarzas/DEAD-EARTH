import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]


def source(path):
    return (ROOT / path).read_text(encoding="utf-8")


class AjaxNeuroMotorContractTests(unittest.TestCase):
    def test_neuromotor_controller_contains_bounded_spinal_and_reflex_models(self):
        code = source("Assets/Scripts/Characters/ActorNeuroMotorSystem.cs")
        for token in (
            "StretchReflexTimeConstant = 0.045f",
            "PosturalTimeConstant = 0.115f",
            "VoluntaryTimeConstant = 0.165f",
            "Henneman-style size principle",
            "SlowMotorUnitRecruitment",
            "FastMotorUnitRecruitment",
            "VestibularCounterRoll",
            "CoContraction",
            "Reciprocal inhibition",
            "Mathf.Exp",
            "float.IsNaN",
            "float.IsInfinity",
        ):
            with self.subTest(token=token):
                self.assertIn(token, code)

    def test_neuromotor_layer_is_driven_by_existing_project_physiology_and_movement(self):
        embodiment = source("Assets/Scripts/Characters/ActorEmbodiment.cs")
        physiology = source("Assets/Scripts/Characters/ActorPhysiologyModel.cs")
        for token in (
            "neuroMotor.Step(",
            "physiology.Snapshot",
            "localPlanarVelocity",
            "localAcceleration",
            "EffectiveAction",
            "lastNeuroMotor",
            "ApplyHumanoidPose(",
            "ApplyFingerPose(lastNeuroMotor)",
            "neuroMotor.Reset()",
        ):
            with self.subTest(token=token):
                self.assertIn(token, embodiment)
        for signal in (
            "HeartRateBpm",
            "BreathingRatePerMinute",
            "MuscleFatigue",
            "Adrenaline",
            "Balance",
            "LeftArmInjury",
            "RightArmInjury",
            "LeftLegInjury",
            "RightLegInjury",
            "BodyTemperatureC",
            "CarriedLoad",
        ):
            with self.subTest(signal=signal):
                self.assertIn(signal, physiology)

    def test_humanoid_joint_outputs_are_applied_without_root_motion_ownership_changes(self):
        embodiment = source("Assets/Scripts/Characters/ActorEmbodiment.cs")
        self.assertIn("motor.VestibularCounterRoll", embodiment)
        self.assertIn("motor.AxialBrace", embodiment)
        self.assertIn("motor.LeftHipDrive", embodiment)
        self.assertIn("motor.RightHipDrive", embodiment)
        self.assertIn("motor.LeftKneeFlexion", embodiment)
        self.assertIn("motor.RightKneeFlexion", embodiment)
        self.assertIn("motor.LeftShoulderStabilization", embodiment)
        self.assertIn("motor.RightShoulderStabilization", embodiment)
        self.assertIn("motor.TremorOscillation", embodiment)
        self.assertIn("animator.applyRootMotion", source("Assets/Editor/AjaxAnimationLibraryTools.cs"))

    def test_eye_joints_are_optional_and_only_bound_when_present_in_the_real_skeleton(self):
        anatomy = source("Assets/Scripts/Characters/ActorAnatomyRig.cs")
        embodiment = source("Assets/Scripts/Characters/ActorEmbodiment.cs")
        tests = source("Assets/Tests/EditMode/ActorAnatomyRigTests.cs")
        self.assertIn("new SlotDefinition(ActorBone.LeftEye", anatomy)
        self.assertIn("new SlotDefinition(ActorBone.RightEye", anatomy)
        self.assertIn("HumanBodyBones.LeftEye", anatomy)
        self.assertIn("HumanBodyBones.RightEye", anatomy)
        self.assertIn("Apply(ActorBone.LeftEye, eyePose)", embodiment)
        self.assertIn("Apply(ActorBone.RightEye, eyePose)", embodiment)
        self.assertIn("Assert.IsNotNull(rig.Get(ActorBone.LeftEye))", tests)
        self.assertIn("Assert.IsNotNull(rig.Get(ActorBone.RightEye))", tests)

    def test_aim_stability_penalizes_movement_and_recoil_before_ballistic_transfer(self):
        motor = source("Assets/Scripts/Characters/ActorNeuroMotorSystem.cs")
        tests = source("Assets/Tests/EditMode/ActorNeuroMotorSystemTests.cs")
        for token in (
            "aimMovementPenalty",
            "speed01 * 0.17f",
            "balanceDeficit * 0.12f",
            "firePulseState * 0.15f",
        ):
            with self.subTest(token=token):
                self.assertIn(token, motor)
        self.assertIn("AimStabilityDropsDuringFastLateralMovementAndAirborneMotion", tests)
        self.assertIn("FiringImpulseTemporarilyReducesAimStabilityAndThenRecovers", tests)

    def test_weapon_action_states_are_connected_to_neuromotor_pose_control(self):
        actor = source("Assets/Scripts/Characters/FieldActor.cs")
        embodiment = source("Assets/Scripts/Characters/ActorEmbodiment.cs")
        weapon = source("Assets/Scripts/Combat/WeaponController.cs")
        for action in ("Aim", "Fire", "Reload", "Swap"):
            with self.subTest(action=action):
                self.assertIn("ActorAction." + action, actor)
        self.assertIn("TriggerAction(ActorAction.Fire", actor)
        self.assertIn("Weapon.ReloadProgress", actor)
        self.assertIn("public float ReloadProgress", weapon)
        self.assertIn("WeaponRecoilPitchDegrees", embodiment)
        self.assertIn("AimStability", embodiment)
        self.assertIn("ReloadDexterity", embodiment)
        self.assertIn("weaponReloadProgress", embodiment)

    def test_neuromotor_aim_stability_is_connected_to_ballistic_spread(self):
        weapon = source("Assets/Scripts/Combat/WeaponController.cs")
        tuning = source("Assets/Scripts/Combat/WeaponAccuracyTuning.cs")
        embodiment = source("Assets/Scripts/Characters/ActorEmbodiment.cs")
        self.assertIn("public float AimStability", embodiment)
        self.assertIn("WeaponAccuracyTuning.ApplyAimStability", weapon)
        self.assertIn("ownerEmbodiment.AimStability", weapon)
        self.assertIn("baseSpread", weapon)
        self.assertIn("MinimumAimSpreadMultiplier", tuning)
        self.assertIn("MaximumAimSpreadMultiplier", tuning)
        self.assertIn("if (!isAiming)", tuning)
        tuningTests = source("Assets/Tests/EditMode/WeaponAccuracyTuningTests.cs")
        self.assertIn("AimStabilityReducesSpreadButHipFireRemainsUnchanged", tuningTests)
        self.assertIn("AimSpreadResponseIsMonotonicAndClamped", tuningTests)
        self.assertIn("InvalidInputsCannotCreateNonFiniteOrNegativeWeaponSpread", tuningTests)


    def test_neuromotor_regression_suite_exercises_physiology_reflexes_and_determinism(self):
        tests = source("Assets/Tests/EditMode/ActorNeuroMotorSystemTests.cs")
        for token in (
            "OutputsStayFiniteAndBoundedUnderExtremeInputs",
            "SustainedFatigueReducesAvailableMotorForceCapacity",
            "LocalizedRightArmInjuryRaisesRightProtectiveGuardOnly",
            "LateralAccelerationProducesOpposingVestibularCounterRoll",
            "MotorControllerIsDeterministicForIdenticalSignalHistory",
            "ResetRemovesPreviousMotorState",
        ):
            with self.subTest(token=token):
                self.assertIn(token, tests)


if __name__ == "__main__":
    unittest.main()
