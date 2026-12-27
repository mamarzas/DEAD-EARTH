#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Imports the committed Red Bay OBJ sources, creates materialized prefab assets,
    /// adds reviewed-shape static collision, and installs the three instances into
    /// Chapter01.unity at the authored mission coordinates.
    ///
    /// LOD policy: source geometry is LOD0. LOD1 is an intentional distance-cull
    /// band, not a fabricated low-poly mesh. A true reduced LOD remains a later art gate.
    /// </summary>
    public static class RedBayChapter01SourceModelPipeline
    {
        private const string SourceRoot = "Assets/Art/RedBay/SourceModels";
        private const string OutputRoot = "Assets/Generated/RedBayChapter01Source";
        private const string MaterialRoot = OutputRoot + "/Materials";
        private const string PrefabRoot = OutputRoot + "/Prefabs";
        private const string CollisionMeshRoot = OutputRoot + "/CollisionMeshes";
        private const string ScenePath = "Assets/Scenes/Chapter01.unity";
        private const string InstanceRootName = "Chapter01_HeroAsset_Instances";

        private sealed class AssetSpec
        {
            public string Id;
            public string Obj;
            public Vector3 Position;
            public string CollisionMode;
            public Color DefaultTint;
        }

        private static readonly AssetSpec[] Specs =
        {
            new AssetSpec { Id="DE_RB_HoldingAnnex", Obj="DE_RB_HoldingAnnex_Source.obj",
                Position=new Vector3(8f,0f,164f), CollisionMode="mesh", DefaultTint=new Color(.38f,.39f,.36f) },
            new AssetSpec { Id="DE_RB_RiverCaveMouth", Obj="DE_RB_RiverCaveMouth_Source.obj",
                Position=new Vector3(0f,0f,224f), CollisionMode="mesh", DefaultTint=new Color(.35f,.38f,.36f) },
            new AssetSpec { Id="DE_RB_EchoTraceRecorder", Obj="DE_RB_EchoTraceRecorder_Source.obj",
                Position=new Vector3(2f,0f,176f), CollisionMode="box", DefaultTint=new Color(.24f,.28f,.21f) }
        };

        [MenuItem("DEAD-EARTH/Production/Import + Build Chapter 01 Source Prefabs")]
        public static void ImportBuildAndInstall()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (!EditorDestructiveOperationGuard.Confirm(
                "Import the reviewed OBJ sources, rebuild generated Chapter 01 prefabs/collision meshes, and replace the three existing scene instances.",
                BuildAffectedPaths(true)))
                return;

            ImportAndBuildAssets();
            InstallIntoChapterSceneInternal();
            ValidatePipeline();
        }

        [MenuItem("DEAD-EARTH/Production/Build Chapter 01 Source Prefabs Only")]
        public static void BuildPrefabsOnly()
        {
            if (!EditorDestructiveOperationGuard.Confirm(
                "Reimport reviewed Chapter 01 OBJ files and rebuild the generated hero prefabs and collision meshes. The Chapter 01 scene will not be opened or changed.",
                BuildAffectedPaths(false)))
                return;

            ImportAndBuildAssets();
            ValidatePipeline();
        }

        [MenuItem("DEAD-EARTH/Production/Install Chapter 01 Hero Prefabs In Scene")]
        public static void InstallIntoChapterScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (!EditorDestructiveOperationGuard.Confirm(
                "Replace the three generated Chapter 01 hero prefab instances at their canonical mission coordinates.",
                ScenePath, "Red Bay/" + InstanceRootName))
                return;

            InstallIntoChapterSceneInternal();
        }

        private static string[] BuildAffectedPaths(bool includeScene)
        {
            var paths = new List<string>
            {
                SourceRoot, OutputRoot, MaterialRoot, PrefabRoot, CollisionMeshRoot
            };
            foreach (AssetSpec spec in Specs)
                paths.Add(SourceRoot + "/" + spec.Obj);
            if (includeScene) paths.Add(ScenePath);
            return paths.ToArray();
        }

        private static void ImportAndBuildAssets()
        {
            EnsureFolders();
            foreach (AssetSpec spec in Specs) ImportSource(spec);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            foreach (AssetSpec spec in Specs) BuildPrefab(spec);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static void InstallIntoChapterSceneInternal()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException("Chapter 01 scene not found.", ScenePath);

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject sceneRoot = GameObject.Find("Red Bay");
            if (sceneRoot == null)
                sceneRoot = new GameObject("Red Bay");

            Transform container = sceneRoot.transform.Find(InstanceRootName);
            if (container == null)
            {
                GameObject holder = new GameObject(InstanceRootName);
                holder.transform.SetParent(sceneRoot.transform, false);
                container = holder.transform;
            }

            foreach (AssetSpec spec in Specs)
            {
                string prefabPath = PrefabRoot + "/" + spec.Id + "_PF.prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null)
                    throw new InvalidOperationException("Prefab missing; run Build Chapter 01 Source Prefabs first: " + prefabPath);

                Transform existing = container.Find(spec.Id);
                if (existing != null)
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(existing.gameObject))
                        PrefabUtility.UnpackPrefabInstance(existing.gameObject, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                    UnityEngine.Object.DestroyImmediate(existing.gameObject);
                }

                GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
                if (instance == null)
                    throw new InvalidOperationException("Could not instantiate prefab: " + prefabPath);

                instance.name = spec.Id;
                instance.transform.SetParent(container, false);
                instance.transform.localPosition = spec.Position;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;
                instance.isStatic = spec.CollisionMode == "mesh";
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Unity failed to save " + ScenePath);
            Debug.Log("[Red Bay Source Pipeline] Installed three prefab instances into " + ScenePath +
                      " at mission coordinates. Verify ground contact and traversal in a visual scene review.");
        }
        [MenuItem("DEAD-EARTH/Production/Validate Chapter 01 Source Prefabs")]
        public static void ValidatePipeline()
        {
            int errors = 0;
            foreach (AssetSpec spec in Specs)
            {
                string sourcePath = SourceRoot + "/" + spec.Obj;
                string prefabPath = PrefabRoot + "/" + spec.Id + "_PF.prefab";
                GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (source == null) { Debug.LogError("[Red Bay Source Pipeline] Missing imported model: " + sourcePath); errors++; continue; }
                if (prefab == null) { Debug.LogError("[Red Bay Source Pipeline] Missing prefab: " + prefabPath); errors++; continue; }

                MeshFilter[] meshes = prefab.GetComponentsInChildren<MeshFilter>(true);
                Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
                Collider[] colliders = prefab.GetComponentsInChildren<Collider>(true);
                LODGroup lod = prefab.GetComponent<LODGroup>();
                int triangles = 0, missingUv = 0, missingNormals = 0, missingMats = 0;
                foreach (MeshFilter mf in meshes)
                {
                    if (mf.sharedMesh == null) { errors++; continue; }
                    Mesh mesh = mf.sharedMesh;
                    for (int s=0;s<mesh.subMeshCount;s++) triangles += (int)(mesh.GetIndexCount(s)/3);
                    if (mesh.uv == null || mesh.uv.Length != mesh.vertexCount) missingUv++;
                    if (mesh.normals == null || mesh.normals.Length != mesh.vertexCount) missingNormals++;
                }
                foreach (Renderer renderer in renderers)
                    foreach (Material mat in renderer.sharedMaterials)
                        if (mat == null) missingMats++;

                bool valid = meshes.Length > 0 && renderers.Length > 0 && colliders.Length > 0 &&
                             lod != null && lod.GetLODs().Length == 2 &&
                             missingUv == 0 && missingNormals == 0 && missingMats == 0;
                if (!valid) errors++;
                Debug.Log((valid ? "[Red Bay Source Pipeline] PASS " : "[Red Bay Source Pipeline] FAIL ") +
                    spec.Id + " meshes=" + meshes.Length + " renderers=" + renderers.Length +
                    " triangles=" + triangles + " colliders=" + colliders.Length +
                    " missingUV=" + missingUv + " missingNormals=" + missingNormals +
                    " missingMaterials=" + missingMats);
            }
            if (errors == 0) Debug.Log("[Red Bay Source Pipeline] STRUCTURAL PASS. This does not replace visual review, collision traversal, lighting, or performance profiling.");
            else Debug.LogError("[Red Bay Source Pipeline] Validation errors: " + errors);
        }

        private static void ImportSource(AssetSpec spec)
        {
            string path = SourceRoot + "/" + spec.Obj;
            if (!File.Exists(path)) throw new FileNotFoundException("Committed source OBJ missing.", path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new InvalidOperationException("Unity did not recognize OBJ as a ModelImporter: " + path);

            importer.globalScale = 1f;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.addCollider = false;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.isReadable = true;
            importer.SaveAndReimport();
        }

        private static void BuildPrefab(AssetSpec spec)
        {
            string sourcePath = SourceRoot + "/" + spec.Obj;
            string prefabPath = PrefabRoot + "/" + spec.Id + "_PF.prefab";
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (source == null) throw new InvalidOperationException("Source model did not import: " + sourcePath);

            GameObject root = new GameObject(spec.Id + "_PF");
            try
            {
                GameObject visual = UnityEngine.Object.Instantiate(source);
                visual.name = "Visual_SourceModel";
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one;

                ApplyProjectMaterials(visual, spec);
                AddCollision(visual, spec);
                AddDistanceLod(root, visual);

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void ApplyProjectMaterials(GameObject visual, AssetSpec spec)
        {
            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = renderer.sharedMaterials;
                for (int i=0;i<mats.Length;i++)
                {
                    string sourceName = mats[i] != null ? mats[i].name : "Default";
                    mats[i] = GetOrCreateMaterial(sourceName, spec.DefaultTint);
                }
                renderer.sharedMaterials = mats;
            }
        }

        private static Material GetOrCreateMaterial(string sourceName, Color fallback)
        {
            string safe = Safe(sourceName);
            string path = MaterialRoot + "/MAT_RB_Source_" + safe + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            Color tint = MaterialTint(sourceName, fallback);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) throw new InvalidOperationException("No Lit shader available for Red Bay source materials.");

            material = new Material(shader) { name = "MAT_RB_Source_" + safe, enableInstancing = true };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", Metallic(sourceName));
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", Smoothness(sourceName));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void AddCollision(GameObject visual, AssetSpec spec)
        {
            if (spec.CollisionMode == "box")
            {
                Bounds bounds;
                if (!TryGetRenderBounds(visual, out bounds))
                    throw new InvalidOperationException("Recorder has no render bounds; refusing a guessed collider.");
                BoxCollider box = visual.AddComponent<BoxCollider>();
                box.center = visual.transform.InverseTransformPoint(bounds.center);
                box.size = bounds.size;
                box.isTrigger = false;
                return;
            }

            // Static, non-convex mesh collision preserves the modeled door/window/cave apertures.
            // Each imported mesh gets a collider on the exact mesh-bearing transform; no envelope collider.
            int meshIndex = 0;
            foreach (MeshFilter filter in visual.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                Mesh collisionMesh = BuildSingleSubmeshCollisionAsset(spec.Id, meshIndex++, filter.sharedMesh);
                MeshCollider collider = filter.gameObject.GetComponent<MeshCollider>();
                if (collider == null) collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = null;
                collider.sharedMesh = collisionMesh;
                collider.convex = false;
                collider.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation |
                                          MeshColliderCookingOptions.EnableMeshCleaning |
                                          MeshColliderCookingOptions.WeldColocatedVertices;
            }
        }

        private static Mesh BuildSingleSubmeshCollisionAsset(string assetId, int meshIndex, Mesh source)
        {
            string path = CollisionMeshRoot + "/" + assetId + "_Collision_" + meshIndex.ToString("D2") + ".asset";
            Mesh collision = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (collision == null)
            {
                collision = new Mesh { name = assetId + "_Collision_" + meshIndex.ToString("D2") };
                AssetDatabase.CreateAsset(collision, path);
            }

            collision.Clear();
            collision.indexFormat = source.vertexCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            collision.vertices = source.vertices;
            var allTriangles = new List<int>();
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                if (source.GetTopology(sub) != MeshTopology.Triangles) continue;
                allTriangles.AddRange(source.GetTriangles(sub));
            }
            collision.subMeshCount = 1;
            collision.SetTriangles(allTriangles, 0, true);
            collision.RecalculateBounds();
            EditorUtility.SetDirty(collision);
            return collision;
        }

        private static void AddDistanceLod(GameObject root, GameObject visual)
        {
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            LODGroup group = root.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = true;
            group.SetLODs(new[]
            {
                new LOD(.18f, renderers),
                new LOD(.045f, Array.Empty<Renderer>())
            });
            group.RecalculateBounds();
        }

        private static bool TryGetRenderBounds(GameObject root, out Bounds bounds)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            bounds = new Bounds();
            if (renderers.Length == 0) return false;
            bounds = renderers[0].bounds;
            for (int i=1;i<renderers.Length;i++) bounds.Encapsulate(renderers[i].bounds);
            return true;
        }

        private static Color MaterialTint(string name, Color fallback)
        {
            string n = name.ToLowerInvariant();
            if (n.Contains("steel") || n.Contains("galvan")) return new Color(.30f,.33f,.32f);
            if (n.Contains("rubber")) return new Color(.045f,.05f,.047f);
            if (n.Contains("glass")) return new Color(.09f,.12f,.13f);
            if (n.Contains("screen")) return new Color(.025f,.065f,.055f);
            if (n.Contains("brass")) return new Color(.48f,.31f,.10f);
            if (n.Contains("moss")) return new Color(.12f,.19f,.11f);
            if (n.Contains("wetrock")) return new Color(.18f,.23f,.22f);
            if (n.Contains("limestone")) return new Color(.38f,.40f,.37f);
            if (n.Contains("plaster")) return new Color(.48f,.47f,.41f);
            if (n.Contains("concrete")) return new Color(.35f,.37f,.35f);
            if (n.Contains("olive")) return new Color(.22f,.25f,.18f);
            return fallback;
        }

        private static float Metallic(string name)
        {
            string n=name.ToLowerInvariant();
            if(n.Contains("steel") || n.Contains("galvan") || n.Contains("brass")) return .68f;
            return 0f;
        }

        private static float Smoothness(string name)
        {
            string n=name.ToLowerInvariant();
            if(n.Contains("glass") || n.Contains("screen")) return .78f;
            if(n.Contains("steel") || n.Contains("brass") || n.Contains("galvan")) return .48f;
            if(n.Contains("wet")) return .42f;
            return .24f;
        }

        private static string Safe(string value)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) value=value.Replace(c,'_');
            return value.Replace(' ','_').Replace('/','_').Replace('\\','_');
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Generated");
            EnsureFolder(OutputRoot);
            EnsureFolder(MaterialRoot);
            EnsureFolder(PrefabRoot);
            EnsureFolder(CollisionMeshRoot);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent=Path.GetDirectoryName(path).Replace("\\","/");
            string leaf=Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent,leaf);
        }
    }
}
#endif
