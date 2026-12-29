#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using DeadEarth.EditorTools;
using DeadEarth.Characters;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DeadEarth.Editor
{
    /// <summary>
    /// Imports the pinned Quaternius CC0 humanoid animation source and builds a
    /// separate retargetable controller for AjaxRigged. The live Ajax prefab is
    /// never written by this tool.
    /// </summary>
    public static class AjaxAnimationLibraryTools
    {
        private const string StagedFbxPath =
            "AssetStaging/CharacterAnimations/Quaternius/UAL1_Standard.fbx";
        private const string StagedManifestPath =
            "AssetStaging/CharacterAnimations/Quaternius/source-manifest.json";
        private const string StagedLicenseEvidencePath =
            "AssetStaging/CharacterAnimations/Quaternius/UPSTREAM_README_EVIDENCE.md";
        private const string ExpectedArchiveSha256 =
            "cc73fc4e495b82958207316596317a3f40b9fa38065bde1027937452da537724";
        private const string ImportedFbxPath =
            "Assets/ArtSource/Animations/Quaternius/UAL1_Standard.fbx";
        private const string AjaxRiggedPrefabPath =
            "Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab";
        private const string ControllerPath = "Assets/Animations/AjaxProduction.controller";

        public static bool LastBuildSucceeded { get; private set; }

        [Serializable]
        private sealed class AnimationSourceManifest
        {
            public string asset;
            public string assetSha256;
            public string license;
            public string status;
            public string archiveSha256;
        }

        [MenuItem("DEAD-EARTH/Characters/Import + Build Ajax CC0 Animation Library")]
        public static void ImportAndBuild()
        {
            LastBuildSucceeded = false;
            if (!File.Exists(StagedFbxPath) ||
                !File.Exists(StagedManifestPath) ||
                !File.Exists(StagedLicenseEvidencePath))
            {
                Debug.LogError(
                    "[Ajax Animation] Pinned CC0 source, provenance manifest or upstream licence evidence is missing. " +
                    "Run the Ajax Animation Library Intake workflow first.");
                return;
            }

            if (!AssetDatabase.LoadAssetAtPath<GameObject>(AjaxRiggedPrefabPath))
            {
                Debug.LogError(
                    "[Ajax Animation] AjaxRigged prefab does not exist. " +
                    "First run DEAD-EARTH > Characters > Build Ajax Rigged Candidate From Selected Model.");
                return;
            }

            if (!EditorDestructiveOperationGuard.Confirm(
                "Import the pinned Quaternius CC0 animation source, configure its source Avatar as Humanoid, " +
                "create AjaxProduction.controller, and update only the non-active AjaxRigged source prefab. " +
                "Assets/Prefabs/Player/Ajax.prefab is read-only.",
                StagedFbxPath, ImportedFbxPath, ControllerPath, AjaxRiggedPrefabPath))
                return;

            try
            {
                EnsureImportedHumanoidSource();
                AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(ImportedFbxPath)
                    .OfType<AnimationClip>()
                    .Where(clip => clip && !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                if (clips.Length < 20)
                    throw new InvalidOperationException(
                        "Expected at least 20 imported animation clips from the 43-clip CC0 library; found " +
                        clips.Length + ". Imported names: " + string.Join(", ", clips.Select(clip => clip.name)));

                AnimatorController controller = BuildController(clips);
                ApplyControllerToAjaxRigged(controller);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                LastBuildSucceeded = true;

                Debug.Log(
                    "[Ajax Animation] Candidate controller built. " +
                    "Imported clips=" + clips.Length +
                    ", controller states=" + controller.layers[0].stateMachine.states.Length +
                    ", target=" + AjaxRiggedPrefabPath +
                    ". Live Ajax prefab remains unchanged. " +
                    "Visual retarget, weapon alignment, root-motion, and PlayMode QA are still required.");
            }
            catch (Exception exception)
            {
                Debug.LogError("[Ajax Animation] Import/build failed safely: " + exception);
            }
        }

        private static void EnsureImportedHumanoidSource()
        {
            AnimationSourceManifest manifest = JsonUtility.FromJson<AnimationSourceManifest>(
                File.ReadAllText(StagedManifestPath));
            if (manifest == null ||
                manifest.license != "CC0-1.0" ||
                manifest.status != "STAGED_QUARANTINED_NOT_IMPORTED_NOT_RUNTIME" ||
                manifest.asset != StagedFbxPath ||
                manifest.archiveSha256 != ExpectedArchiveSha256 ||
                string.IsNullOrEmpty(manifest.assetSha256))
                throw new InvalidOperationException(
                    "The staged animation source does not match the pinned CC0-1.0 provenance manifest.");

            string upstreamEvidence = File.ReadAllText(StagedLicenseEvidencePath);
            string archiveReadmePath = Path.Combine(
                Path.GetDirectoryName(StagedFbxPath) ?? string.Empty, "README.txt");
            if (upstreamEvidence.IndexOf("CC0 1.0", StringComparison.OrdinalIgnoreCase) < 0 ||
                upstreamEvidence.IndexOf(ExpectedArchiveSha256, StringComparison.OrdinalIgnoreCase) < 0 ||
                !File.Exists(archiveReadmePath) ||
                File.ReadAllText(archiveReadmePath).IndexOf(
                    "CC0 1.0 Universal", StringComparison.OrdinalIgnoreCase) < 0)
                throw new InvalidOperationException(
                    "The pinned upstream README or original archive README does not prove the CC0 1.0 grant.");

            string stagedHash = ComputeSha256(StagedFbxPath);
            if (!string.Equals(stagedHash, manifest.assetSha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    "The staged FBX SHA-256 does not match source-manifest.json. Refusing import.");

            Directory.CreateDirectory(Path.GetDirectoryName(ImportedFbxPath) ?? "Assets/ArtSource/Animations");
            if (File.Exists(ImportedFbxPath))
            {
                string existingHash = ComputeSha256(ImportedFbxPath);
                if (!string.Equals(existingHash, stagedHash, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException(
                        "An existing imported Quaternius FBX differs from the pinned staged binary. " +
                        "Review the asset manually before replacing it.");
            }
            else
            {
                File.Copy(StagedFbxPath, ImportedFbxPath, false);
            }

            if (!string.Equals(ComputeSha256(ImportedFbxPath), stagedHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The copied animation source failed its SHA-256 verification.");

            AssetDatabase.ImportAsset(ImportedFbxPath, ImportAssetOptions.ForceUpdate);
            ModelImporter importer = AssetImporter.GetAtPath(ImportedFbxPath) as ModelImporter;
            if (!importer)
                throw new InvalidOperationException("Unity did not create a ModelImporter for the CC0 FBX.");

            bool changed = false;
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                changed = true;
            }
            if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                changed = true;
            }
            if (!importer.importAnimation)
            {
                importer.importAnimation = true;
                changed = true;
            }
            if (importer.optimizeGameObjects)
            {
                importer.optimizeGameObjects = false;
                changed = true;
            }

            ModelImporterClipAnimation[] clipSettings = importer.clipAnimations;
            if (clipSettings == null || clipSettings.Length == 0)
                clipSettings = importer.defaultClipAnimations;

            for (int i = 0; i < clipSettings.Length; i++)
            {
                string name = clipSettings[i].name ?? string.Empty;
                bool loop = IsLoopingClip(name);
                if (clipSettings[i].loopTime != loop || clipSettings[i].loopPose != loop)
                {
                    clipSettings[i].loopTime = loop;
                    clipSettings[i].loopPose = loop;
                    changed = true;
                }
            }

            if (changed)
            {
                importer.clipAnimations = clipSettings;
                importer.SaveAndReimport();
            }
            else
            {
                AssetDatabase.ImportAsset(ImportedFbxPath, ImportAssetOptions.ForceUpdate);
            }

            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(ImportedFbxPath);
            Animator animator = source ? source.GetComponentInChildren<Animator>(true) : null;
            if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                throw new InvalidOperationException(
                    "The Quaternius FBX did not produce a valid Humanoid Avatar. " +
                    "Do not retarget generic clips onto Ajax.");
        }

        private static string ComputeSha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                byte[] digest = sha.ComputeHash(stream);
                return BitConverter.ToString(digest).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        private static bool IsLoopingClip(string name)
        {
            return name.IndexOf("_Loop", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Pistol_Aim", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   string.Equals(name, "Sword_Idle", StringComparison.OrdinalIgnoreCase);
        }

        private static AnimatorController BuildController(AnimationClip[] clips)
        {
            AnimationClip idle = RequireClip(clips, "Idle_Loop");
            AnimationClip walk = RequireClip(clips, "Walk_Loop");
            AnimationClip run = RequireClip(clips, "Jog_Fwd_Loop");
            AnimationClip sprint = RequireClip(clips, "Sprint_Loop");
            AnimationClip crouchIdle = RequireClip(clips, "Crouch_Idle_Loop");
            AnimationClip crouchWalk = RequireClip(clips, "Crouch_Fwd_Loop");
            AnimationClip jumpStart = RequireClip(clips, "Jump_Start");
            AnimationClip jumpLoop = RequireClip(clips, "Jump_Loop");
            AnimationClip land = RequireClip(clips, "Jump_Land");
            AnimationClip hit = RequireClip(clips, "Hit_Chest");
            AnimationClip death = RequireClip(clips, "Death01");
            AnimationClip pickup = RequireClip(clips, "PickUp_Table");
            AnimationClip interact = RequireClip(clips, "Interact");
            AnimationClip aim = RequireClip(clips, "Pistol_Aim_Neutral");
            AnimationClip fire = RequireClip(clips, "Pistol_Shoot");
            AnimationClip reload = RequireClip(clips, "Pistol_Reload");
            AnimationClip roll = RequireClip(clips, "Roll");

            Directory.CreateDirectory("Assets/Animations");
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath))
                AssetDatabase.DeleteAsset(ControllerPath);

            AnimatorController controller =
                AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            AnimatorControllerLayer[] layers = controller.layers;
            if (layers.Length > 0)
            {
                layers[0].iKPass = true;
                controller.layers = layers;
            }

            controller.AddParameter("GroundSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("LocomotionPhase", AnimatorControllerParameterType.Float);

            BlendTree locomotion = new BlendTree
            {
                name = "Ajax_Locomotion_1D_PhaseSynchronized",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "GroundSpeed",
                useAutomaticThresholds = false
            };
            locomotion.AddChild(idle, 0f);
            locomotion.AddChild(walk, CharacterAnimationTuning.WalkReferenceSpeed);
            locomotion.AddChild(run, CharacterAnimationTuning.RunReferenceSpeed);
            locomotion.AddChild(sprint, CharacterAnimationTuning.SprintReferenceSpeed);
            AssetDatabase.AddObjectToAsset(locomotion, controller);

            AnimatorState locomotionState = machine.AddState("Locomotion");
            locomotionState.motion = locomotion;
            locomotionState.speed = 1f;
            locomotionState.timeParameterActive = true;
            locomotionState.timeParameter = "LocomotionPhase";

            AnimatorState idleState = AddState(machine, "Idle", idle);
            machine.defaultState = idleState;

            AddState(machine, "Walk", walk);
            AddState(machine, "Run", run);
            AddState(machine, "Sprint", sprint);
            AddState(machine, "Stalk", crouchWalk);
            AddState(machine, "Crouch", crouchIdle);
            AddState(machine, "Low", crouchIdle);
            AddState(machine, "Jump", jumpStart);
            AddState(machine, "Fall", jumpLoop);
            AddState(machine, "Land", land);
            AddState(machine, "Aim", aim);
            AddState(machine, "Fire", fire);
            AddState(machine, "Reload", reload);
            AddState(machine, "Hit", hit);
            AddState(machine, "Death", death);
            AddState(machine, "Pickup", pickup);
            AddState(machine, "Use", interact);
            AddState(machine, "Roll", roll);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AnimatorState AddState(
            AnimatorStateMachine machine, string stateName, AnimationClip clip)
        {
            if (!clip)
                throw new InvalidOperationException("Cannot create Animator state without a clip: " + stateName);
            AnimatorState state = machine.AddState(stateName);
            state.motion = clip;
            state.speed = 1f;
            return state;
        }

        private static AnimationClip RequireClip(AnimationClip[] clips, string token)
        {
            AnimationClip clip = FindClip(clips, token, false);
            if (!clip)
                throw new InvalidOperationException(
                    "Required CC0 animation clip is missing: " + token +
                    ". Found: " + string.Join(", ", clips.Select(item => item.name)));
            return clip;
        }

        private static AnimationClip RequireClipPrefix(AnimationClip[] clips, string prefix)
        {
            AnimationClip clip = FindClip(clips, prefix, true);
            if (!clip)
                throw new InvalidOperationException(
                    "Required CC0 animation clip family is missing: " + prefix);
            return clip;
        }

        private static AnimationClip FindClip(AnimationClip[] clips, string token, bool prefix)
        {
            if (clips == null || string.IsNullOrEmpty(token))
                return null;

            // Unity can expose FBX take labels as "Armature|Walk_Loop|baselayer".
            // Resolve the semantic clip label independently of the exporter prefix
            // and FBX layer suffix, while preserving deterministic tie-breaking.
            AnimationClip exact = clips
                .Where(clip => clip)
                .FirstOrDefault(clip => string.Equals(
                    SemanticClipName(clip.name), token, StringComparison.OrdinalIgnoreCase));
            if (exact)
                return exact;

            IEnumerable<AnimationClip> candidates = clips
                .Where(clip => clip && !string.IsNullOrEmpty(clip.name))
                .Where(clip =>
                {
                    string label = SemanticClipName(clip.name);
                    return prefix
                        ? label.StartsWith(token, StringComparison.OrdinalIgnoreCase)
                        : label.EndsWith(token, StringComparison.OrdinalIgnoreCase);
                });

            return candidates
                .OrderBy(clip => SemanticClipName(clip.name).Length)
                .ThenBy(clip => clip.name, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();
        }

        private static string SemanticClipName(string importedName)
        {
            if (string.IsNullOrEmpty(importedName))
                return string.Empty;

            string[] segments = importedName.Split('|');
            for (int i = segments.Length - 1; i >= 0; i--)
            {
                string segment = segments[i].Trim();
                if (segment.Length == 0 ||
                    string.Equals(segment, "baselayer", StringComparison.OrdinalIgnoreCase))
                    continue;

                return segment;
            }

            return importedName.Trim();
        }

        private static void ApplyControllerToAjaxRigged(AnimatorController controller)
        {
            GameObject prefabContents = PrefabUtility.LoadPrefabContents(AjaxRiggedPrefabPath);
            if (!prefabContents)
                throw new InvalidOperationException("Could not load the non-active AjaxRigged prefab.");

            try
            {
                Animator animator = prefabContents.GetComponentInChildren<Animator>(true);
                if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                    throw new InvalidOperationException(
                        "AjaxRigged does not yet have a validated Humanoid Avatar. " +
                        "Run the Ajax rig candidate builder again after reviewing its Humanoid report.");

                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                ActorHumanoidContactIK contactIk = animator.GetComponent<ActorHumanoidContactIK>();
                if (!contactIk)
                    contactIk = animator.gameObject.AddComponent<ActorHumanoidContactIK>();
                EditorUtility.SetDirty(animator);
                EditorUtility.SetDirty(contactIk);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(prefabContents, AjaxRiggedPrefabPath);
                if (!saved)
                    throw new InvalidOperationException("Failed to save the updated AjaxRigged source prefab.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabContents);
            }
        }
    }
}
#endif
