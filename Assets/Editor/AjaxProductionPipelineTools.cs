#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using DeadEarth.Characters;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace DeadEarth.Editor
{
    /// <summary>
    /// Single entry point for the Ajax candidate lifecycle. Builds only the
    /// non-active candidate, retargets the pinned CC0 animation library, and
    /// emits a report proving the active player prefab stayed unchanged.
    /// </summary>
    public static class AjaxProductionPipelineTools
    {
        private const string RequiredUnityVersion = "6000.7.1f1";
        private const string SourceModelPath = "Assets/ArtSource/Characters/Ajax/AjaxRigged.glb";
        private const string ActivePlayerPrefabPath = "Assets/Prefabs/Player/Ajax.prefab";
        private const string CandidatePlayerPrefabPath = "Assets/Prefabs/Player/Candidates/AjaxRiggedCandidate.prefab";
        private const string CandidateSourcePrefabPath = "Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab";
        private const string ControllerPath = "Assets/Animations/AjaxProduction.controller";
        private const string ReportPath = "Assets/Generated/CharacterQA/AjaxProductionPipelineReport.json";

        [Serializable]
        private sealed class PipelineReport
        {
            public string status;
            public string unityVersion;
            public string sourceModelPath;
            public string candidateSourcePrefab;
            public string candidatePlayerPrefab;
            public string animatorAvatarType;
            public bool avatarValid;
            public bool avatarHuman;
            public bool rightHandResolved;
            public int skinnedRendererCount;
            public int controllerStateCount;
            public string[] controllerStates;
            public bool animationRiggingBuilt;
            public int rigLayerCount;
            public int twoBoneConstraintCount;
            public int multiAimConstraintCount;
            public int pelvisBalanceConstraintCount;
            public int pelvisBalanceConstraintCount;
            public bool motionMatchingBuilt;
            public int motionMatchingClipCount;
            public int motionMatchingSampleCount;
            public string activePlayerPrefabSha256Before;
            public string activePlayerPrefabSha256After;
            public bool activePlayerPrefabUnchanged;
            public string validationBoundary;
        }

        [MenuItem("DEAD-EARTH/Characters/Build + Validate Full Ajax Candidate Pipeline")]
        public static void BuildAndValidateInteractive()
        {
            if (Application.isBatchMode)
                throw new InvalidOperationException(
                    "Use BuildAndValidateBatch from command line in batch mode.");

            BuildAndValidate();
        }

        /// <summary>
        /// Unity CLI entry point:
        /// -executeMethod DeadEarth.Editor.AjaxProductionPipelineTools.BuildAndValidateBatch
        /// Requires DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS=1.
        /// </summary>
        public static void BuildAndValidateBatch()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("BuildAndValidateBatch requires Unity batch mode.");

            if (!string.Equals(
                Environment.GetEnvironmentVariable("DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS"),
                "1",
                StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "Batch candidate generation requires DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS=1.");

            BuildAndValidate();
        }

        private static void BuildAndValidate()
        {
            if (!string.Equals(Application.unityVersion, RequiredUnityVersion, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "Ajax production pipeline requires Unity " + RequiredUnityVersion +
                    "; current Editor is " + Application.unityVersion + ".");

            if (!File.Exists(ActivePlayerPrefabPath))
                throw new FileNotFoundException("Canonical active Ajax prefab is missing.", ActivePlayerPrefabPath);

            if (!AssetDatabase.LoadAssetAtPath<GameObject>(SourceModelPath))
                AssetDatabase.ImportAsset(SourceModelPath, ImportAssetOptions.ForceUpdate);

            UnityEngine.Object selectedModel = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(SourceModelPath);
            if (!selectedModel)
                throw new InvalidOperationException("Unity did not import the canonical AjaxRigged GLB as an asset.");

            string activePrefabBefore = ComputeSha256(ActivePlayerPrefabPath);

            // The existing builder writes only the separately named AjaxRigged assets
            // and candidate player prefab. Selection is assigned here so both the UI
            // menu and headless Unity CLI execute the exact same path.
            Selection.activeObject = selectedModel;
            AjaxRiggedCandidateTools.BuildCandidate();
            if (!AjaxRiggedCandidateTools.LastBuildSucceeded)
                throw new InvalidOperationException(
                    "Ajax rigged candidate builder did not complete successfully. Check the Unity Console.");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            RequireAsset<GameObject>(CandidateSourcePrefabPath);
            RequireAsset<GameObject>(CandidatePlayerPrefabPath);

            // The animation importer refuses to proceed unless the Ajax source
            // candidate has a valid Humanoid Avatar and its pinned CC0 provenance
            // and FBX digest match the staged intake manifest.
            AjaxAnimationLibraryTools.ImportAndBuild();
            if (!AjaxAnimationLibraryTools.LastBuildSucceeded)
                throw new InvalidOperationException(
                    "Ajax CC0 animation import/retarget builder did not complete successfully. Check the Unity Console.");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameObject sourcePrefab = RequireAsset<GameObject>(CandidateSourcePrefabPath);
            Selection.activeObject = sourcePrefab;
            AjaxFullBodyRiggingTools.BuildOnAjaxCandidate();
            if (!AjaxFullBodyRiggingTools.LastBuildSucceeded)
                throw new InvalidOperationException(
                    "Ajax layered Animation Rigging builder did not complete successfully. Check the Unity Console.");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            sourcePrefab = RequireAsset<GameObject>(CandidateSourcePrefabPath);
            Selection.activeObject = sourcePrefab;
            if (Application.isBatchMode)
                AjaxMotionMatchingDatabaseBaker.BakeForAjaxCandidateBatch();
            else
                AjaxMotionMatchingDatabaseBaker.BakeForAjaxCandidate();
            if (!AjaxMotionMatchingDatabaseBaker.LastBuildSucceeded)
                throw new InvalidOperationException(
                    "Ajax Motion Matching database baker did not complete successfully. Check the Unity Console.");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            sourcePrefab = RequireAsset<GameObject>(CandidateSourcePrefabPath);

            GameObject playerCandidate = RequireAsset<GameObject>(CandidatePlayerPrefabPath);
            GameObject runtimeResource = Resources.Load<GameObject>(
                "Models/Imported/Characters/AjaxRigged");
            if (!runtimeResource || runtimeResource != sourcePrefab)
                throw new InvalidOperationException(
                    "The generated AjaxRigged prefab is not resolvable through the existing FieldModels Resources path.");

            Animator animator = sourcePrefab.GetComponentInChildren<Animator>(true);
            if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                throw new InvalidOperationException(
                    "AjaxRigged did not finish with a valid Humanoid Avatar. Candidate promotion is blocked.");

            RigBuilder rigBuilder = animator.GetComponent<RigBuilder>();
            ActorAnimationRiggingRuntime rigRuntime =
                animator.GetComponent<ActorAnimationRiggingRuntime>();
            ActorMotionMatchingRuntime motionMatchingRuntime =
                animator.GetComponent<ActorMotionMatchingRuntime>();
            MotionMatchingDatabase motionMatchingDatabase =
                AssetDatabase.LoadAssetAtPath<MotionMatchingDatabase>(
                    "Assets/Animations/MotionMatching/AjaxMotionMatchingDatabase.asset");
            if (!motionMatchingRuntime || !motionMatchingDatabase)
                throw new InvalidOperationException(
                    "Ajax Motion Matching runtime component or database asset is missing.");
            if (!motionMatchingDatabase.Validate(out string motionMatchingError))
                throw new InvalidOperationException(
                    "Ajax Motion Matching database failed validation: " + motionMatchingError);
            if (!motionMatchingDatabase.MatchesRig(animator) ||
                motionMatchingRuntime.Database != motionMatchingDatabase)
                throw new InvalidOperationException(
                    "Ajax Motion Matching rig signature or runtime initialization is invalid.");
            TwoBoneIKConstraint[] limbConstraints =
                animator.GetComponentsInChildren<TwoBoneIKConstraint>(true);
            MultiAimConstraint[] aimConstraints =
                animator.GetComponentsInChildren<MultiAimConstraint>(true);
            MultiPositionConstraint[] pelvisConstraints =
                animator.GetComponentsInChildren<MultiPositionConstraint>(true);
            MultiPositionConstraint[] pelvisConstraints =
                animator.GetComponentsInChildren<MultiPositionConstraint>(true);
            int validLimbConstraints = limbConstraints.Count(item => item && item.IsValid());
            int validAimConstraints = aimConstraints.Count(item => item && item.IsValid());
            int validPelvisConstraints = pelvisConstraints.Count(item => item && item.IsValid());
            if (!rigBuilder || !rigRuntime || !rigRuntime.enabled ||
                validLimbConstraints != 4 || validAimConstraints < 2 || validPelvisConstraints != 1 ||
                rigBuilder.layers.Count == 0)
                throw new InvalidOperationException(
                    "AjaxRigged does not contain a valid four-limb Animation Rigging layer and torso aim distribution.");

            Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (!rightHand)
                throw new InvalidOperationException("Humanoid Avatar has no resolved right-hand bone.");
            if (!rightHand.Find("WeaponMount"))
                throw new InvalidOperationException("The Ajax right-hand WeaponMount was not created.");

            SkinnedMeshRenderer[] skinnedRenderers =
                sourcePrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (skinnedRenderers.Length == 0 ||
                skinnedRenderers.Any(renderer => !renderer || !renderer.sharedMesh ||
                    renderer.bones == null || renderer.bones.Length == 0))
                throw new InvalidOperationException(
                    "AjaxRigged prefab contains no valid skinned mesh renderer or has missing bones.");

            AnimatorController controller = RequireAsset<AnimatorController>(ControllerPath);
            if (animator.runtimeAnimatorController != controller || animator.applyRootMotion)
                throw new InvalidOperationException(
                    "AjaxRigged Animator is not bound to AjaxProduction.controller with root motion disabled.");

            string[] stateNames = controller.layers[0].stateMachine.states
                .Select(state => state.state.name)
                .Where(name => !string.IsNullOrEmpty(name))
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();

            string[] requiredStates = {
                "Idle", "Walk", "Run", "Sprint", "Stalk", "Crouch",
                "Jump", "Land", "Aim", "Fire", "Reload", "Hit",
                "Fall", "Death", "Pickup", "Use", "Roll"
            };
            foreach (string required in requiredStates)
                if (!stateNames.Contains(required, StringComparer.Ordinal))
                    throw new InvalidOperationException(
                        "AjaxProduction.controller is missing required state: " + required);

            FieldActor actor = playerCandidate.GetComponent<FieldActor>();
            if (!actor)
                throw new InvalidOperationException("AjaxRiggedCandidate does not contain its original FieldActor.");

            SerializedObject serializedActor = new SerializedObject(actor);
            SerializedProperty modelName = serializedActor.FindProperty("modelName");
            if (modelName == null || modelName.stringValue != "AjaxRigged")
                throw new InvalidOperationException(
                    "Candidate FieldActor.modelName is not AjaxRigged; runtime model ownership was not preserved.");

            string activePrefabAfter = ComputeSha256(ActivePlayerPrefabPath);
            if (!string.Equals(activePrefabBefore, activePrefabAfter, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "The active Ajax prefab changed during candidate creation. Restore it before proceeding.");

            PipelineReport report = new PipelineReport
            {
                status = "CANDIDATE_EDITOR_IMPORT_CONTROLLER_AND_RIGGING_VALIDATED",
                unityVersion = Application.unityVersion,
                sourceModelPath = SourceModelPath,
                candidateSourcePrefab = CandidateSourcePrefabPath,
                candidatePlayerPrefab = CandidatePlayerPrefabPath,
                animatorAvatarType = "Humanoid",
                avatarValid = animator.avatar.isValid,
                avatarHuman = animator.avatar.isHuman,
                rightHandResolved = rightHand != null,
                skinnedRendererCount = skinnedRenderers.Length,
                controllerStateCount = stateNames.Length,
                controllerStates = stateNames,
                animationRiggingBuilt = true,
                rigLayerCount = rigBuilder.layers.Count,
                twoBoneConstraintCount = validLimbConstraints,
                multiAimConstraintCount = validAimConstraints,
                pelvisBalanceConstraintCount = validPelvisConstraints,
                motionMatchingBuilt = motionMatchingRuntime != null &&
                    motionMatchingRuntime.Database == motionMatchingDatabase,
                motionMatchingClipCount = motionMatchingDatabase.Clips.Length,
                motionMatchingSampleCount = motionMatchingDatabase.Samples.Length,
                activePlayerPrefabSha256Before = activePrefabBefore,
                activePlayerPrefabSha256After = activePrefabAfter,
                activePlayerPrefabUnchanged = true,
                validationBoundary =
                    "Unity Editor import, Humanoid Avatar, source skin references, controller states, " +
                    "right-hand mapping, four two-bone limb constraints, distributed torso aim, baked Motion Matching database " +
                    "and candidate identity validated. " +
                    "PlayableGraph evaluation, scene placement, visual deformation, " +
                    "PlayMode animation review, weapon grip, Android IL2CPP and device profiling remain separate gates."
            };

            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath) ?? "Assets/Generated/CharacterQA");
            File.WriteAllText(ReportPath, JsonUtility.ToJson(report, true) + "\n");
            AssetDatabase.ImportAsset(ReportPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Ajax Production] " + JsonUtility.ToJson(report, true));
        }

        private static T RequireAsset<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset)
                throw new InvalidOperationException(
                    "Ajax candidate pipeline did not create its expected asset: " + path +
                    ". Inspect Unity Console for the first builder/importer error.");
            return asset;
        }

        private static string ComputeSha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                return BitConverter.ToString(sha.ComputeHash(stream))
                    .Replace("-", string.Empty).ToLowerInvariant();
            }
        }
    }
}
#endif
