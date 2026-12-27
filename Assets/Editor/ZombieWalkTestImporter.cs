#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using DeadEarth.Characters;
using DeadEarth.EditorTools;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace DeadEarth.Editor
{
    /// <summary>
    /// Imports the owner-supplied zombie-walk-test.zip into an isolated test asset family.
    /// The archive is deliberately not committed by this tool: provenance/licensing must
    /// be reviewed before any source model is redistributed in the public repository.
    /// </summary>
    public static class ZombieWalkTestImporter
    {
        private const string InputRelativePath = "IncomingAssets/ZombieWalkTest/zombie-walk-test.zip";
        private const string AssetRoot = "Assets/ThirdParty/EnemyLibrary/ZombieWalkTest";
        private const string ModelPath = AssetRoot + "/Source/Zombie Walk.fbx";
        private const string DiffusePath = AssetRoot + "/Textures/zombie_Packed0_Diffuse.png";
        private const string NormalPath = AssetRoot + "/Textures/zombie_Packed0_Normal.png";
        private const string SpecularPath = AssetRoot + "/Textures/zombie_Packed0_Specular.png";
        private const string GlossPath = AssetRoot + "/Textures/zombie_Packed0_Gloss.png";
        private const string SpecGlossPath = AssetRoot + "/Materials/ZombieWalk_SpecGloss.png";
        private const string MaterialPath = AssetRoot + "/Materials/ZombieWalk_Mat.mat";
        private const string ControllerPath = AssetRoot + "/Animations/ZombieWalkTest.controller";
        private const string PrefabPath = "Assets/Prefabs/Enemies/ZombieWalkTest.prefab";
        private const string ScenePath = "Assets/Scenes/Testing/ZombieWalkTest.unity";

        private static readonly string[] RequiredArchiveEntries =
        {
            "source/Zombie Walk.fbx",
            "textures/zombie_Packed0_Diffuse.png",
            "textures/zombie_Packed0_Normal.png",
            "textures/zombie_Packed0_Specular.png",
            "textures/zombie_Packed0_Gloss.png"
        };

        [MenuItem("DEAD-EARTH/Characters/Import Zombie Walk Test ZIP")]
        public static void ImportFromMenu()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string inputPath = Path.GetFullPath(Path.Combine(projectRoot, InputRelativePath));
            if (!File.Exists(inputPath))
            {
                EditorUtility.DisplayDialog(
                    "Zombie Walk Test",
                    "Archive not found. Copy zombie-walk-test.zip to:\n" + InputRelativePath,
                    "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (!EditorDestructiveOperationGuard.Confirm(
                "Import the isolated Zombie Walk test package, update its model/material/controller/prefab assets, and replace its preview scene. No campaign enemy spawn is modified.",
                AssetRoot, ModelPath, DiffusePath, NormalPath, SpecularPath, GlossPath,
                SpecGlossPath, MaterialPath, ControllerPath, PrefabPath, ScenePath))
                return;

            try
            {
                ImportArchive(inputPath);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                ConfigureModelImporter();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                CreateMaterialAndPrefab();
                CreatePreviewScene();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                EditorUtility.DisplayDialog(
                    "Zombie Walk Test",
                    "Import complete. The isolated preview scene is open. Press Play to preview the supplied walk cycle.\n\n" +
                    "This is an asset/animation test prefab, not yet connected to Chapter 01 enemy spawning.",
                    "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Zombie Walk Test Import Failed", exception.Message, "OK");
            }
        }

        private static void ImportArchive(string archivePath)
        {
            EnsureFolder("Assets/ThirdParty");
            EnsureFolder("Assets/ThirdParty/EnemyLibrary");
            EnsureFolder(AssetRoot);
            EnsureFolder(AssetRoot + "/Source");
            EnsureFolder(AssetRoot + "/Textures");
            EnsureFolder(AssetRoot + "/Materials");
            EnsureFolder(AssetRoot + "/Animations");
            EnsureFolder("Assets/Prefabs/Enemies");
            EnsureFolder("Assets/Scenes/Testing");

            var extracted = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            using (FileStream stream = File.OpenRead(archivePath))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Read, false))
            {
                var entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
                long expandedBytes = 0;
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string normalized = entry.FullName.Replace('\\', '/');
                    if (normalized.StartsWith("/", StringComparison.Ordinal) ||
                        normalized.Contains("../") || normalized == ".." ||
                        normalized.IndexOf(':') >= 0)
                        throw new InvalidDataException("Unsafe archive path: " + entry.FullName);

                    if (normalized.EndsWith("/", StringComparison.Ordinal))
                        continue;

                    if (entries.ContainsKey(normalized))
                        throw new InvalidDataException("Duplicate archive entry: " + normalized);

                    if (entry.Length > 64L * 1024L * 1024L)
                        throw new InvalidDataException("Archive entry exceeds the 64 MB safety limit: " + normalized);

                    expandedBytes += entry.Length;
                    if (expandedBytes > 256L * 1024L * 1024L)
                        throw new InvalidDataException("Archive expands beyond the 256 MB safety limit.");

                    entries.Add(normalized, entry);
                }

                foreach (string required in RequiredArchiveEntries)
                {
                    ZipArchiveEntry entry;
                    if (!entries.TryGetValue(required, out entry))
                        throw new InvalidDataException("Required archive entry is missing: " + required);

                    using (Stream input = entry.Open())
                    using (var output = new MemoryStream())
                    {
                        byte[] buffer = new byte[81920];
                        int read;
                        long copied = 0;
                        while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            copied += read;
                            if (copied > 64L * 1024L * 1024L)
                                throw new InvalidDataException("Expanded file exceeded the safety limit: " + required);
                            output.Write(buffer, 0, read);
                        }
                        extracted.Add(required, output.ToArray());
                    }
                }
            }

            string[] targets =
            {
                ModelPath, DiffusePath, NormalPath, SpecularPath, GlossPath
            };

            string[] sourceEntries = RequiredArchiveEntries;
            bool hasConflicts = false;
            for (int i = 0; i < targets.Length; i++)
            {
                string destination = ToAbsolutePath(targets[i]);
                if (File.Exists(destination) &&
                    !string.Equals(Hash(File.ReadAllBytes(destination)),
                        Hash(extracted[sourceEntries[i]]), StringComparison.Ordinal))
                    hasConflicts = true;
            }

            if (hasConflicts && !EditorUtility.DisplayDialog(
                    "Replace existing Zombie Walk source files?",
                    "One or more imported source files differ from the archive. Existing files will be replaced in the isolated ZombieWalkTest folder.",
                    "Replace", "Cancel"))
                throw new OperationCanceledException("Import cancelled; existing source files were preserved.");

            for (int i = 0; i < targets.Length; i++)
            {
                string destination = ToAbsolutePath(targets[i]);
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.WriteAllBytes(destination, extracted[sourceEntries[i]]);
            }

            var manifest = new ZombieWalkSourceManifest
            {
                schemaVersion = 1,
                sourceArchiveName = Path.GetFileName(archivePath),
                sourceArchiveSha256 = Hash(File.ReadAllBytes(archivePath)),
                importedAtUtc = DateTime.UtcNow.ToString("o"),
                licenseState = "not_assessed",
                sourceArchiveCommitted = false,
                notes = "Owner-supplied FBX and texture package. Do not redistribute until source license and attribution terms are confirmed.",
                files = targets.Select((target, index) => new ZombieWalkSourceFile
                {
                    assetPath = target,
                    sha256 = Hash(extracted[sourceEntries[index]]),
                    bytes = extracted[sourceEntries[index]].Length
                }).ToArray()
            };
            string manifestPath = AssetRoot + "/SourceManifest.json";
            File.WriteAllText(ToAbsolutePath(manifestPath),
                JsonUtility.ToJson(manifest, true) + "\n");
        }

        private static void ConfigureModelImporter()
        {
            AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceSynchronousImport);
            ModelImporter importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer == null)
                throw new InvalidOperationException("Unity did not recognize the FBX as a model asset.");

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importBlendShapes = true;
            importer.optimizeGameObjects = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.globalScale = 1f;

            ModelImporterClipAnimation[] clipSettings = importer.defaultClipAnimations;
            if (clipSettings != null)
            {
                for (int i = 0; i < clipSettings.Length; i++)
                {
                    clipSettings[i].loopTime = true;
                    clipSettings[i].loopPose = false;
                }
                importer.clipAnimations = clipSettings;
            }
            importer.SaveAndReimport();

            SetTextureSettings(DiffusePath, TextureImporterType.Default, true);
            SetTextureSettings(NormalPath, TextureImporterType.NormalMap, false);
            SetTextureSettings(SpecularPath, TextureImporterType.Default, false);
            SetTextureSettings(GlossPath, TextureImporterType.Default, false);

            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (!model)
                throw new InvalidOperationException("FBX import produced no GameObject.");

            Animator animator = model.GetComponentInChildren<Animator>(true);
            if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                throw new InvalidOperationException(
                    "The FBX did not produce a valid Humanoid Avatar. Do not downgrade this asset to Generic; review its bone mapping first.");

            SkinnedMeshRenderer[] renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length == 0)
                throw new InvalidOperationException("The FBX contains no SkinnedMeshRenderer.");

            AnimationClip[] clips = GetImportedClips();
            if (clips.Length == 0)
                throw new InvalidOperationException("The FBX imported without any animation clips.");
        }

        private static void CreateMaterialAndPrefab()
        {
            Texture2D diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>(DiffusePath);
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath);
            if (!diffuse || !normal)
                throw new InvalidOperationException("Diffuse or normal texture could not be imported.");

            CreatePackedSpecGlossTexture();
            Texture2D specGloss = AssetDatabase.LoadAssetAtPath<Texture2D>(SpecGlossPath);
            if (!specGloss)
                throw new InvalidOperationException("Packed specular/gloss texture was not generated.");

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader)
                throw new InvalidOperationException("URP/Lit shader was not found. Confirm URP is installed and active.");

            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.SetTexture("_BaseMap", diffuse);
            material.SetTexture("_BumpMap", normal);
            material.SetTexture("_SpecGlossMap", specGloss);
            material.SetColor("_SpecColor", Color.white);
            material.SetFloat("_WorkflowMode", 1f);
            material.SetFloat("_Smoothness", 1f);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_SPECULAR_SETUP");
            material.EnableKeyword("_SPECULARHIGHLIGHTS_ON");
            EditorUtility.SetDirty(material);

            AnimationClip walkClip = SelectWalkClip(GetImportedClips());
            AnimatorController controller = BuildWalkController(walkClip);
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            GameObject root = new GameObject("ZombieWalkTest");
            try
            {
                GameObject modelInstance = PrefabUtility.InstantiatePrefab(modelAsset) as GameObject;
                if (!modelInstance) modelInstance = UnityEngine.Object.Instantiate(modelAsset);
                modelInstance.name = "ZombieModel";
                modelInstance.transform.SetParent(root.transform, false);

                Animator animator = modelInstance.GetComponentInChildren<Animator>(true);
                if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                    throw new InvalidOperationException("Prefab instance lost its valid Humanoid Avatar.");
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;

                SkinnedMeshRenderer[] renderers = modelInstance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach (SkinnedMeshRenderer renderer in renderers)
                {
                    int slots = Mathf.Max(1, renderer.sharedMaterials.Length);
                    renderer.sharedMaterials = Enumerable.Repeat(material, slots).ToArray();
                }

                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);

                modelInstance.transform.localPosition = new Vector3(0f, -bounds.min.y, 0f);
                float height = Mathf.Clamp(bounds.size.y, 1.1f, 2.4f);
                float radius = Mathf.Clamp(Mathf.Max(bounds.size.x, bounds.size.z) * 0.22f, 0.22f, 0.42f);

                CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
                collider.direction = 1;
                collider.height = Mathf.Max(height, radius * 2f);
                collider.radius = radius;
                collider.center = Vector3.up * (collider.height * 0.5f);

                NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
                agent.speed = 1.35f;
                agent.acceleration = 8f;
                agent.angularSpeed = 240f;
                agent.stoppingDistance = 0.35f;
                agent.radius = radius;
                agent.height = collider.height;
                agent.baseOffset = 0f;

                ZombieWalkAnimatorDriver driver = root.AddComponent<ZombieWalkAnimatorDriver>();
                driver.Configure(animator, agent);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static AnimatorController BuildWalkController(AnimationClip walkClip)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (!controller)
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            ChildAnimatorState[] oldStates = machine.states;
            foreach (ChildAnimatorState child in oldStates)
                machine.RemoveState(child.state);

            AnimatorState state = machine.AddState("Walk");
            state.motion = walkClip;
            machine.defaultState = state;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimationClip[] GetImportedClips()
        {
            return AssetDatabase.LoadAllAssetsAtPath(ModelPath)
                .OfType<AnimationClip>()
                .Where(clip => clip && !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                .ToArray();
        }

        private static AnimationClip SelectWalkClip(AnimationClip[] clips)
        {
            AnimationClip clip = clips.FirstOrDefault(candidate =>
                candidate.name.IndexOf("walk", StringComparison.OrdinalIgnoreCase) >= 0);
            return clip ? clip : clips[0];
        }

        private static void CreatePackedSpecGlossTexture()
        {
            int specWidth, specHeight, glossWidth, glossHeight;
            Color32[] specPixels = ReadPixels(SpecularPath, out specWidth, out specHeight);
            Color32[] glossPixels = ReadPixels(GlossPath, out glossWidth, out glossHeight);
            if (specWidth != glossWidth || specHeight != glossHeight)
                throw new InvalidOperationException("Specular and gloss textures must have identical dimensions.");

            var packedPixels = new Color32[specPixels.Length];
            for (int i = 0; i < packedPixels.Length; i++)
            {
                Color32 pixel = specPixels[i];
                pixel.a = glossPixels[i].r;
                packedPixels[i] = pixel;
            }

            var packed = new Texture2D(specWidth, specHeight, TextureFormat.RGBA32, true, true);
            packed.SetPixels32(packedPixels);
            packed.Apply(true, false);
            byte[] png = packed.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(packed);

            string output = ToAbsolutePath(SpecGlossPath);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllBytes(output, png);
            AssetDatabase.ImportAsset(SpecGlossPath, ImportAssetOptions.ForceSynchronousImport);
            SetTextureSettings(SpecGlossPath, TextureImporterType.Default, false);
        }

        private static Color32[] ReadPixels(string assetPath, out int width, out int height)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException("Texture importer missing: " + assetPath);

            bool wasReadable = importer.isReadable;
            if (!wasReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }

            try
            {
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                if (!texture)
                    throw new InvalidOperationException("Could not load texture pixels: " + assetPath);
                width = texture.width;
                height = texture.height;
                return texture.GetPixels32();
            }
            finally
            {
                if (!wasReadable)
                {
                    importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (importer != null)
                    {
                        importer.isReadable = false;
                        importer.SaveAndReimport();
                    }
                }
            }
        }

        private static void SetTextureSettings(string path, TextureImporterType type, bool sRgb)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException("Texture importer missing: " + path);

            importer.textureType = type;
            importer.sRGBTexture = sRgb;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.isReadable = false;
            importer.SaveAndReimport();
        }

        private static void CreatePreviewScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material floorMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            floorMaterial.SetColor("_BaseColor", new Color(0.12f, 0.15f, 0.16f, 1f));
            string floorMaterialPath = AssetRoot + "/Materials/ZombieWalkTestGround.mat";
            Material existingFloor = AssetDatabase.LoadAssetAtPath<Material>(floorMaterialPath);
            if (existingFloor)
            {
                EditorUtility.CopySerialized(floorMaterial, existingFloor);
                UnityEngine.Object.DestroyImmediate(floorMaterial);
                floorMaterial = existingFloor;
            }
            else
            {
                AssetDatabase.CreateAsset(floorMaterial, floorMaterialPath);
            }

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Preview Ground";
            floor.transform.position = Vector3.zero;
            floor.transform.localScale = new Vector3(3f, 1f, 3f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;

            GameObject zombie = PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)) as GameObject;
            if (!zombie)
                throw new InvalidOperationException("Could not instantiate ZombieWalkTest prefab in preview scene.");
            zombie.name = "Zombie Walk Preview";
            NavMeshAgent agent = zombie.GetComponent<NavMeshAgent>();
            if (agent) agent.enabled = false;
            ZombieWalkAnimatorDriver driver = zombie.GetComponent<ZombieWalkAnimatorDriver>();
            if (driver) driver.SetPreviewWalkInPlace(true, 1f);

            GameObject lightObject = new GameObject("Key Light", typeof(Light));
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 38f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 100f;
            cameraObject.transform.position = new Vector3(0f, 1.55f, 3.6f);
            cameraObject.transform.LookAt(new Vector3(0f, 0.95f, 0f));

            RenderSettings.ambientLight = new Color(0.28f, 0.3f, 0.32f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.16f, 0.19f, 0.2f, 1f);
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.018f;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string child = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, child);
        }

        private static string ToAbsolutePath(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.GetFullPath(Path.Combine(projectRoot, assetPath));
        }

        private static string Hash(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }

        [Serializable]
        private sealed class ZombieWalkSourceManifest
        {
            public int schemaVersion;
            public string sourceArchiveName;
            public string sourceArchiveSha256;
            public string importedAtUtc;
            public string licenseState;
            public bool sourceArchiveCommitted;
            public string notes;
            public ZombieWalkSourceFile[] files;
        }

        [Serializable]
        private sealed class ZombieWalkSourceFile
        {
            public string assetPath;
            public string sha256;
            public int bytes;
        }
    }
}
#endif