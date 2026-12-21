using System;
using UnityEditor;
using UnityEngine;
using DeadEarth.Characters;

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

            int built = 0, alreadyPresent = 0, waiting = 0, rejected = 0;
            foreach (CharacterArchetypeDefinition entry in catalog.entries)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(entry.prefabPath) != null)
                {
                    alreadyPresent++;
                    continue;
                }

                string folder = System.IO.Path.GetDirectoryName(entry.prefabPath)?.Replace("\\", "/");
                if (string.IsNullOrEmpty(folder) || !AssetDatabase.IsValidFolder(folder))
                {
                    waiting++;
                    Debug.LogWarning("[MODEL PENDING] " + entry.id + ": import the source model into " + folder);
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
                    PrefabUtility.SaveAsPrefabAsset(instance, entry.prefabPath);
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