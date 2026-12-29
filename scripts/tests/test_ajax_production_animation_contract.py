import json
import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
TUNING = ROOT / "Assets/Scripts/Characters/CharacterAnimationTuning.cs"
FIELD_ACTOR = ROOT / "Assets/Scripts/Characters/FieldActor.cs"
RIG_BUILDER = ROOT / "Assets/Editor/AjaxRiggedCandidateTools.cs"
ANATOMY_RIG = ROOT / "Assets/Scripts/Characters/ActorAnatomyRig.cs"
AJAX_STRUCTURE = ROOT / "ArtSource/Ajax/AjaxAssetIntakeValidation.json"
VISUAL_QUALITY = ROOT / "Assets/Scripts/Characters/AjaxVisualQualityProfile.cs"
VISUAL_TESTS = ROOT / "Assets/Tests/EditMode/AjaxVisualQualityProfileTests.cs"
EDITOR_PIPELINE_TESTS = ROOT / "Assets/Tests/EditMode/AjaxProductionPipelineEditorTests.cs"
EMBODIMENT = ROOT / "Assets/Scripts/Characters/ActorEmbodiment.cs"
ANIMATION_BUILDER = ROOT / "Assets/Editor/AjaxAnimationLibraryTools.cs"
FULL_BODY_RIG_BUILDER = ROOT / "Assets/Editor/AjaxFullBodyRiggingTools.cs"
RIGGING_RUNTIME = ROOT / "Assets/Scripts/Characters/ActorAnimationRiggingRuntime.cs"
MOTION_MATCHING_RUNTIME = ROOT / "Assets/Scripts/Characters/ActorMotionMatchingRuntime.cs"
MOTION_MATCHING_DATABASE = ROOT / "Assets/Scripts/Characters/MotionMatchingDatabase.cs"
MOTION_MATCHING_BAKER = ROOT / "Assets/Editor/AjaxMotionMatchingDatabaseBaker.cs"
PACKAGE_MANIFEST = ROOT / "Packages/manifest.json"
PIPELINE_ORCHESTRATOR = ROOT / "Assets/Editor/AjaxProductionPipelineTools.cs"
ACQUIRE = ROOT / "Tools/AjaxPipeline/acquire_quaternius_animation_library.py"


class AjaxProductionAnimationContractTests(unittest.TestCase):
    def test_animation_tuning_is_pure_bounded_and_formula_driven(self):
        source = TUNING.read_text(encoding="utf-8")
        self.assertIn("referenceSpeedMetersPerSecond", source)
        self.assertIn("groundSpeedMetersPerSecond)", source)
        self.assertIn("MinimumPlaybackRate", source)
        self.assertIn("MaximumPlaybackRate", source)
        self.assertIn("float.IsNaN", source)
        self.assertIn("float.IsInfinity", source)
        self.assertNotIn("UnityEngine", source)

    def test_animator_playback_speed_is_updated_outside_state_entry_guard(self):
        source = FIELD_ACTOR.read_text(encoding="utf-8")
        rate = source.index("CharacterAnimationTuning.CalculatePlaybackRate")
        stateChange = source.index("if (playing != animatorState)", rate)
        self.assertLess(rate, stateChange)
        self.assertIn("sidearmEquipped", source)
        self.assertIn("sidearmEquipped", source)  # weapon-specific pose selection

    def test_distance_driven_locomotion_phase_is_finite_and_normalized(self):
        source = TUNING.read_text(encoding="utf-8")
        movement = (ROOT / "Assets/Scripts/Player/ThirdPersonExplorer.cs").read_text(encoding="utf-8")
        self.assertIn("AdvanceGaitPhase", source)
        self.assertIn("Math.Floor", source)
        self.assertIn("2.0 * strideMeters", source)
        self.assertIn("LocomotionPhase", movement)

    def test_ajax_controller_uses_phase_synchronized_blend_tree_and_humanoid_ik_pass(self):
        source = ANIMATION_BUILDER.read_text(encoding="utf-8")
        self.assertIn("BlendTreeType.Simple1D", source)
        self.assertIn("GroundSpeed", source)
        self.assertIn("LocomotionPhase", source)
        self.assertIn("timeParameterActive = true", source)
        self.assertIn("ActorHumanoidContactIK", source)
        self.assertIn("iKPass = true", source)

    def test_runtime_humanoid_contact_ik_is_bounded_and_uses_authored_markers(self):
        source = (ROOT / "Assets/Scripts/Characters/ActorHumanoidContactIK.cs").read_text(encoding="utf-8")
        interaction = (ROOT / "Assets/Scripts/Characters/ActorInteractionIKTarget.cs").read_text(encoding="utf-8")
        weapon = (ROOT / "Assets/Scripts/Characters/ActorWeaponGripTargets.cs").read_text(encoding="utf-8")
        self.assertIn("OnAnimatorIK(int layerIndex)", source)
        self.assertIn("DefaultExecutionOrder(11000)", source)
        self.assertIn("animator.isHuman", source)
        self.assertIn("SetIKPositionWeight", source)
        self.assertIn("SetIKHintPosition", source)
        self.assertIn("Physics.SphereCastNonAlloc", source)
        self.assertIn("HumanBodyBones.LeftFoot", source)
        self.assertIn("HumanBodyBones.RightFoot", source)
        self.assertIn("previousWorldPosition", source)
        self.assertIn("worldFootSpeed", source)
        self.assertIn("ActorInteractionIKTarget", source)
        self.assertIn("ActorWeaponGripTargets", source)
        self.assertIn("groundHits", source)

    def test_humanoid_foot_goal_contract_and_arm_reach_are_explicit(self):
        source = (ROOT / "Assets/Scripts/Characters/ActorHumanoidContactIK.cs").read_text(encoding="utf-8")
        method_start = source.index("private void ApplyFoot(")
        method_body_start = source.index("{", method_start)
        method_end = source.index("private bool TryFindGround", method_body_start)
        signature = source[method_start:method_body_start]
        body = source[method_body_start:method_end]
        self.assertIn("AvatarIKGoal goal", signature)
        self.assertIn("AvatarIKHint hint", signature)
        self.assertIn("SetGoal(goal, hint,", body)
        self.assertIn("AvatarIKGoal.LeftFoot", source)
        self.assertIn("AvatarIKGoal.RightFoot", source)
        self.assertIn("AvatarIKHint.LeftKnee", source)
        self.assertIn("AvatarIKHint.RightKnee", source)
        self.assertIn("maximumArmReachScale", source)
        self.assertIn("HumanBodyBones.LeftUpperArm", source)
        self.assertIn("HumanBodyBones.RightUpperArm", source)
        self.assertIn("float.IsNaN(reachRatio)", source)
        self.assertIn("float.IsInfinity(reachRatio)", source)
        self.assertIn("boundedWeight", source)
        self.assertIn("actorRoot = embodiment ? embodiment.transform : transform.root", source)

    def test_animation_rigging_package_matches_pinned_unity_editor(self):
        manifest = json.loads(PACKAGE_MANIFEST.read_text(encoding="utf-8"))
        self.assertEqual(
            manifest["dependencies"]["com.unity.animation.rigging"], "1.4.1"
        )
        project_version = (ROOT / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8")
        self.assertIn("6000.7.1f1", project_version)

    def test_candidate_full_body_rig_builder_is_non_destructive_and_humanoid_only(self):
        source = FULL_BODY_RIG_BUILDER.read_text(encoding="utf-8")
        self.assertIn('CandidateSourcePrefabPath', source)
        self.assertIn('Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab', source)
        self.assertIn('Assets/Prefabs/Player/Ajax.prefab', source)
        self.assertIn('Build Layered Full Body Rig On Ajax Candidate', source)
        self.assertIn('animator.avatar.isHuman', source)
        self.assertIn('TwoBoneIKConstraint', source)
        self.assertIn('MultiAimConstraint', source)
        self.assertIn('MultiPositionConstraint', source)
        self.assertIn('CreatePelvisBalanceConstraint', source)
        self.assertLess(source.index('CreatePelvisBalanceConstraint('), source.index('foreach (LimbBinding binding in bindings)'))
        self.assertIn('data.constrainedYAxis = false', source)
        self.assertIn('new RigLayer(rig, true)', source)
        self.assertIn('Animator.applyRootMotion', source)
        self.assertIn('data.maintainOffset = true', source)
        self.assertIn('constraint.IsValid()', source)
        self.assertIn('DE_RuntimeFullBodyRig', source)
        self.assertIn('DE_RuntimeRigTargets', source)

    def test_animation_rigging_runtime_is_single_limb_solver_owner_when_ready(self):
        runtime = RIGGING_RUNTIME.read_text(encoding="utf-8")
        contact = (ROOT / "Assets/Scripts/Characters/ActorHumanoidContactIK.cs").read_text(encoding="utf-8")
        self.assertIn('TwoBoneIKConstraint', runtime)
        self.assertIn('rigBuilder.SyncLayers()', runtime)
        self.assertIn('TrySetGoal', runtime)
        self.assertIn('MultiAimConstraint', runtime)
        self.assertIn('MultiPositionConstraint', runtime)
        self.assertIn('UpdatePelvisBalance(action)', runtime)
        self.assertIn('contactIK.HasLeftFootLock', runtime)
        self.assertIn('movement.PlanarVelocity', runtime)
        self.assertIn('MultiPositionConstraint', runtime)
        self.assertIn('UpdatePelvisBalance(action)', runtime)
        self.assertIn('contactIK.HasLeftFootLock', runtime)
        self.assertIn('movement.PlanarVelocity', runtime)
        self.assertIn('Vector3.ProjectOnPlane(desiredWorldOffset, Vector3.up)', runtime)
        self.assertIn('0.032f', runtime)
        self.assertIn('ActorAction.Aim', runtime)
        self.assertIn('SetPositionAndRotation', runtime)
        self.assertIn('animationRiggingRuntime.TrySetGoal', contact)
        self.assertIn('animationRiggingRuntime.SyncAfterHumanoidGoals()', contact)
        self.assertIn('ResetLimbWeights()', contact)

    def test_motion_matching_database_has_normalized_rig_bound_feature_contract(self):
        source = MOTION_MATCHING_DATABASE.read_text(encoding="utf-8")
        self.assertIn("ScriptableObject", source)
        self.assertIn("MotionMatchingClipRecord", source)
        self.assertIn("MotionMatchingSampleRecord", source)
        self.assertIn("poseDimension != poseBones.Length * 6", source)
        self.assertIn("trajectoryDimension != 9", source)
        self.assertIn("AllPositiveFinite", source)
        self.assertIn("MatchesRig(Animator animator)", source)
        self.assertIn("CreateCandidateCache()", source)
        self.assertIn("NormalizeQuery(", source)

    def test_ajax_motion_matching_baker_samples_real_humanoid_assets_without_guessing_bones(self):
        source = MOTION_MATCHING_BAKER.read_text(encoding="utf-8")
        self.assertIn('CandidatePrefabPath', source)
        self.assertIn('Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab', source)
        self.assertIn('PlayableGraph sampleGraph = PlayableGraph.Create(', source)
        self.assertIn('AnimationPlayableOutput.Create(', source)
        self.assertIn('sampleAnimator.Rebind()', source)
        self.assertIn('sampleAnimator.Update(0f)', source)
        self.assertIn('AnimationClipPlayable.Create(sampleGraph, item.Clip)', source)
        self.assertIn('clipPlayable.SetTime(time)', source)
        self.assertIn('sampleGraph.Evaluate(0f)', source)
        self.assertIn('sampleGraph.Destroy()', source)
        self.assertNotIn('AnimationMode.SampleAnimationClip', source)
        self.assertIn('HumanBodyBones.LeftFoot', source)
        self.assertIn('HumanBodyBones.RightFoot', source)
        self.assertIn('poseBones.Count < 12', source)
        self.assertIn('NormalizeFeatures(', source)
        self.assertIn('SampleRate = 30f', source)
        self.assertIn('Crouch', source)
        self.assertIn('Walk', source)
        self.assertIn('sprint', source)
        self.assertIn('DatabasePath', source)
        self.assertIn('EditorDestructiveOperationGuard.Confirm', source)
        self.assertNotIn('Assets/Prefabs/Player/Ajax.prefab', source)

    def test_motion_matching_runtime_uses_preallocated_bounded_coarse_search(self):
        core = (ROOT / "Assets/Scripts/Characters/MotionMatchingSearchCore.cs").read_text(encoding="utf-8")
        runtime = MOTION_MATCHING_RUNTIME.read_text(encoding="utf-8")
        self.assertIn("TryFindBestMatchCoarse(", core)
        self.assertIn("Span<int> shortlistIndices", core)
        self.assertIn("Span<float> shortlistCosts", core)
        self.assertIn("MeanSquaredSparse(", core)
        self.assertIn("MeanSquaredSparseLowerBound(", core)
        self.assertIn("Exactness guard", core)
        self.assertIn("lowerBound >= bestCost - CostTieEpsilon", core)
        self.assertIn("sampled squared feature error is divided by the FULL dimension", core)
        self.assertIn("int shortlistCapacity = Math.Min(shortlistIndices.Length, shortlistCosts.Length)", core)
        self.assertIn("CandidateShortlistCapacity = 64", runtime)
        self.assertIn("shortlistIndices = new int[shortlistCapacity]", runtime)
        self.assertIn("shortlistCosts = new float[shortlistCapacity]", runtime)
        self.assertIn("MotionMatchingSearchCore.TryFindBestMatchCoarse(", runtime)
        self.assertNotIn("new int[CandidateShortlistCapacity]", runtime[runtime.index("private void Update()"):])

    def test_motion_matching_state_hashes_are_precomputed_outside_frame_loop(self):
        source = MOTION_MATCHING_RUNTIME.read_text(encoding="utf-8")
        initialize_start = source.index("private void InitializeDatabase()")
        update_start = source.index("private void Update()", initialize_start)
        initialize = source[initialize_start:update_start]
        update_end = source.index("private void CapturePose()", update_start)
        frame_loop = source[update_start:update_end]
        apply_start = source.index("private void ApplyMatch(", update_end)
        apply_end = source.index("private static Vector3 QuaternionToRotationVector", apply_start)
        apply = source[apply_start:apply_end]
        self.assertIn("fullStateHashes = new int[clips.Length]", initialize)
        self.assertIn("shortStateHashes = new int[clips.Length]", initialize)
        self.assertIn("Animator.StringToHash(", initialize)
        self.assertIn("shortStateHashes[currentClipIndex]", frame_loop)
        self.assertIn("fullStateHashes[currentClipIndex]", frame_loop)
        self.assertNotIn("Animator.StringToHash(", frame_loop)
        self.assertIn("fullStateHashes[match.ClipIndex]", apply)
        self.assertIn("shortStateHashes[match.ClipIndex]", apply)
        self.assertNotIn("Animator.StringToHash(", apply)

    def test_motion_matching_animator_crossfade_receives_clip_time_in_seconds(self):
        source = MOTION_MATCHING_RUNTIME.read_text(encoding="utf-8")
        apply_start = source.index("private void ApplyMatch(")
        apply_end = source.index("private static Vector3 QuaternionToRotationVector", apply_start)
        apply_match = source[apply_start:apply_end]
        self.assertIn("targetFixedTimeOffset = Mathf.Repeat(", apply_match)
        self.assertIn("match.TimeSeconds, Mathf.Max(0.01f, clip.durationSeconds)", apply_match)
        self.assertIn("targetNormalizedTime = targetFixedTimeOffset /", apply_match)
        self.assertEqual(
            2,
            apply_match.count("stateHash, TransitionSeconds"),
            "Both clip switches and same-clip reanchors must use the fixed-time offset.",
        )
        self.assertIn("stateHash, TransitionSeconds, 0, targetFixedTimeOffset", apply_match)
        self.assertIn("stateHash, TransitionSeconds * 0.55f, 0, targetFixedTimeOffset", apply_match)
        self.assertNotIn("0, targetNormalizedTime", apply_match)

    def test_motion_matching_runtime_uses_action_contact_pose_and_trajectory(self):
        source = MOTION_MATCHING_RUNTIME.read_text(encoding="utf-8")
        contact = (ROOT / "Assets/Scripts/Characters/ActorHumanoidContactIK.cs").read_text(encoding="utf-8")
        pipeline = PIPELINE_ORCHESTRATOR.read_text(encoding="utf-8")
        self.assertIn('TryFindBestMatchCoarse(', source)
        self.assertIn('NormalizeQuery(pose, velocity, trajectory)', source)
        self.assertIn('ActorAction.Walk', source)
        self.assertIn('ActorAction.Run', source)
        self.assertIn('ActorAction.Crouch', source)
        self.assertIn('CurrentContactMask', source)
        self.assertIn('CrossFadeInFixedTime', source)
        self.assertIn('MinimumTimeReanchorIntervalSeconds', source)
        self.assertIn('MaximumSamplePhaseError', source)
        self.assertIn('Mathf.DeltaAngle(', source)
        self.assertIn('Time.time - lastTimeReanchorTime', source)
        self.assertIn('MatchesRig(animator)', source)
        self.assertIn('public MotionContactMask CurrentContactMask', contact)
        self.assertIn('AjaxMotionMatchingDatabaseBaker.BakeForAjaxCandidate()', pipeline)
        self.assertIn('motionMatchingSampleCount = motionMatchingDatabase.Samples.Length', pipeline)
        self.assertIn('activePlayerPrefabUnchanged = true', pipeline)

    def test_field_actor_feeds_measured_speed_and_normalized_phase_to_ajax_tree(self):
        source = FIELD_ACTOR.read_text(encoding="utf-8")
        self.assertIn('new[] { "Locomotion", requested, "Idle", "Walk" }', source)
        self.assertIn("SetFloat(GroundSpeedParameter", source)
        self.assertIn("SetFloat(LocomotionPhaseParameter", source)
        self.assertIn('if (animatorState == "Locomotion")', source)
        self.assertIn("animatorRig.speed = 1f", source)

    def test_committed_ajax_glb_parent_chains_match_humanoid_spine_map(self):
        report = json.loads(AJAX_STRUCTURE.read_text(encoding="utf-8"))
        joints = report["riggedCandidate"]["skinDetails"][0]["joints"]
        by_name = {joint["name"]: joint for joint in joints}

        def chain_to_hips(name):
            return [entry["name"] for entry in by_name[name]["parentChain"]]

        self.assertEqual(["Spine02", "Hips", "Armature"], chain_to_hips("Spine02"))
        self.assertEqual(["Spine01", "Spine02", "Hips", "Armature"], chain_to_hips("Spine01"))
        self.assertEqual(["Spine", "Spine01", "Spine02", "Hips", "Armature"], chain_to_hips("Spine"))
        self.assertEqual(["neck", "Spine", "Spine01", "Spine02", "Hips", "Armature"], chain_to_hips("neck"))

    def test_ajax_generic_fallback_corrects_verified_spine_chain(self):
        source = ANATOMY_RIG.read_text(encoding="utf-8")
        self.assertIn('candidate.name == "Spine02"', source)
        self.assertIn('candidate.name == "Spine01"', source)
        self.assertIn("MapAjaxGenericSpineChain(hierarchy)", source)
        self.assertIn('string.Equals(identity, "AjaxRigged"', source)

    def test_ajax_humanoid_avatar_is_built_before_generic_fallback(self):
        source = RIG_BUILDER.read_text(encoding="utf-8")
        human = source.index("BuildAjaxHumanoidAvatar(animator)")
        generic = source.index("AvatarBuilder.BuildGenericAvatar", human)
        self.assertLess(human, generic)
        self.assertIn("avatar.isHuman", source)
        self.assertIn('Map("Hips", "Hips")', source)
        self.assertIn('Map("Spine", "Spine02")', source)
        self.assertIn('Map("Chest", "Spine01")', source)
        self.assertIn('Map("UpperChest", "Spine")', source)
        self.assertIn('Map("RightHand", "RightHand")', source)

    def test_cc0_animation_importer_uses_humanoid_and_preserves_no_root_motion(self):
        source = ANIMATION_BUILDER.read_text(encoding="utf-8")
        self.assertIn("ModelImporterAnimationType.Human", source)
        self.assertIn("ModelImporterAvatarSetup.CreateFromThisModel", source)
        self.assertIn("animator.applyRootMotion = false", source)
        self.assertIn("Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab", source)
        self.assertIn("source-manifest.json", source)
        self.assertIn("ComputeSha256(StagedFbxPath)", source)
        self.assertIn("upstreamEvidence.IndexOf(\"CC0 1.0\"", source)
        self.assertIn('Path.GetDirectoryName(StagedFbxPath)', source)
        self.assertIn('"CC0 1.0 Universal"', source)
        self.assertIn("ExpectedArchiveSha256", source)
        self.assertIn("AjaxRiggedPrefabPath", source)
        self.assertNotIn('LoadPrefabContents("Assets/Prefabs/Player/Ajax.prefab")', source)

    def test_rigged_ajax_candidate_keeps_the_ajax_runtime_identity_profile(self):
        source = FIELD_ACTOR.read_text(encoding="utf-8")
        self.assertIn('string.Equals(name, "AjaxRigged"', source)
        self.assertIn("AjaxVisualQualityProfile.Apply(visual, qualityLevel)", source)
        self.assertIn("IsAjaxCharacter(modelName)", source)

    def test_ajax_visual_sampling_has_balanced_and_high_anisotropy_tiers(self):
        source = VISUAL_QUALITY.read_text(encoding="utf-8")
        self.assertIn("LowAnisotropy = 2", source)
        self.assertIn("BalancedAnisotropy = 4", source)
        self.assertIn("HighAnisotropy = 8", source)
        self.assertIn("FilterMode.Trilinear", source)
        self.assertIn("SkinQuality.Auto", source)
        self.assertIn("sharedMaterials", source)

    def test_unity6_visual_quality_editmode_tests_preserve_global_sampling_settings(self):
        source = VISUAL_TESTS.read_text(encoding="utf-8")
        self.assertIn("QualitySettings.globalTextureMipmapLimit", source)
        self.assertIn("QualitySettings.anisotropicFiltering", source)
        self.assertIn("AnisotropicFiltering.Enable", source)
        self.assertIn("HighQualityUsesTrilinearAndEightTimesAnisotropy", source)
        self.assertIn("MissingVisualRootIsSafe", source)

    def test_procedural_gait_is_reduced_when_authored_humanoid_locomotion_exists(self):
        source = EMBODIMENT.read_text(encoding="utf-8")
        self.assertIn("authoredLocomotionOverlayWeight = 0.18f", source)
        self.assertIn('animator.HasState(0, Animator.StringToHash("Walk"))', source)
        self.assertIn("speed01 * locomotionOverlay", source)

    def test_single_command_pipeline_is_fail_closed_and_preserves_live_ajax(self):
        source = PIPELINE_ORCHESTRATOR.read_text(encoding="utf-8")
        self.assertIn("BuildAndValidateBatch", source)
        self.assertIn("AjaxRiggedCandidateTools.LastBuildSucceeded", source)
        self.assertIn("AjaxAnimationLibraryTools.LastBuildSucceeded", source)
        self.assertIn("DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS", source)
        self.assertIn("ActivePlayerPrefabPath", source)
        self.assertIn('Resources.Load<GameObject>(', source)
        self.assertIn('"Models/Imported/Characters/AjaxRigged"', source)
        self.assertIn("activePrefabBefore", source)
        self.assertIn("activePrefabAfter", source)
        self.assertIn("activePlayerPrefabUnchanged = true", source)
        self.assertIn("animator.avatar.isHuman", source)
        self.assertIn('modelName.stringValue != "AjaxRigged"', source)
        self.assertIn('"CANDIDATE_EDITOR_IMPORT_CONTROLLER_AND_RIGGING_VALIDATED"', source)

    def test_licensed_editor_integration_test_builds_real_candidate_pipeline(self):
        source = EDITOR_PIPELINE_TESTS.read_text(encoding="utf-8")
        self.assertIn("Application.isBatchMode", source)
        self.assertIn("AjaxProductionPipelineTools.BuildAndValidateBatch()", source)
        self.assertIn("animator.avatar.isHuman", source)
        self.assertIn("AjaxProduction.controller", source)
        self.assertIn("activePlayerPrefabUnchanged", source)
        self.assertIn("DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS", source)

    def test_jump_airborne_and_pistol_aim_use_semantically_correct_clips(self):
        source = ANIMATION_BUILDER.read_text(encoding="utf-8")
        self.assertIn('RequireClip(clips, "Jump_Start")', source)
        self.assertIn('RequireClip(clips, "Jump_Loop")', source)
        self.assertIn('RequireClip(clips, "Jump_Land")', source)
        self.assertIn('RequireClip(clips, "Pistol_Aim_Neutral")', source)
        self.assertIn('AddState(machine, "Jump", jumpStart)', source)
        self.assertIn('AddState(machine, "Fall", jumpLoop)', source)
        self.assertNotIn('AddState(machine, "Fall", death)', source)

    def test_fbx_clip_name_resolution_handles_armature_and_baselayer_takes(self):
        source = ANIMATION_BUILDER.read_text(encoding="utf-8")
        self.assertIn("SemanticClipName", source)
        self.assertIn("importedName.Split('|')", source)
        self.assertIn('segment, "baselayer"', source)
        self.assertIn("OrderBy(clip => SemanticClipName(clip.name).Length)", source)

    def test_acquisition_is_hash_pinned_cc0_and_quarantined(self):
        source = ACQUIRE.read_text(encoding="utf-8")
        self.assertIn("cc73fc4e495b82958207316596317a3f40b9fa38065bde1027937452da537724", source)
        self.assertIn("CC0", source)
        self.assertIn("UPSTREAM_README_EVIDENCE.md", source)
        self.assertIn("AssetStaging/CharacterAnimations/Quaternius", source)
        self.assertIn("STAGED_QUARANTINED_NOT_IMPORTED_NOT_RUNTIME", source)


if __name__ == "__main__":
    unittest.main()
