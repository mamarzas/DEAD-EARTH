#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using DeadEarth.Characters;
using DeadEarth.EditorTools;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DeadEarth.Editor
{
    /// <summary>Builds a separate Ajax candidate; never modifies the active Ajax prefab.</summary>
    public static class AjaxRiggedCandidateTools
    {
        private const string SourcePrefabPath = "Assets/Resources/Models/Imported/Characters/AjaxRigged.prefab";
        private const string CandidatePrefabPath = "Assets/Prefabs/Player/Candidates/AjaxRiggedCandidate.prefab";
        private const string ControllerPath = "Assets/Animations/AjaxRigged.controller";
        private const string ExistingPlayerPrefabPath = "Assets/Prefabs/Player/Ajax.prefab";

        [MenuItem("DEAD-EARTH/Characters/Build Ajax Rigged Candidate From Selected Model")]
        public static void BuildCandidate()
        {
            string modelPath = AssetDatabase.GetAssetPath(Selection.activeObject);
            if (string.IsNullOrEmpty(modelPath))
            {
                Debug.LogError("Select the imported Ajax rigged model asset in the Project window first.");
                return;
            }

            if (!EditorDestructiveOperationGuard.Confirm(
                "Build a separate Ajax rig candidate. The selected model import settings, the AjaxRigged source prefab, the candidate prefab and its generated Animator Controller may be updated. The active Ajax prefab is read-only.",
                modelPath, SourcePrefabPath, CandidatePrefabPath, ControllerPath))
                return;

            ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (importer != null && importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
            }

            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (!modelAsset)
            {
                Debug.LogError("The selected asset is not an imported GameObject model.");
                return;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(modelAsset) as GameObject;
            if (!instance) instance = UnityEngine.Object.Instantiate(modelAsset);
            GameObject playerContents = null;

            try
            {
                Animator animator = instance.GetComponentInChildren<Animator>(true);
                if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                    throw new InvalidOperationException("Ajax rig must expose a valid Humanoid Avatar. Import the rigged FBX with Animation Type = Humanoid.");

                SkinnedMeshRenderer[] skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (skins.Length == 0)
                    throw new InvalidOperationException("No SkinnedMeshRenderer was found. The candidate must have skin weights, not only a bone hierarchy.");

                int triangles = 0;
                int materialSlots = 0;
                foreach (SkinnedMeshRenderer skin in skins)
                {
                    if (!skin.sharedMesh) throw new InvalidOperationException("A skinned renderer has no mesh: " + skin.name);
                    triangles += skin.sharedMesh.triangles.Length / 3;
                    materialSlots += skin.sharedMaterials.Length;
                }

                AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(modelPath)
                    .OfType<AnimationClip>()
                    .Where(clip => clip && !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                if (clips.Length > 0)
                {
                    Directory.CreateDirectory("Assets/Animations");
                    AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
                    AnimatorStateMachine machine = controller.layers[0].stateMachine;
                    AnimatorState first = null;
                    AnimatorState idle = null;
                    foreach (AnimationClip clip in clips)
                    {
                        string stateName = CanonicalStateName(clip.name);
                        AnimatorState state = machine.AddState(stateName);
                        state.motion = clip;
                        if (first == null) first = state;
                        if (stateName == "Idle") idle = state;
                    }
                    if (idle || first) machine.defaultState = idle ? idle : first;
                    animator.runtimeAnimatorController = controller;
                }
                else if (!animator.runtimeAnimatorController)
                {
                    throw new InvalidOperationException("No imported animation clips or Animator Controller were found. Include the rigged walk clip before building the candidate.");
                }

                animator.applyRootMotion = false;
                Directory.CreateDirectory("Assets/Resources/Models/Imported/Characters");
                Directory.CreateDirectory("Assets/Prefabs/Player/Candidates");
                PrefabUtility.SaveAsPrefabAsset(instance, SourcePrefabPath);

                playerContents = PrefabUtility.LoadPrefabContents(ExistingPlayerPrefabPath);
                FieldActor actor = playerContents.GetComponent<FieldActor>();
                if (!actor) throw new InvalidOperationException("The existing Ajax prefab has no FieldActor component.");

                SerializedObject serializedActor = new SerializedObject(actor);
                SerializedProperty modelName = serializedActor.FindProperty("modelName");
                if (modelName == null) throw new InvalidOperationException("FieldActor.modelName could not be found.");
                modelName.stringValue = "AjaxRigged";
                serializedActor.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(playerContents, CandidatePrefabPath);

                Debug.Log("Ajax rigged candidate created without replacing the active prefab. " +
                    "Humanoid Avatar validated; skinned renderers=" + skins.Length +
                    ", triangles=" + triangles + ", material slots=" + materialSlots +
                    ", animation clips=" + clips.Length +
                    ". Verify all locked appearance details visually before promotion.");
                EditorUtility.DisplayDialog("Ajax candidate ready",
                    "A separate AjaxRiggedCandidate prefab was created. The active Ajax prefab and existing assets remain unchanged.\n\n" +
                    "Skinned renderers: " + skins.Length + "\nTriangles: " + triangles +
                    "\nMaterial slots: " + materialSlots + "\nAnimation clips: " + clips.Length +
                    "\n\nVisually verify the facial heart tattoo, both forearm tattoos, uniform and equipment.", "OK");
            }
            catch (Exception exception)
            {
                Debug.LogError("Ajax candidate build stopped safely: " + exception.Message);
                EditorUtility.DisplayDialog("Ajax candidate not created", exception.Message, "OK");
            }
            finally
            {
                if (playerContents) PrefabUtility.UnloadPrefabContents(playerContents);
                if (instance) UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static string CanonicalStateName(string clipName)
        {
            string name = (clipName ?? string.Empty).ToLowerInvariant();
            if (name.Contains("idle")) return "Idle";
            if (name.Contains("walk")) return "Walk";
            if (name.Contains("run")) return "Run";
            if (name.Contains("jump")) return "Jump";
            if (name.Contains("crouch") || name.Contains("stalk")) return "Crouch";
            if (name.Contains("aim")) return "Aim";
            if (name.Contains("fire") || name.Contains("shoot")) return "Fire";
            if (name.Contains("reload")) return "Reload";
            if (name.Contains("hit")) return "Hit";
            if (name.Contains("fall") || name.Contains("death")) return "Fall";
            if (name.Contains("interact") || name.Contains("use")) return "Use";
            if (name.Contains("pickup")) return "Pickup";
            return clipName;
        }
    }
}
#endif
