from pathlib import Path
import json
import unittest

ROOT = Path(__file__).resolve().parents[2]


def read(path):
    return (ROOT / path).read_text(encoding="utf-8")


class WeaponHandlingContractTests(unittest.TestCase):
    def test_animation_rigging_dependency_is_pinned(self):
        manifest = json.loads(read("Packages/manifest.json"))
        self.assertEqual(
            manifest["dependencies"]["com.unity.animation.rigging"], "6.7.0"
        )

    def test_runtime_two_bone_ik_uses_real_actor_bones(self):
        source = read("Assets/Scripts/Characters/WeaponHandlingRig.cs")
        self.assertIn("TwoBoneIKConstraint", source)
        self.assertIn("RigBuilder", source)
        self.assertIn("ActorBone.LeftUpperArm", source)
        self.assertIn("ActorBone.LeftLowerArm", source)
        self.assertIn("ActorBone.LeftHand", source)
        self.assertIn("ClampTwoBoneTarget", source)
        self.assertIn("elbowHint.position", source)
        self.assertIn("supportArm.data=data; supportArm.weight=0f;", source)
        self.assertIn("if (supportArm) supportArm.weight=1f;", source)

    def test_weapon_controller_runs_phase_driven_reload_and_spring_recoil(self):
        source = read("Assets/Scripts/Combat/WeaponController.cs")
        self.assertIn("CommitReloadAmmo", source)
        self.assertIn("CommitReloadShell", source)
        self.assertIn("(reloadShellsCommitted + 0.72f)", source)
        self.assertIn("SetReloadProgress(progress, reloadShellCount)", source)
        self.assertIn("reloadShellsCommitted", source)
        self.assertIn("AdvanceReloadTimeline()", source)
        self.assertIn("WeaponHandlingMath.QuantizeCentisecond", source)
        self.assertIn("StepSecondOrder", source)
        self.assertIn("UpdateCameraMotion", source)
        self.assertNotIn("WaitForSeconds(weapon.ReloadSeconds", source)

    def test_player_and_npc_share_support_arm_ik_and_weapon_profiles(self):
        actor = read("Assets/Scripts/Characters/FieldActor.cs")
        self.assertIn("weaponHandlingRig.Initialize(animatorRig, enemyAnatomy, embodiment)", actor)
        self.assertIn("npcWeaponAnimator.Configure(ar.transform, rifle.Id, false)", actor)
        self.assertIn("npcWeaponAnimator.OnShot(rifle.RoundsPerMinute, rifle.Recoil)", actor)
        self.assertIn("weaponHandlingRig.BindWeapon(npcWeaponAnimator.ActionRoot, rifle.Id)", actor)

    def test_actor_embodiment_yields_arm_channels_to_animation_jobs(self):
        embodiment = read("Assets/Scripts/Characters/ActorEmbodiment.cs")
        self.assertIn("SetWeaponPoseOwned(bool owned)", embodiment)
        self.assertIn("if (!weaponPoseOwned)", embodiment)
        self.assertIn("RestoreBoneChannel(ActorBone.LeftUpperArm)", embodiment)
        self.assertIn("weaponPoseOwned = false;", embodiment)
        actor = read("Assets/Scripts/Characters/FieldActor.cs")
        self.assertIn("ActorAnatomyRig.Build(", actor)
        self.assertIn("weaponHandlingRig.Initialize(", actor)
        self.assertIn("Weapon.PlayEquipAnimation()", actor)

    def test_weapon_targets_update_before_rigbuilder_scene_sync(self):
        mechanical = read("Assets/Scripts/Combat/WeaponMechanicalAnimator.cs")
        ik = read("Assets/Scripts/Characters/WeaponHandlingRig.cs")
        controller = read("Assets/Scripts/Combat/WeaponController.cs")
        input = read("Assets/Scripts/Input/MobileInputService.cs")
        self.assertIn("[DefaultExecutionOrder(-400)]", input)
        self.assertIn("[DefaultExecutionOrder(-300)]", controller)
        self.assertIn("[DefaultExecutionOrder(-200)]", mechanical)
        self.assertIn("[DefaultExecutionOrder(-100)]", ik)
        self.assertIn("AdvanceReloadTimeline()", controller)
        self.assertIn("AdvanceHandlingDynamics(dt)", controller)
        self.assertIn("RigBuilder", ik)

    def test_all_six_weapon_profiles_match_source_glb_mesh_nodes(self):
        source = read("Assets/Scripts/Combat/WeaponMechanicalAnimator.cs")
        manifest = json.loads(
            read("Documentation/Production/WEAPON_ASSET_IMPORT_MANIFEST.json")
        )
        profiles = {
            "K9": ("slide", "trigger"),
            "AR4": ("bolt", "charging_handle", "trigger"),
            "SentinelAR": ("bolt", "trigger"),
            "ViperSMG": ("bolt", "charging_handle", "trigger"),
            "Breach12": ("bolt", "trigger"),
            "Longwatch": ("bolt", "trigger"),
        }
        self.assertIn("ExtendedBoltCycle", source)
        assets = {asset["id"]: asset for asset in manifest["assets"]}
        for weapon_id, expected_nodes in profiles.items():
            with self.subTest(weapon=weapon_id):
                self.assertIn(f'case "{weapon_id}"', source)
                available = set(assets[weapon_id]["geometry"]["nodeNames"])
                self.assertTrue(set(expected_nodes).issubset(available))

    def test_two_bone_math_guards_degenerate_chains_and_finite_values(self):
        source = read("Assets/Scripts/Combat/WeaponHandlingMath.cs")
        self.assertIn("Mathf.Abs(upperLength - lowerLength)", source)
        self.assertIn("upperLength + lowerLength - margin", source)
        self.assertIn("float.IsNaN", source)
        self.assertIn("Mathf.Floor", source)
        mechanical = read("Assets/Scripts/Combat/WeaponMechanicalAnimator.cs")
        self.assertIn("private void RestorePivot()", mechanical)
        self.assertIn("RestorePivot();", mechanical)


if __name__ == "__main__":
    unittest.main()
