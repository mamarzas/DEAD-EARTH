from pathlib import Path
import json
import re

ROOT = Path(__file__).resolve().parents[2]


def read(path):
    return (ROOT / path).read_text(encoding="utf-8")


def test_animation_rigging_dependency_is_pinned():
    manifest = json.loads(read("Packages/manifest.json"))
    assert manifest["dependencies"]["com.unity.animation.rigging"] == "6.7.0"


def test_runtime_two_bone_ik_is_built_from_real_actor_bones():
    source = read("Assets/Scripts/Characters/WeaponHandlingRig.cs")
    assert "TwoBoneIKConstraint" in source
    assert "RigBuilder" in source
    assert "ActorBone.LeftUpperArm" in source
    assert "ActorBone.LeftLowerArm" in source
    assert "ActorBone.LeftHand" in source
    assert "ClampTwoBoneTarget" in source
    assert "elbowHint.position" in source


def test_weapon_controller_runs_phase_driven_reload_and_spring_recoil():
    source = read("Assets/Scripts/Combat/WeaponController.cs")
    assert "CommitReloadAmmo" in source
    assert "SetReloadProgress(progress)" in source
    assert "WeaponHandlingMath.QuantizeCentisecond" in source
    assert "StepSecondOrder" in source
    assert "UpdateCameraMotion" in source
    assert "WaitForSeconds(weapon.ReloadSeconds" not in source


def test_actor_embodiment_yields_arm_channels_to_animation_jobs():
    embodiment = read("Assets/Scripts/Characters/ActorEmbodiment.cs")
    assert "SetWeaponPoseOwned(bool owned)" in embodiment
    assert "if (!weaponPoseOwned)" in embodiment
    assert "RestoreBoneChannel(ActorBone.LeftUpperArm)" in embodiment
    assert "weaponPoseOwned = false;" in embodiment
    actor = read("Assets/Scripts/Characters/FieldActor.cs")
    assert "ActorAnatomyRig.Build(" in actor
    assert "weaponHandlingRig.Initialize(" in actor
    assert "Weapon.PlayEquipAnimation()" in actor


def test_weapon_targets_update_before_rigbuilder_animation_job_sync():
    mechanical = read("Assets/Scripts/Combat/WeaponMechanicalAnimator.cs")
    ik = read("Assets/Scripts/Characters/WeaponHandlingRig.cs")
    assert "[DefaultExecutionOrder(-200)]" in mechanical
    assert "[DefaultExecutionOrder(-100)]" in ik
    assert "RigBuilder" in ik


def test_all_six_weapon_profiles_match_source_glb_mesh_nodes():
    source = read("Assets/Scripts/Combat/WeaponMechanicalAnimator.cs")
    manifest = json.loads(read("Documentation/Production/WEAPON_ASSET_IMPORT_MANIFEST.json"))
    profiles = {
        "K9": ("slide", "trigger"),
        "AR4": ("bolt", "charging_handle", "trigger"),
        "SentinelAR": ("bolt", "trigger"),
        "ViperSMG": ("bolt", "charging_handle", "trigger"),
        "Breach12": ("bolt", "trigger"),
        "Longwatch": ("bolt", "trigger"),
    }
    for weapon_id, names in profiles.items():
        assert f'case "{weapon_id}"' in source
        available = set(manifest["assets"][next(
            i for i, asset in enumerate(manifest["assets"]) if asset["id"] == weapon_id
        )]["geometry"]["nodeNames"])
        for node in names:
            assert node in available, (weapon_id, node)


def test_two_bone_math_guards_degenerate_chains_and_finite_values():
    source = read("Assets/Scripts/Combat/WeaponHandlingMath.cs")
    assert "Mathf.Abs(upperLength - lowerLength)" in source
    assert "upperLength + lowerLength - margin" in source
    assert "float.IsNaN" in source
    assert "Mathf.Floor" in source
