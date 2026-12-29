using System;
using System.IO;
using DeadEarth.Editor;
using DeadEarth.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace DeadEarth.Tests
{
    /// <summary>
    /// Runs the real Ajax GLB + CC0 FBX import pipeline in a licensed Unity batch
    /// Editor. It is intentionally ignored in interactive/local Editor test runs.
    /// </summary>
    [NonParallelizable]
    public sealed class AjaxProductionPipelineEditorTests
    {
        private const string ReportPath =
            "Assets/Generated/CharacterQA/AjaxProductionPipelineReport.json";

        [Serializable]
        private sealed class PipelineReport
        {
            public string status;
            public bool avatarValid;
            public bool avatarHuman;
            public bool rightHandResolved;
            public int controllerStateCount;
            public bool animationRiggingBuilt;
            public int rigLayerCount;
            public int twoBoneConstraintCount;
            public int multiAimConstraintCount;
            public int pelvisBalanceConstraintCount;
            public int pelvisBalanceConstraintCount;
            public bool motionMatchingBuilt;
            public int motionMatchingClipCount;
            public int motionMatchingSampleCount;
            public bool activePlayerPrefabUnchanged;
        }

        [Test]
        public void BuildsHumanoidCandidateAndCC0ControllerWithoutChangingLiveAjax()
        {
            if (!Application.isBatchMode)
                Assert.Ignore("The full asset-generation integration test runs only in an isolated licensed Unity batch Editor.");

            string previousAuthorization =
                Environment.GetEnvironmentVariable("DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS");

            try
            {
                Environment.SetEnvironmentVariable(
                    "DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS", "1");

                AjaxProductionPipelineTools.BuildAndValidateBatch();
            }
            finally
            {
                Environment.SetEnvironmentVariable(
                    "DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS", previousAuthorization);
            }

            AssetDatabase.Refresh();

            GameObject sourcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab");
            Assert.IsNotNull(sourcePrefab, "AjaxRigged imported source prefab was not created.");
            Assert.AreSame(
                sourcePrefab,
                Resources.Load<GameObject>("Models/Imported/Characters/AjaxRigged"),
                "AjaxRigged must resolve through the existing FieldModels Resources lookup.");

            Animator animator = sourcePrefab.GetComponentInChildren<Animator>(true);
            Assert.IsNotNull(animator);
            Assert.IsNotNull(animator.avatar);
            Assert.IsTrue(animator.avatar.isValid);
            Assert.IsTrue(animator.avatar.isHuman);
            Assert.IsFalse(animator.applyRootMotion);
            Assert.IsNotNull(animator.GetBoneTransform(HumanBodyBones.RightHand));

            RigBuilder rigBuilder = animator.GetComponent<RigBuilder>();
            ActorAnimationRiggingRuntime rigRuntime =
                animator.GetComponent<ActorAnimationRiggingRuntime>();
            Assert.IsNotNull(rigBuilder);
            Assert.IsNotNull(rigRuntime);
            Assert.IsTrue(rigRuntime.enabled);
            TwoBoneIKConstraint[] limbs =
                animator.GetComponentsInChildren<TwoBoneIKConstraint>(true);
            MultiAimConstraint[] aims =
                animator.GetComponentsInChildren<MultiAimConstraint>(true);
            MultiPositionConstraint[] pelvis =
                animator.GetComponentsInChildren<MultiPositionConstraint>(true);
            MultiPositionConstraint[] pelvis =
                animator.GetComponentsInChildren<MultiPositionConstraint>(true);
            Assert.AreEqual(4, Array.FindAll(limbs, item => item && item.IsValid()).Length);
            Assert.GreaterOrEqual(Array.FindAll(aims, item => item && item.IsValid()).Length, 2);
            Assert.AreEqual(1, Array.FindAll(pelvis, item => item && item.IsValid()).Length);
            Assert.GreaterOrEqual(rigBuilder.layers.Count, 1);

            ActorMotionMatchingRuntime motionMatching =
                animator.GetComponent<ActorMotionMatchingRuntime>();
            Assert.IsNotNull(motionMatching);
            Assert.AreSame(
                AssetDatabase.LoadAssetAtPath<MotionMatchingDatabase>(
                    "Assets/Animations/MotionMatching/AjaxMotionMatchingDatabase.asset"),
                motionMatching.Database,
                "The candidate prefab must serialize its Motion Matching database reference.");
            MotionMatchingDatabase database =
                AssetDatabase.LoadAssetAtPath<MotionMatchingDatabase>(
                    "Assets/Animations/MotionMatching/AjaxMotionMatchingDatabase.asset");
            Assert.IsNotNull(database);
            Assert.IsTrue(database.Validate(out string databaseError), databaseError);
            Assert.IsTrue(database.MatchesRig(animator));
            Assert.GreaterOrEqual(database.Clips.Length, 3);
            Assert.GreaterOrEqual(database.Samples.Length, database.Clips.Length * 2);

            RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Animations/AjaxProduction.controller");
            Assert.IsNotNull(controller);
            Assert.AreSame(controller, animator.runtimeAnimatorController);

            GameObject playerCandidate = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefabs/Player/Candidates/AjaxRiggedCandidate.prefab");
            Assert.IsNotNull(playerCandidate);

            var actor = playerCandidate.GetComponent<DeadEarth.Characters.FieldActor>();
            Assert.IsNotNull(actor);
            SerializedProperty modelName = new SerializedObject(actor).FindProperty("modelName");
            Assert.IsNotNull(modelName);
            Assert.AreEqual("AjaxRigged", modelName.stringValue);

            Assert.IsTrue(File.Exists(ReportPath), "Production pipeline report was not emitted.");
            PipelineReport report = JsonUtility.FromJson<PipelineReport>(
                File.ReadAllText(ReportPath));
            Assert.IsNotNull(report);
            Assert.AreEqual("CANDIDATE_EDITOR_IMPORT_CONTROLLER_AND_RIGGING_VALIDATED", report.status);
            Assert.IsTrue(report.avatarValid);
            Assert.IsTrue(report.avatarHuman);
            Assert.IsTrue(report.rightHandResolved);
            Assert.IsTrue(report.animationRiggingBuilt);
            Assert.GreaterOrEqual(report.rigLayerCount, 1);
            Assert.AreEqual(4, report.twoBoneConstraintCount);
            Assert.GreaterOrEqual(report.multiAimConstraintCount, 2);
            Assert.AreEqual(1, report.pelvisBalanceConstraintCount);
            Assert.AreEqual(1, report.pelvisBalanceConstraintCount);
            Assert.IsTrue(report.motionMatchingBuilt);
            Assert.GreaterOrEqual(report.motionMatchingClipCount, 3);
            Assert.GreaterOrEqual(report.motionMatchingSampleCount, report.motionMatchingClipCount * 2);
            Assert.GreaterOrEqual(report.controllerStateCount, 17);
            Assert.IsTrue(report.activePlayerPrefabUnchanged,
                "The active Ajax prefab must remain byte-identical after candidate generation.");
        }
    }
}
