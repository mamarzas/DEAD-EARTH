using System;
using UnityEditor;
using UnityEngine;
using DeadEarth.Characters;
using DeadEarth.EditorTools;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Creates only missing prefab wrappers around already-imported, valid
    /// Humanoid model assets. It never overwrites a prefab or edits source meshes.
    /// </summary>
    public static class CharacterModelPrefabBuilder
    {
        [MenuItem("DEAD-EARTH/Characters/Build Missing Prefabs From Imported Models")]
        public static void BuildMissingPrefabs()
        {
            CharacterArchetypeCatalogData catalog = CharacterArchetypeCatalog.Load();
            var errors = CharacterArchetypeCatalog.Validate(catalog);
            if (errors.Count > 0)
            {
                foreach (string error in errors) Debug.LogError("[Character catalog] " + error);
                EditorUtility.DisplayDialog("Character prefab import", "Catalog validation failed. See Console.", "Close");
                return;
            }

            var missingPrefabPaths = new System.Collections.Generic.List<string>();
            foreach (CharacterArchetypeDefinition entry in catalog.entries)
                if (AssetDatabase.LoadAssetAtPath<GameObject>(entry.prefabPath) == null)
                    missingPrefabPaths.Add(entry.prefabPath);

            if (missingPrefabPaths.Count > 0 &&
                !EditorDestructiveOperationGuard.Confirm(
                    "Create only missing Humanoid character prefab wrappers from already-imported models. Existing prefab wrappers and source meshes are preserved.",
                    missingPrefabPaths.ToArray()))
                return;

            int built = 0, alreadyPresent = 0, waiting = 0, rejected = 0;
            foreach (CharacterArchetypeDefinition entry in catalog.entries)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(entry.prefabPath) != null)
                {
                    alreadyPresent++;
                    continue;
                }

                string folder = System.IO.Path.GetDirectoryName(entry.prefabPath)?.Replace("\\", "/");
                if (string.IsNullOrEmpty(folder) || !EnsureAssetFolder(folder))
                {
                    waiting++;
                    Debug.LogWarning("[MODEL PENDING] " + entry.id + ": could not prepare source folder " + folder);
                    continue;
                }

                GameObject source = FindSourceModel(folder, entry);
                if (source == null)
                {
                    waiting++;
                    Debug.LogWarning("[MODEL PENDING] " + entry.id + ": no model named " +
                                     entry.id + " or " + entry.baseModelKey + " in " + folder);
                    continue;
                }

                string rejection;
                if (!IsEligible(source, out rejection))
                {
                    rejected++;
                    Debug.LogError("[MODEL REJECTED] " + entry.id + ": " + rejection);
                    continue;
                }

                GameObject instance = null;
                try
                {
                    instance = UnityEngine.Object.Instantiate(source);
                    instance.name = entry.id;

                    // Only explicitly named skin/flesh/epidermis slots are upgraded.
                    // Gear, cloth, hair, eyes and all other source materials remain as imported.
                    int skinMaterialsUpgraded =
                        CharacterSkinSurfaceAssetBuilder.ApplyRecognizedSkinMaterials(instance);
                    if (skinMaterialsUpgraded > 0)
                        Debug.Log("[SKIN SSS] " + entry.id + ": " +
                            skinMaterialsUpgraded + " explicit skin material slot(s) use generated URP SSS variants.");

                    GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(instance, entry.prefabPath);
                    if (savedPrefab == null)
                        throw new InvalidOperationException("Unity did not create the prefab asset.");
                    AssetDatabase.ImportAsset(entry.prefabPath);
                    built++;
                    Debug.Log("[PREFAB BUILT] " + entry.id + " <- " + AssetDatabase.GetAssetPath(source));
                }
                catch (Exception exception)
                {
                    rejected++;
                    Debug.LogError("[PREFAB FAILED] " + entry.id + ": " + exception.Message);
                }
                finally
                {
                    if (instance != null) UnityEngine.Object.DestroyImmediate(instance);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("DEAD-EARTH prefab import batch: " + built + " built, " +
                      alreadyPresent + " preserved, " + waiting + " waiting for source models, " +
                      rejected + " rejected.");
            EditorUtility.DisplayDialog(
                "Character prefab import",
                "New prefabs: " + built +
                "\nExisting prefabs preserved: " + alreadyPresent +
                "\nWaiting for source models: " + waiting +
                "\nRejected: " + rejected +
                "\n\nRun the Model Compatibility Audit after import.",
                "Close");
        }

        static bool EnsureAssetFolder(string folder)
        {
            string[] parts = folder.Split('/');
            if (parts.Length == 0 || parts[0] != "Assets") return false;
            string current = "Assets";
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    if (string.IsNullOrWhiteSpace(AssetDatabase.CreateFolder(current, parts[i])))
                        return false;
                }
                current = next;
            }
            return AssetDatabase.IsValidFolder(current);
        }

        static GameObject FindSourceModel(string folder, CharacterArchetypeDefinition entry)
        {
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (!string.Equals(name, entry.id, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(name, entry.baseModelKey, StringComparison.OrdinalIgnoreCase))
                    continue;
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model != null) return model;
            }
            return null;
        }

        static bool IsEligible(GameObject source, out string reason)
        {
            Animator animator = source.GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                reason = "Animator component is missing.";
                return false;
            }
            if (animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
            {
                reason = "Animator Avatar is not a valid Humanoid Avatar.";
                return false;
            }

            foreach (HumanBodyBones bone in new[]
            {
                HumanBodyBones.Hips, HumanBodyBones.Head,
                HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm,
                HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
                HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
                HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot
            })
            {
                if (animator.GetBoneTransform(bone) == null)
                {
                    reason = "Required Humanoid bone is not mapped: " + bone;
                    return false;
                }
            }

            string sourcePath = AssetDatabase.GetAssetPath(source);
            ModelImporter importer = AssetImporter.GetAtPath(sourcePath) as ModelImporter;
            if (importer != null)
            {
                if (importer.animationType != ModelImporterAnimationType.Human)
                {
                    reason = "ModelImporter animation type is not Humanoid.";
                    return false;
                }
                if (importer.meshCompression != ModelImporterMeshCompression.Off)
                {
                    reason = "Mesh compression is enabled; full-geometry preservation requires Off.";
                    return false;
                }
                if (importer.globalScale <= 0.0001f)
                {
                    reason = "ModelImporter globalScale is zero or negative.";
                    return false;
                }
            }

            SkinnedMeshRenderer[] renderers = source.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length == 0)
            {
                reason = "No SkinnedMeshRenderer exists.";
                return false;
            }

            foreach (SkinnedMeshRenderer renderer in renderers)
            {
                if (renderer.sharedMesh == null || renderer.bones == null ||
                    renderer.bones.Length == 0 || renderer.sharedMesh.bindposes == null ||
                    renderer.sharedMesh.bindposes.Length == 0)
                {
                    reason = "A skinned mesh is missing geometry, bone references or bind poses.";
                    return false;
                }
                if (renderer.sharedMesh.bindposes.Length != renderer.bones.Length)
                {
                    reason = "A skinned mesh has a bind-pose/bone-count mismatch.";
                    return false;
                }
                if (!renderer.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))
                {
                    reason = "A skinned mesh is missing UV0.";
                    return false;
                }
                if (renderer.sharedMaterials.Length < renderer.sharedMesh.subMeshCount)
                {
                    reason = "A skinned mesh has fewer material slots than submeshes.";
                    return false;
                }
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null || material.shader == null)
                    {
                        reason = "A skinned mesh has an empty material slot or missing shader.";
                        return false;
                    }
                }
            }

            reason = string.Empty;
            return true;
        }
    }
}