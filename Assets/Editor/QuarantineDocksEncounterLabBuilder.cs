using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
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

        private const string GenerationReportPath = "Library/DEAD-EARTH/Reports/QuarantineDocksEncounterLabGeneration.json";
        private const string StandaloneOutputPath = "build/QuarantineDocksEncounterLab/DEAD-EARTH-QuarantineDocks-EncounterLab";

        [Serializable]
        private sealed class RouteValidationSummary
        {
            public string scenarioId;
            public int navMeshVertices;
            public int navMeshTriangles;
            public int validatedRouteCount;
            public float longestRouteMeters;
        }

        [Serializable]
        private sealed class GenerationReport
        {
            public int schemaVersion = 1;
            public string generatedAtUtc;
            public string unityVersion;
            public string scenarioId;
            public string encounterScenePath;
            public string navigationAssetPath;
            public string blockoutSha256Before;
            public string blockoutSha256After;
            public int authoredMeshColliders;
            public int collectedNavMeshSources;
            public int navMeshVertices;
            public int navMeshTriangles;
            public int validatedRouteCount;
            public float longestRouteMeters;
            public int sceneMeshColliderCount;
            public bool blockoutUnchanged;
            public bool buildSettingsUnchanged;
            public bool encounterExcludedFromBuildSettings;
        }

        [MenuItem("DEAD-EARTH/Maps/Generate Chapter 02 - Quarantine Docks Encounter Lab")]
        public static void Generate()
        {
            GenerateInternal(batchMode: false);
        }

        /// <summary>
        /// CI-only generation path. It refuses to overwrite an existing output, requires two
        /// explicit command-line authorizations, validates every scenario route against the
        /// baked NavMesh, saves the isolated scene, builds a standalone smoke player and exits
        /// with a real process code so editor failures cannot be reported as a successful job.
        /// </summary>
        public static void GenerateForCIAndBuild()
        {
            if (!Application.isBatchMode)
            {
                Debug.LogError("GenerateForCIAndBuild is CI-only and requires Unity batch mode.");
                EditorApplication.Exit(1);
                return;
            }

            try
            {
                if (!HasCommandLineFlag("-deadEarthGenerateQuarantineDocksBlockout") ||
                    !HasCommandLineFlag("-deadEarthGenerateQuarantineDocksLab") ||
                    !HasCommandLineFlag("-deadEarthAllowDestructiveEditorOperations"))
                    throw new BuildFailedException(
                        "Quarantine Docks generation requires the blockout, Encounter Lab and destructive-operation customParameters flags.");

                Environment.SetEnvironmentVariable(
                    "DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS", "1");

                // Create the canonical visual source scene only when it is absent. Existing
                // authored/committed blockout data is never replaced by this workflow.
                if (!File.Exists(BlockoutScenePath))
                    QuarantineDocksBlockoutBuilder.GenerateForCI();

                GenerateInternal(batchMode: true);
                BuildStandaloneEncounterSmokePlayer();
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private static bool HasCommandLineFlag(string flag)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length; i++)
                if (string.Equals(arguments[i], flag, StringComparison.Ordinal))
                    return true;
            return false;
        }

        private static void GenerateInternal(bool batchMode)
        {
            try
            {
                if (!batchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWants())
                    return;

                if (!File.Exists(BlockoutScenePath))
                    throw new FileNotFoundException(
                        "Generate the canonical visual-only Quarantine Docks blockout before the Encounter Lab.",
                        BlockoutScenePath);

                if (batchMode &&
                    (File.Exists(EncounterScenePath) || File.Exists(NavigationAssetPath) ||
                     File.Exists(EncounterScenePath + ".meta") || File.Exists(NavigationAssetPath + ".meta")))
                    throw new BuildFailedException(
                        "CI Encounter Lab generation is create-only. One or more output files already exist; use a fresh feature branch.");

                if (!EditorDestructiveOperationGuard.Confirm(
                    "Create the isolated Quarantine Docks Encounter Lab scene and its baked NavMesh. " +
                    "The original blockout, campaign scene list and mission catalog remain unchanged.",
                    EncounterScenePath, NavigationAssetPath))
                {
                    if (batchMode)
                        throw new BuildFailedException("The explicit Editor safety authorization was not accepted.");
                    return;
                }

                string blockoutShaBefore = ComputeSha256(BlockoutScenePath);
                string buildSettingsBefore = GetBuildSettingsSignature();
                Scene scene = EditorSceneManager.OpenScene(BlockoutScenePath, OpenSceneMode.Single);
                GameObject rootObject = GameObject.Find(RootName);
                if (!rootObject)
                    throw new InvalidOperationException(
                        "The canonical visual blockout root is missing: " + RootName);

                int authoredMeshColliders = EnsureStaticMeshColliders(rootObject.transform);
                List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>(256);
                List<NavMeshBuildMarkup> markups = new List<NavMeshBuildMarkup>();
                NavMeshBuilder.CollectSources(
                    rootObject.transform, ~0,
                    NavMeshCollectGeometry.PhysicsColliders, 0,
                    markups, sources);

                if (sources.Count < 8)
                    throw new InvalidOperationException(
                        "Only " + sources.Count + " NavMesh sources were collected. " +
                        "Expected floor, lanes, buildings and static cover.");

                if (NavMesh.GetSettingsCount() == 0)
                    throw new InvalidOperationException(
                        "The project has no configured NavMesh agent type. Configure the humanoid agent before baking.");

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

                RouteValidationSummary routeSummary = ValidateScenarioRoutes(navigation);
                if (routeSummary.navMeshTriangles <= 0 ||
                    routeSummary.validatedRouteCount < 3)
                    throw new InvalidOperationException(
                        "The generated NavMesh did not pass the minimum route/triangle acceptance contract.");

                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(NavigationAssetPath))
                {
                    if (batchMode)
                        throw new BuildFailedException(
                            "The navigation asset appeared during a create-only CI operation.");
                    if (!AssetDatabase.DeleteAsset(NavigationAssetPath))
                        throw new IOException("Unity could not replace the previous Encounter Lab NavMesh asset.");
                }

                AssetDatabase.CreateAsset(navigation, NavigationAssetPath);

                Camera[] cameras = rootObject.GetComponentsInChildren<Camera>(true);
                for (int i = 0; i < cameras.Length; i++)
                    if (cameras[i]) cameras[i].enabled = false;

                DeadEarth.Encounters.QuarantineDocksEncounterLab lab =
                    rootObject.GetComponent<DeadEarth.Encounters.QuarantineDocksEncounterLab>();
                if (!lab)
                    lab = rootObject.AddComponent<DeadEarth.Encounters.QuarantineDocksEncounterLab>();

                SerializedObject serializedLab = new SerializedObject(lab);
                SerializedProperty navigationProperty = serializedLab.FindProperty("navigationData");
                if (navigationProperty == null)
                    throw new InvalidOperationException(
                        "Encounter Lab navigationData serialization field was not found.");
                navigationProperty.objectReferenceValue = navigation;
                serializedLab.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(lab);

                if (!EditorSceneManager.SaveScene(scene, EncounterScenePath))
                    throw new IOException("Unity could not save the Encounter Lab scene: " + EncounterScenePath);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                SceneAsset sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(EncounterScenePath);
                NavMeshData navigationAsset = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavigationAssetPath);
                if (!sceneAsset || !navigationAsset ||
                    !File.Exists(EncounterScenePath) || !File.Exists(NavigationAssetPath) ||
                    !File.Exists(EncounterScenePath + ".meta") ||
                    !File.Exists(NavigationAssetPath + ".meta"))
                    throw new InvalidOperationException(
                        "Unity did not serialize the scene, NavMeshData and their generated .meta sidecars.");

                Scene verificationScene =
                    EditorSceneManager.OpenScene(EncounterScenePath, OpenSceneMode.Single);
                GameObject verifiedRoot = GameObject.Find(RootName);
                if (!verificationScene.IsValid() || !verificationScene.isLoaded || !verifiedRoot)
                    throw new InvalidOperationException("The generated Encounter Lab scene could not be reopened.");

                DeadEarth.Encounters.QuarantineDocksEncounterLab verifiedLab =
                    verifiedRoot.GetComponent<DeadEarth.Encounters.QuarantineDocksEncounterLab>();
                if (!verifiedLab)
                    throw new InvalidOperationException("The saved scene lost its QuarantineDocksEncounterLab component.");

                SerializedObject verifiedSerializedLab = new SerializedObject(verifiedLab);
                SerializedProperty verifiedNavigation =
                    verifiedSerializedLab.FindProperty("navigationData");
                if (verifiedNavigation == null ||
                    verifiedNavigation.objectReferenceValue != navigationAsset)
                    throw new InvalidOperationException(
                        "The saved Encounter Lab component does not reference its generated NavMeshData asset.");

                MeshCollider[] sceneColliders = verifiedRoot.GetComponentsInChildren<MeshCollider>(true);
                if (sceneColliders == null || sceneColliders.Length < 1)
                    throw new InvalidOperationException(
                        "The saved Encounter Lab scene does not contain any static MeshCollider coverage.");

                string blockoutShaAfter = ComputeSha256(BlockoutScenePath);
                string buildSettingsAfter = GetBuildSettingsSignature();
                bool buildSettingsUnchanged = string.Equals(
                    buildSettingsBefore, buildSettingsAfter, StringComparison.Ordinal);
                bool encounterExcludedFromBuildSettings =
                    !IsSceneListedInBuildSettings(EncounterScenePath);

                if (!string.Equals(blockoutShaBefore, blockoutShaAfter, StringComparison.Ordinal))
                    throw new InvalidOperationException("The original visual blockout changed during Encounter Lab generation.");
                if (!buildSettingsUnchanged)
                    throw new InvalidOperationException("Editor Build Settings changed during Encounter Lab generation.");
                if (!encounterExcludedFromBuildSettings)
                    throw new InvalidOperationException("The Encounter Lab must remain outside campaign/player Build Settings.");

                var report = new GenerationReport
                {
                    generatedAtUtc = DateTime.UtcNow.ToString("O"),
                    unityVersion = Application.unityVersion,
                    scenarioId = routeSummary.scenarioId,
                    encounterScenePath = EncounterScenePath,
                    navigationAssetPath = NavigationAssetPath,
                    blockoutSha256Before = blockoutShaBefore,
                    blockoutSha256After = blockoutShaAfter,
                    authoredMeshColliders = authoredMeshColliders,
                    collectedNavMeshSources = sources.Count,
                    navMeshVertices = routeSummary.navMeshVertices,
                    navMeshTriangles = routeSummary.navMeshTriangles,
                    validatedRouteCount = routeSummary.validatedRouteCount,
                    longestRouteMeters = routeSummary.longestRouteMeters,
                    sceneMeshColliderCount = sceneColliders.Length,
                    blockoutUnchanged = true,
                    buildSettingsUnchanged = buildSettingsUnchanged,
                    encounterExcludedFromBuildSettings = encounterExcludedFromBuildSettings
                };

                string reportDirectory = Path.GetDirectoryName(GenerationReportPath);
                if (string.IsNullOrEmpty(reportDirectory))
                    throw new InvalidOperationException("Encounter Lab generation report directory is invalid.");
                Directory.CreateDirectory(reportDirectory);
                File.WriteAllText(
                    GenerationReportPath,
                    JsonUtility.ToJson(report, true) + Environment.NewLine,
                    Encoding.UTF8);

                Debug.Log(
                    "Created " + EncounterScenePath +
                    " | NavMesh vertices: " + report.navMeshVertices +
                    " | NavMesh triangles: " + report.navMeshTriangles +
                    " | complete routes: " + report.validatedRouteCount +
                    " | longest route: " + report.longestRouteMeters.ToString("F2") + " m" +
                    " | static MeshColliders: " + report.sceneMeshColliderCount +
                    " | NavMesh sources: " + report.collectedNavMeshSources +
                    " | blockout unchanged | Build Settings unchanged | isolated from campaign.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (batchMode)
                    throw;

                EditorUtility.DisplayDialog(
                    "Encounter Lab generation failed",
                    exception.Message + "\n\nThe original visual blockout file was not overwritten.",
                    "OK");
            }
        }

        private static RouteValidationSummary ValidateScenarioRoutes(NavMeshData navigation)
        {
            TextAsset scenarioAsset = Resources.Load<TextAsset>("Encounters/QuarantineDocksEncounterLab");
            if (!scenarioAsset)
                throw new FileNotFoundException(
                    "Missing Resources/Encounters/QuarantineDocksEncounterLab.json.");

            DeadEarth.Encounters.QuarantineDocksEncounterScenario scenario =
                DeadEarth.Encounters.QuarantineDocksEncounterScenario.Parse(scenarioAsset.text);
            string scenarioError = scenario.Validate();
            if (!string.IsNullOrEmpty(scenarioError))
                throw new InvalidOperationException("Encounter scenario validation failed: " + scenarioError);

            NavMeshDataInstance probe = NavMesh.AddNavMeshData(navigation);
            try
            {
                if (!probe.valid)
                    throw new InvalidOperationException("The generated NavMeshData could not be activated for route validation.");

                NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
                if (triangulation.vertices == null || triangulation.vertices.Length < 3 ||
                    triangulation.indices == null || triangulation.indices.Length < 3)
                    throw new InvalidOperationException("The generated NavMesh contains no walkable triangles.");

                var summary = new RouteValidationSummary
                {
                    scenarioId = scenario.scenarioId,
                    navMeshVertices = triangulation.vertices.Length,
                    navMeshTriangles = triangulation.indices.Length / 3
                };

                ValidateCompleteRoute(
                    scenario.playerSpawn.Position, scenario.signalRelay.Position,
                    "Insertion to signal relay", summary);
                ValidateCompleteRoute(
                    scenario.signalRelay.Position, scenario.detainee.Position,
                    "Signal relay to detainee", summary);
                ValidateCompleteRoute(
                    scenario.detainee.Position, scenario.extraction.Position,
                    "Detainee to extraction", summary);

                for (int waveIndex = 0; waveIndex < scenario.waves.Length; waveIndex++)
                {
                    DeadEarth.Encounters.QuarantineDocksEncounterWave wave = scenario.waves[waveIndex];
                    for (int hostileIndex = 0; hostileIndex < wave.hostiles.Length; hostileIndex++)
                    {
                        DeadEarth.Encounters.QuarantineDocksEncounterHostileSpawn hostile =
                            wave.hostiles[hostileIndex];
                        string label = wave.id + "/" + hostile.patrolId + " patrol";
                        ValidateCompleteRoute(
                            hostile.spawn.Position, hostile.patrolEnd.Position, label, summary);
                    }
                }

                return summary;
            }
            finally
            {
                if (probe.valid)
                    probe.Remove();
            }
        }

        private static void ValidateCompleteRoute(
            Vector3 requestedStart,
            Vector3 requestedEnd,
            string routeName,
            RouteValidationSummary summary)
        {
            if (!NavMesh.SamplePosition(requestedStart, out NavMeshHit start, 4f, NavMesh.AllAreas))
                throw new InvalidOperationException(routeName + " start is outside the baked NavMesh.");
            if (!NavMesh.SamplePosition(requestedEnd, out NavMeshHit end, 4f, NavMesh.AllAreas))
                throw new InvalidOperationException(routeName + " end is outside the baked NavMesh.");

            NavMeshPath path = new NavMeshPath();
            if (!NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete ||
                path.corners == null || path.corners.Length < 2)
                throw new InvalidOperationException(routeName + " is disconnected in the baked NavMesh.");

            float length = 0f;
            for (int i = 1; i < path.corners.Length; i++)
                length += Vector3.Distance(path.corners[i - 1], path.corners[i]);

            if (float.IsNaN(length) || float.IsInfinity(length) || length <= 0.01f)
                throw new InvalidOperationException(routeName + " produced an invalid path length.");

            summary.validatedRouteCount++;
            summary.longestRouteMeters = Mathf.Max(summary.longestRouteMeters, length);
        }

        private static bool IsSceneListedInBuildSettings(string scenePath)
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes ??
                new EditorBuildSettingsScene[0];
            for (int i = 0; i < scenes.Length; i++)
                if (scenes[i] != null &&
                    string.Equals(scenes[i].path, scenePath, StringComparison.Ordinal))
                    return true;
            return false;
        }

        private static string GetBuildSettingsSignature()
        {
            var builder = new StringBuilder();
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes ??
                new EditorBuildSettingsScene[0];
            for (int i = 0; i < scenes.Length; i++)
            {
                EditorBuildSettingsScene scene = scenes[i];
                if (scene == null) continue;
                builder.Append(scene.path).Append('|')
                    .Append(scene.enabled ? "1" : "0").Append('\n');
            }
            return builder.ToString();
        }

        private static string ComputeSha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] digest = sha.ComputeHash(File.ReadAllBytes(path));
                return BitConverter.ToString(digest).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        private static void BuildStandaloneEncounterSmokePlayer()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StandaloneOutputPath));
            BuildReport build = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { EncounterScenePath },
                locationPathName = StandaloneOutputPath,
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.Development | BuildOptions.DetailedBuildReport
            });

            if (build == null || build.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException(
                    "Isolated Quarantine Docks Linux smoke player failed: " +
                    (build != null ? build.summary.result.ToString() : "no BuildReport"));

            Debug.Log(
                "Isolated Quarantine Docks smoke player built: " +
                build.summary.totalSize + " bytes; scenes: " + EncounterScenePath);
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
