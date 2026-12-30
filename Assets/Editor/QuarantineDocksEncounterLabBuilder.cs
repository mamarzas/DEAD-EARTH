using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using DeadEarth.EditorTools;

namespace DeadEarth.Editor
{
    /// <summary>
    /// Duplicates the visual-only Quarantine Docks blockout into a separate playable sandbox,
    /// authors static collision, bakes a humanoid NavMesh, and leaves campaign/build configuration untouched.
    /// </summary>
    public static class QuarantineDocksEncounterLabBuilder
    {
        private const string BlockoutScenePath = "Assets/Scenes/Chapter02_QuarantineDocks_Blockout.unity";
        private const string EncounterScenePath = "Assets/Scenes/Chapter02_QuarantineDocks_EncounterLab.unity";
        private const string NavigationAssetPath = "Assets/Scenes/QuarantineDocks_EncounterLab_NavMesh.asset";
        private const string RootName = "CH02 - QUARANTINE DOCKS - BLOCKOUT";

        [MenuItem("DEAD-EARTH/Maps/Generate Chapter 02 - Quarantine Docks Encounter Lab")]
        public static void Generate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWants())
                return;

            if (!File.Exists(BlockoutScenePath))
            {
                EditorUtility.DisplayDialog(
                    "Quarantine Docks blockout is missing",
                    "Generate the visual-only Quarantine Docks blockout first, then run this command again.\n\n" +
                    BlockoutScenePath,
                    "OK");
                return;
            }

            if (!EditorDestructiveOperationGuard.Confirm(
                "Create or replace the isolated Quarantine Docks Encounter Lab scene and its baked NavMesh asset.",
                EncounterScenePath, NavigationAssetPath))
                return;

            Scene scene = EditorSceneManager.OpenScene(BlockoutScenePath, OpenSceneMode.Single);
            GameObject rootObject = GameObject.Find(RootName);
            if (!rootObject)
            {
                EditorUtility.DisplayDialog(
                    "Blockout root not found",
                    "The scene exists, but its canonical blockout root is missing: " + RootName,
                    "OK");
                return;
            }

            try
            {
                int authoredMeshColliders = EnsureStaticMeshColliders(rootObject.transform);
                List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>(256);
                List<NavMeshBuildMarkup> markups = new List<NavMeshBuildMarkup>();
                NavMeshBuilder.CollectSources(
                    rootObject.transform, ~0,
                    NavMeshCollectGeometry.PhysicsColliders, 0,
                    markups, sources);

                if (sources.Count < 8)
                    throw new InvalidOperationException(
                        "Only " + sources.Count + " NavMesh sources were collected. Expected the floor, lanes, buildings and static cover.");

                if (NavMesh.GetSettingsCount() == 0)
                    throw new InvalidOperationException(
                        "The project has no configured NavMesh agent type. Configure the default humanoid agent before baking.");

                NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
                settings.agentRadius = 0.35f;
                settings.agentHeight = 1.87f;
                settings.agentClimb = Mathf.Min(settings.agentClimb, 0.30f);
                settings.agentSlope = Mathf.Min(settings.agentSlope, 45f);
                settings.overrideVoxelSize = true;
                settings.voxelSize = 0.10f;
                settings.overrideTileSize = true;
                settings.tileSize = 128;

                Bounds bounds = CollectColliderBounds(rootObject.transform);
                bounds.Expand(new Vector3(4f, 8f, 4f));

                NavMeshData navigation = NavMeshBuilder.BuildNavMeshData(
                    settings, sources, bounds, Vector3.zero, Quaternion.identity);
                if (!navigation)
                    throw new InvalidOperationException("Unity returned null from NavMeshBuilder.BuildNavMeshData.");

                NavMeshDataInstance probe = NavMesh.AddNavMeshData(navigation);
                if (!probe.valid)
                    throw new InvalidOperationException("The generated NavMeshData could not be activated for validation.");

                NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
                probe.Remove();
                if (triangulation.vertices == null || triangulation.vertices.Length < 3 ||
                    triangulation.indices == null || triangulation.indices.Length < 3)
                    throw new InvalidOperationException("The generated NavMesh contains no walkable triangles.");

                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(NavigationAssetPath))
                    AssetDatabase.DeleteAsset(NavigationAssetPath);
                AssetDatabase.CreateAsset(navigation, NavigationAssetPath);

                Camera[] cameras = rootObject.GetComponentsInChildren<Camera>(true);
                for (int i = 0; i < cameras.Length; i++)
                    if (cameras[i]) cameras[i].enabled = false;

                var lab = rootObject.GetComponent<DeadEarth.Encounters.QuarantineDocksEncounterLab>();
                if (!lab)
                    lab = rootObject.AddComponent<DeadEarth.Encounters.QuarantineDocksEncounterLab>();

                SerializedObject serializedLab = new SerializedObject(lab);
                SerializedProperty navigationProperty = serializedLab.FindProperty("navigationData");
                if (navigationProperty == null)
                    throw new InvalidOperationException("Encounter Lab navigationData serialization field was not found.");
                navigationProperty.objectReferenceValue = navigation;
                serializedLab.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(lab);

                if (!EditorSceneManager.SaveScene(scene, EncounterScenePath))
                    throw new IOException("Unity could not save the Encounter Lab scene: " + EncounterScenePath);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                SceneAsset asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(EncounterScenePath);
                EditorGUIUtility.PingObject(asset);
                Selection.activeObject = rootObject;

                Debug.Log(
                    "Created " + EncounterScenePath +
                    " | NavMesh vertices: " + triangulation.vertices.Length +
                    " | NavMesh triangles: " + triangulation.indices.Length / 3 +
                    " | static MeshColliders added: " + authoredMeshColliders +
                    ". The original blockout scene, campaign mission catalog and Build Settings were not modified.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog(
                    "Encounter Lab generation failed",
                    exception.Message + "\n\nThe original visual blockout file was not overwritten.",
                    "OK");
            }
        }

        private static int EnsureStaticMeshColliders(Transform root)
        {
            int added = 0;
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter filter = filters[i];
                if (!filter || !filter.sharedMesh || filter.GetComponent<Collider>())
                    continue;

                MeshCollider collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                added++;
            }
            return added;
        }

        private static Bounds CollectColliderBounds(Transform root)
        {
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            bool hasBounds = false;
            Bounds bounds = new Bounds(root.position, Vector3.one);
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider collider = colliders[i];
                if (!collider || !collider.enabled || collider.isTrigger)
                    continue;

                if (!hasBounds)
                {
                    bounds = collider.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(collider.bounds);
                }
            }

            if (!hasBounds)
                throw new InvalidOperationException("No enabled, non-trigger static colliders were found for NavMesh baking.");
            return bounds;
        }
    }
}
