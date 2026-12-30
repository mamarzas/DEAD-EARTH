using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using DeadEarth.EditorTools;

namespace DeadEarth.Editor
{
    /// <summary>
    /// Creates a visual-only Chapter 02 blockout from the checked-in CC0 kit.
    /// This is deliberately separate from the playable Chapter 01 scene and build settings.
    /// </summary>
    public static class QuarantineDocksBlockoutBuilder
    {
        const string OutputScene = "Assets/Scenes/Chapter02_QuarantineDocks_Blockout.unity";
        const string MaterialFolder = "Assets/GameArt/CC0ShooterLibrary/MapPreviewMaterials";

        static readonly string[] RequiredModels =
        {
            "Assets/GameArt/CC0ShooterLibrary/Environment/Industrial/k-city-industrial-building-a.glb",
            "Assets/GameArt/CC0ShooterLibrary/Environment/Industrial/k-city-industrial-building-e.glb",
            "Assets/GameArt/CC0ShooterLibrary/Environment/Industrial/k-city-industrial-chimney-large.glb",
            "Assets/GameArt/CC0ShooterLibrary/Environment/Industrial/k-city-industrial-detail-tank.glb",
            "Assets/GameArt/CC0ShooterLibrary/Environment/Industrial/k-factory-catwalk-straight.glb",
            "Assets/GameArt/CC0ShooterLibrary/Environment/Industrial/k-factory-catwalk-stairs.glb",
            "Assets/GameArt/CC0ShooterLibrary/Environment/Roads/k-city-roads-construction-barrier.glb",
            "Assets/GameArt/CC0ShooterLibrary/Environment/Roads/k-city-roads-road-straight-barrier.glb",
            "Assets/GameArt/CC0ShooterLibrary/Environment/Cover/k-building-barricade-doorway-a.glb",
            "Assets/GameArt/CC0ShooterLibrary/Environment/Cover/k-building-barricade-window-a.glb",
            "Assets/GameArt/CC0ShooterLibrary/Environment/Vehicles/k-car-delivery-flat.glb",
            "Assets/GameArt/CC0ShooterLibrary/Environment/Vehicles/k-car-ambulance.glb"
        };

        private static bool strictBatchGeneration;
        private static int placedModelCount;
        private static readonly string[] ExpectedPlacedModelNames =
        {
            "South construction barrier",
            "Road barricade left",
            "Road barricade right",
            "Abandoned delivery van",
            "Damaged ambulance",
            "Barricaded service doorway",
            "Barricaded warehouse window",
            "West processing warehouse",
            "East processing warehouse",
            "Industrial chimney",
            "Fuel tank",
            "Upper catwalk A",
            "Upper catwalk B",
            "Catwalk access stairs",
            "Catwalk north stairs"
        };
        private static readonly string[] ExpectedMaterialNames =
        {
            "Blockout_Ground", "Blockout_Asphalt", "Blockout_Concrete", "Blockout_Cargo",
            "Blockout_Water", "Blockout_Insertion", "Blockout_Objective", "Blockout_Extraction"
        };

        [MenuItem("DEAD-EARTH/Maps/Generate Chapter 02 - Quarantine Docks Blockout")]
        public static void Generate()
        {
            GenerateInternal(batchMode: false);
        }

        /// <summary>
        /// Called only from the isolated Encounter Lab batch workflow. Does not exit Unity;
        /// the caller continues into NavMesh generation and the standalone smoke build.
        /// The scene/material outputs are create-only in batch mode.
        /// </summary>
        public static void GenerateForCI()
        {
            if (!Application.isBatchMode)
                throw new BuildFailedException("QuarantineDocksBlockoutBuilder.GenerateForCI requires Unity batch mode.");

            string[] arguments = Environment.GetCommandLineArgs();
            if (Array.IndexOf(arguments, "-deadEarthGenerateQuarantineDocksBlockout") < 0 ||
                Array.IndexOf(arguments, "-deadEarthAllowDestructiveEditorOperations") < 0)
                throw new BuildFailedException(
                    "Blockout batch generation requires explicit -deadEarthGenerateQuarantineDocksBlockout and -deadEarthAllowDestructiveEditorOperations flags.");

            Environment.SetEnvironmentVariable(
                "DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS", "1");
            GenerateInternal(batchMode: true);
        }

        private static void GenerateInternal(bool batchMode)
        {
            bool previousStrict = strictBatchGeneration;
            strictBatchGeneration = batchMode;
            placedModelCount = 0;
            try
            {
                if (!batchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;

                if (batchMode)
                {
                    if (File.Exists(OutputScene) || File.Exists(OutputScene + ".meta"))
                        throw new BuildFailedException(
                            "Quarantine Docks blockout generation is create-only in CI. Existing scene output will not be overwritten.");

                    for (int i = 0; i < ExpectedMaterialNames.Length; i++)
                    {
                        string materialPath = MaterialFolder + "/" + ExpectedMaterialNames[i] + ".mat";
                        if (File.Exists(materialPath) || File.Exists(materialPath + ".meta"))
                            throw new BuildFailedException(
                                "Quarantine Docks blockout material already exists; CI will not overwrite: " + materialPath);
                    }
                }

                if (!EditorDestructiveOperationGuard.Confirm(
                    "Generate the Chapter 02 visual-only Quarantine Docks blockout. The output scene and preview materials may be created/replaced.",
                    OutputScene, MaterialFolder))
                {
                    if (batchMode)
                        throw new BuildFailedException("The blockout generation safety authorization was not accepted.");
                    return;
                }

                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                for (int i = 0; i < RequiredModels.Length; i++)
                {
                    string path = RequiredModels[i];
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(path))
                        continue;

                    string message =
                        "Unity has not imported this canonical GLB model yet: " + path +
                        ". Verify glTFast package resolution and importer completion.";
                    if (batchMode)
                        throw new BuildFailedException(message);

                    EditorUtility.DisplayDialog(
                        "GLB import is not ready",
                        message + "\n\nWait for importing to finish, then run this menu command again.",
                        "OK");
                    return;
                }

                string buildSettingsBefore = GetBuildSettingsSignature();
                EnsureMaterialFolder();
                Material ground = MakeMaterial("Blockout_Ground", new Color(0.19f, 0.23f, 0.18f));
                Material asphalt = MakeMaterial("Blockout_Asphalt", new Color(0.105f, 0.12f, 0.13f));
                Material concrete = MakeMaterial("Blockout_Concrete", new Color(0.36f, 0.38f, 0.37f));
                Material container = MakeMaterial("Blockout_Cargo", new Color(0.34f, 0.24f, 0.16f));
                Material water = MakeMaterial("Blockout_Water", new Color(0.06f, 0.2f, 0.25f));
                Material insertion = MakeMaterial("Blockout_Insertion", new Color(0.12f, 0.45f, 0.8f));
                Material objective = MakeMaterial("Blockout_Objective", new Color(0.95f, 0.48f, 0.08f));
                Material extraction = MakeMaterial("Blockout_Extraction", new Color(0.12f, 0.72f, 0.72f));

                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                GameObject rootObject = new GameObject("CH02 - QUARANTINE DOCKS - BLOCKOUT");
                Transform root = rootObject.transform;

                // Ground plane and primary movement lanes.
                Cube("Ground | 220 x 180 m", root, new Vector3(0f, -0.3f, 0f),
                    new Vector3(220f, 0.6f, 180f), ground);
                Cube("Exposed main road", root, new Vector3(0f, 0.035f, -20f),
                    new Vector3(12f, 0.07f, 122f), asphalt);
                Cube("Covered west service lane", root, new Vector3(-62f, 0.04f, 10f),
                    new Vector3(8f, 0.08f, 110f), asphalt);
                Cube("Central yard cross-lane", root, new Vector3(0f, 0.04f, 9f),
                    new Vector3(118f, 0.08f, 9f), asphalt);
                Cube("North flood channel", root, new Vector3(0f, -0.05f, 81f),
                    new Vector3(220f, 0.1f, 16f), water);

                // Outer boundary walls make the blockout footprint easy to read.
                Cube("Boundary west", root, new Vector3(-109f, 2f, 0f),
                    new Vector3(2f, 4f, 180f), concrete);
                Cube("Boundary east", root, new Vector3(109f, 2f, 0f),
                    new Vector3(2f, 4f, 180f), concrete);
                Cube("Boundary south", root, new Vector3(0f, 2f, -89f),
                    new Vector3(220f, 4f, 2f), concrete);

                // South: insertion checkpoint and cargo/vehicle yard.
                Cube("Checkpoint cover A", root, new Vector3(-10f, 0.9f, -55f),
                    new Vector3(5f, 1.8f, 2.2f), concrete);
                Cube("Checkpoint cover B", root, new Vector3(10f, 0.9f, -55f),
                    new Vector3(5f, 1.8f, 2.2f), concrete);
                Place(root, RequiredModels[6], "South construction barrier",
                    new Vector3(-2f, 0f, -47f), 90f, Vector3.one * 1.6f);
                Place(root, RequiredModels[7], "Road barricade left",
                    new Vector3(-9f, 0f, -44f), 0f, Vector3.one * 1.35f);
                Place(root, RequiredModels[7], "Road barricade right",
                    new Vector3(9f, 0f, -44f), 180f, Vector3.one * 1.35f);
                Place(root, RequiredModels[10], "Abandoned delivery van",
                    new Vector3(-23f, 0f, -30f), 28f, Vector3.one);
                Place(root, RequiredModels[11], "Damaged ambulance",
                    new Vector3(22f, 0f, -23f), -34f, Vector3.one);

                // Cargo cover rows create short, readable sight lines.
                Cube("Cargo container A", root, new Vector3(-28f, 1.4f, -8f),
                    new Vector3(12f, 2.8f, 4f), container);
                Cube("Cargo container B", root, new Vector3(-12f, 1.4f, -8f),
                    new Vector3(12f, 2.8f, 4f), concrete);
                Cube("Cargo container C", root, new Vector3(23f, 1.4f, -13f),
                    new Vector3(12f, 2.8f, 4f), container);
                Cube("Cargo container D", root, new Vector3(40f, 1.4f, -13f),
                    new Vector3(12f, 2.8f, 4f), concrete);
                Place(root, RequiredModels[8], "Barricaded service doorway",
                    new Vector3(-51f, 0f, 7f), 90f, Vector3.one * 2.3f);
                Place(root, RequiredModels[9], "Barricaded warehouse window",
                    new Vector3(54f, 0f, 8f), -90f, Vector3.one * 2.3f);

                // Processing block: industrial silhouettes frame the main objective space.
                Place(root, RequiredModels[0], "West processing warehouse",
                    new Vector3(-36f, 0f, 28f), 90f, Vector3.one * 5.2f);
                Place(root, RequiredModels[1], "East processing warehouse",
                    new Vector3(36f, 0f, 27f), -90f, Vector3.one * 5.2f);
                Place(root, RequiredModels[2], "Industrial chimney",
                    new Vector3(51f, 0f, 43f), 0f, Vector3.one * 3.5f);
                Place(root, RequiredModels[3], "Fuel tank",
                    new Vector3(-8f, 0f, 35f), 0f, Vector3.one * 2.5f);

                // East elevated lane: a high-risk flank, not yet NavMesh-baked.
                Place(root, RequiredModels[4], "Upper catwalk A",
                    new Vector3(66f, 4f, 4f), 90f, Vector3.one * 3f);
                Place(root, RequiredModels[4], "Upper catwalk B",
                    new Vector3(66f, 4f, 22f), 90f, Vector3.one * 3f);
                Place(root, RequiredModels[5], "Catwalk access stairs",
                    new Vector3(54f, 0f, -1f), 0f, Vector3.one * 2.5f);
                Place(root, RequiredModels[5], "Catwalk north stairs",
                    new Vector3(54f, 0f, 37f), 180f, Vector3.one * 2.5f);

                // Three readable route markers and final extraction approach.
                Sphere("Insertion marker", root, new Vector3(0f, 1.1f, -76f), 2.2f, insertion);
                Sphere("Main objective marker", root, new Vector3(0f, 1.1f, 35f), 2.2f, objective);
                Sphere("Extraction marker", root, new Vector3(0f, 1.1f, 68f), 2.2f, extraction);
                Cube("Extraction cover west", root, new Vector3(-13f, 0.9f, 64f),
                    new Vector3(7f, 1.8f, 3f), concrete);
                Cube("Extraction cover east", root, new Vector3(13f, 0.9f, 64f),
                    new Vector3(7f, 1.8f, 3f), concrete);

                var sunObject = new GameObject("Blockout Sun");
                var sun = sunObject.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.15f;
                sunObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

                var cameraObject = new GameObject("Blockout Overview Camera");
                var camera = cameraObject.AddComponent<Camera>();
                cameraObject.transform.position = new Vector3(0f, 148f, -156f);
                cameraObject.transform.rotation = Quaternion.LookRotation(
                    new Vector3(0f, 0f, 0f) - cameraObject.transform.position,
                    Vector3.up);
                camera.orthographic = false;
                camera.fieldOfView = 52f;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 500f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.16f, 0.2f, 0.23f);

                RenderSettings.fog = true;
                RenderSettings.fogColor = new Color(0.32f, 0.38f, 0.39f);
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogDensity = 0.0014f;

                if (batchMode && placedModelCount != ExpectedPlacedModelNames.Length)
                    throw new BuildFailedException(
                        "Expected " + ExpectedPlacedModelNames.Length + " successfully placed GLB model instances, got " + placedModelCount + ".");

                if (!EditorSceneManager.SaveScene(scene, OutputScene))
                    throw new IOException("Unity could not save the visual-only Quarantine Docks blockout.");

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                SceneAsset sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(OutputScene);
                if (!sceneAsset || !File.Exists(OutputScene) || !File.Exists(OutputScene + ".meta"))
                    throw new InvalidOperationException("Unity did not serialize the visual blockout scene and its .meta sidecar.");

                for (int i = 0; i < ExpectedMaterialNames.Length; i++)
                {
                    string materialPath = MaterialFolder + "/" + ExpectedMaterialNames[i] + ".mat";
                    if (!AssetDatabase.LoadAssetAtPath<Material>(materialPath) ||
                        !File.Exists(materialPath) || !File.Exists(materialPath + ".meta"))
                        throw new InvalidOperationException("Unity did not serialize blockout material: " + materialPath);
                }

                Scene savedScene = EditorSceneManager.OpenScene(OutputScene, OpenSceneMode.Single);
                GameObject savedRoot = GameObject.Find("CH02 - QUARANTINE DOCKS - BLOCKOUT");
                if (!savedScene.IsValid() || !savedScene.isLoaded || !savedRoot)
                    throw new InvalidOperationException("The generated blockout scene could not be reopened.");

                for (int i = 0; i < ExpectedPlacedModelNames.Length; i++)
                    if (savedRoot.transform.Find(ExpectedPlacedModelNames[i]) == null)
                        throw new InvalidOperationException("The saved blockout is missing placed model: " + ExpectedPlacedModelNames[i]);

                string buildSettingsAfter = GetBuildSettingsSignature();
                if (!string.Equals(buildSettingsBefore, buildSettingsAfter, StringComparison.Ordinal))
                    throw new InvalidOperationException("Build Settings changed while generating the visual-only blockout.");

                Debug.Log(
                    "Created " + OutputScene +
                    " | imported GLB model instances: " + ExpectedPlacedModelNames.Length +
                    " | preview materials: " + ExpectedMaterialNames.Length +
                    " | scene reopened and verified | Build Settings unchanged | visual-only.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (batchMode)
                    throw;

                EditorUtility.DisplayDialog(
                    "Quarantine Docks blockout generation failed",
                    exception.Message + "\n\nNo existing blockout scene was overwritten.",
                    "OK");
            }
            finally
            {
                strictBatchGeneration = previousStrict;
            }
        }

        private static string GetBuildSettingsSignature()
        {
            var builder = new StringBuilder();
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes ?? new EditorBuildSettingsScene[0];
            for (int i = 0; i < scenes.Length; i++)
            {
                EditorBuildSettingsScene scene = scenes[i];
                if (scene == null) continue;
                builder.Append(scene.path).Append('|')
                    .Append(scene.enabled ? "1" : "0").Append('\n');
            }
            return builder.ToString();
        }

        static void EnsureMaterialFolder()
        {
            if (AssetDatabase.IsValidFolder(MaterialFolder))
                return;
            if (!AssetDatabase.IsValidFolder("Assets/GameArt/CC0ShooterLibrary"))
                throw new DirectoryNotFoundException(
                    "The canonical CC0ShooterLibrary import folder is missing.");
            AssetDatabase.CreateFolder("Assets/GameArt/CC0ShooterLibrary", "MapPreviewMaterials");
        }

        static Material MakeMaterial(string name, Color color)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) shader = Shader.Find("Standard");
                if (!shader) throw new System.InvalidOperationException("No supported shader found for map blockout materials.");
                material = new Material(shader);
                material.name = name;
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = size;
            var renderer = item.GetComponent<MeshRenderer>();
            if (renderer && material) renderer.sharedMaterial = material;
            return item;
        }

        static GameObject Sphere(string name, Transform parent, Vector3 position, float size, Material material)
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = Vector3.one * size;

            // Route/objective markers are visual-only. Their default SphereCollider
            // would create a NavMesh hole over insertion/objective/extraction points.
            Collider markerCollider = item.GetComponent<Collider>();
            if (markerCollider)
                UnityEngine.Object.DestroyImmediate(markerCollider);

            var renderer = item.GetComponent<MeshRenderer>();
            if (renderer && material) renderer.sharedMaterial = material;
            return item;
        }

        static GameObject Place(Transform parent, string path, string name, Vector3 position, float yaw, Vector3 scale)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab)
            {
                string message = "Required map model is unavailable: " + path;
                if (strictBatchGeneration)
                    throw new BuildFailedException(message);
                Debug.LogWarning(message);
                return null;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene) as GameObject;
            if (!instance)
            {
                string message = "Could not instantiate imported GLB: " + path;
                if (strictBatchGeneration)
                    throw new BuildFailedException(message);
                Debug.LogWarning(message);
                return null;
            }

            instance.name = name;
            instance.transform.SetParent(parent, true);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            instance.transform.localScale = scale;
            placedModelCount++;
            return instance;
        }
    }
}
