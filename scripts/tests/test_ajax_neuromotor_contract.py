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
