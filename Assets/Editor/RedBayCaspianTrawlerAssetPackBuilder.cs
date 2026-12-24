#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Imports the authored Red Bay Caspian trawler GLB and extracts non-destructive,
    /// independently reusable prefabs. This tool only writes under Assets/Generated.
    /// It never opens or saves mission scenes or changes campaign/runtime systems.
    /// </summary>
    public static class RedBayCaspianTrawlerAssetPackBuilder
    {
        private const string SourcePath =
            "Assets/ArtSource/RedBay/CaspianTrawler/RB_CaspianTrawler_MultiAssetPack.glb";
        private const string OutputRoot = "Assets/Generated/RedBayCaspianTrawler";
        private const string PrefabRoot = OutputRoot + "/Prefabs";
        private const string MeshRoot = OutputRoot + "/Meshes";
        private const string ReportRoot = OutputRoot + "/Reports";

        private sealed class AssetSpec
        {
            public string Id;
            public string Label;
            public string[] Prefixes;
            public string[] CollisionProxyNames;
            public bool ConvexCollisionProxies = true;
            public bool IsHero;
            public bool AddHullMeshCollider;
        }

        private static readonly AssetSpec[] Specs =
        {
            new AssetSpec
            {
                Id = "CaspianFishingTrawler",
                Label = "RB-04 Caspian fishing trawler wreck",
                IsHero = true,
                AddHullMeshCollider = true,
                ConvexCollisionProxies = false,
                CollisionProxyNames = new[] { "RB_COL_Trawler_Deck", "RB_COL_Trawler_Wheelhouse" },
                Prefixes = new[]
                {
                    "RB_HERO_", "RB_GEO_", "RB_HULL_", "RB_DECK_", "RB_CABIN_",
                    "RB_MAST_", "RB_RADAR_", "RB_NAV_", "RB_RAIL_", "RB_GANTRY_",
                    "RB_WINCH_", "RB_BOW_", "RB_STERN_", "RB04_"
                }
            },
            new AssetSpec { Id = "MarineDieselM650", Label = "M-650 marine diesel engine", CollisionProxyNames = new[] { "RB_COL_MarineDiesel_M650" }, Prefixes = new[] { "RB_ENGINE_M650_" } },
            new AssetSpec { Id = "CaspianFishCrateA", Label = "Caspian fish crate A", CollisionProxyNames = new[] { "RB_COL_CaspianFishCrate_A" }, Prefixes = new[] { "RB_PROP_CaspianFishCrate_A_" } },
            new AssetSpec { Id = "CaspianFishCrateB", Label = "Caspian fish crate B", CollisionProxyNames = new[] { "RB_COL_CaspianFishCrate_B" }, Prefixes = new[] { "RB_PROP_CaspianFishCrate_B_" } },
            new AssetSpec { Id = "OxideFuelDrum", Label = "Salt-corroded fuel drum", CollisionProxyNames = new[] { "RB_COL_OxideFuelDrum" }, Prefixes = new[] { "RB_PROP_OxideFuelDrum_" } },
            new AssetSpec { Id = "WeatheredMooringBuoy", Label = "Weathered Caspian mooring buoy", Prefixes = new[] { "RB_PROP_WeatheredBuoy_" } },
            new AssetSpec { Id = "MarineLifeRing", Label = "Faded marine life ring", Prefixes = new[] { "RB_PROP_LifeRing_" } },
            new AssetSpec { Id = "TireFenderSet", Label = "Three salvaged tire fenders", Prefixes = new[] { "RB_PROP_FenderTire_" } },
            new AssetSpec { Id = "HempTrawlNet", Label = "Weathered Caspian trawl net panel", Prefixes = new[] { "RB_NET_" } },
            new AssetSpec { Id = "HempRopeCoil", Label = "Wet hemp rope coil", Prefixes = new[] { "RB_PROP_HempRopeCoil_" } },
            new AssetSpec { Id = "StocklessAnchor", Label = "Stockless marine anchor", CollisionProxyNames = new[] { "RB_COL_StocklessAnchor" }, Prefixes = new[] { "RB_PROP_Anchor_" } },
            new AssetSpec { Id = "MarineSteeringConsole", Label = "Analog marine steering console", CollisionProxyNames = new[] { "RB_COL_MarineSteeringConsole" }, Prefixes = new[] { "RB_PROP_Console_" } },
            new AssetSpec { Id = "FishSortingTable", Label = "Caspian fish sorting station", CollisionProxyNames = new[] { "RB_COL_FishSortingTable" }, Prefixes = new[] { "RB_PROP_SortingTable_" } },
            new AssetSpec { Id = "CaspianCrabPot", Label = "Caspian wire crab pot", CollisionProxyNames = new[] { "RB_COL_CaspianCrabPot" }, Prefixes = new[] { "RB_PROP_CrabPot_" } },
            new AssetSpec { Id = "SalvageToolChest", Label = "Red Bay salvage tool chest", CollisionProxyNames = new[] { "RB_COL_SalvageToolChest" }, Prefixes = new[] { "RB_PROP_ToolChest_" } },
            new AssetSpec { Id = "MarineWorkLamp", Label = "Portable marine work lamp", CollisionProxyNames = new[] { "RB_COL_MarineWorkLamp" }, Prefixes = new[] { "RB_PROP_WorkLamp_" } }
        };

        [MenuItem("DEAD-EARTH/Production/Build Caspian Trawler Asset Pack")]
        public static void BuildPack()
        {
            if (!File.Exists(SourcePath))
            {
                EditorUtility.DisplayDialog(
                    "Caspian Trawler source missing",
                    "Place the exported revision-4 GLB at:\n\n" + SourcePath +
                    "\n\nExport it from the DEAD-EARTH Red Bay Caspian Trawler 3D Jutsu project, " +
                    "then run this command again. No placeholder prefabs were created.",
                    "OK");
                return;
            }

            EnsureFolder("Assets/ArtSource");
            EnsureFolder("Assets/ArtSource/RedBay");
            EnsureFolder("Assets/ArtSource/RedBay/CaspianTrawler");
            EnsureFolder("Assets/Generated");
            EnsureFolder(OutputRoot);
            EnsureFolder(PrefabRoot);
            EnsureFolder(MeshRoot);
            EnsureFolder(ReportRoot);

            AssetDatabase.ImportAsset(SourcePath, ImportAssetOptions.ForceSynchronousImport);
            GameObject source = LoadImportedRoot(SourcePath);
            if (source == null)
            {
                EditorUtility.DisplayDialog(
                    "GLB import incomplete",
                    "Unity did not expose a GameObject root for the GLB.\n\n" +
                    "Confirm that com.unity.cloud.gltfast 6.21.0 is installed and the GLB import completed.",
                    "OK");
                return;
            }

            int built = 0;
            int preserved = 0;
            int missing = 0;
            List<string> report = new List<string>
            {
                "DEAD-EARTH / RED BAY / CASPIAN TRAWLER ASSET BUILD",
                "Source: " + SourcePath,
                "Unity Editor: " + Application.unityVersion,
                "Build time UTC: " + DateTime.UtcNow.ToString("O"),
                ""
            };

            foreach (AssetSpec spec in Specs)
            {
                string path = PrefabRoot + "/DE_RB_" + spec.Id + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                {
                    preserved++;
                    report.Add("PRESERVED | " + spec.Id + " | " + path);
                    Debug.Log("[Caspian Trawler] Preserved existing prefab: " + path);
                    continue;
                }

                List<Transform> sources = FindMatchingMeshes(source.transform, spec.Prefixes);
                if (sources.Count == 0)
                {
                    missing++;
                    report.Add("MISSING | " + spec.Id + " | no matching source mesh nodes");
                    Debug.LogWarning("[Caspian Trawler] No source nodes for " + spec.Id);
                    continue;
                }

                GameObject prefabRoot = ExtractAsset(source.transform, sources, spec);
                if (prefabRoot == null)
                {
                    missing++;
                    report.Add("FAILED | " + spec.Id + " | extraction returned no prefab root");
                    continue;
                }

                try
                {
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
                    built++;
                    report.Add("BUILT | " + spec.Id + " | nodes=" + sources.Count +
                               " | path=" + path);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(prefabRoot);
                }
            }

            report.Add("");
            report.Add("SUMMARY | built=" + built + " | preserved=" + preserved + " | missing=" + missing);
            report.Add("No mission scenes, objectives, spawns, navigation, save data or progression were modified.");
            File.WriteAllLines(ReportRoot + "/BuildReport.txt", report);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Debug.Log("[Caspian Trawler] Build complete. New=" + built +
                      ", preserved=" + preserved + ", missing=" + missing +
                      ". Output: " + PrefabRoot);
            EditorUtility.DisplayDialog(
                "Caspian Trawler Asset Pack",
                "New prefabs: " + built + "\nPreserved: " + preserved +
                "\nMissing source families: " + missing +
                "\n\nRead " + ReportRoot + "/BuildReport.txt for details.",
                "OK");
        }

        [MenuItem("DEAD-EARTH/Production/Validate Caspian Trawler Asset Pack")]
        public static void ValidatePack()
        {
            int valid = 0;
            int missing = 0;
            int invalid = 0;
            List<string> lines = new List<string>
            {
                "DEAD-EARTH / CASPIAN TRAWLER ASSET VALIDATION",
                "Unity Editor: " + Application.unityVersion,
                "Validation time UTC: " + DateTime.UtcNow.ToString("O"),
                ""
            };

            foreach (AssetSpec spec in Specs)
            {
                string path = PrefabRoot + "/DE_RB_" + spec.Id + ".prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    missing++;
                    lines.Add("MISSING | " + spec.Id);
                    continue;
                }

                MeshRenderer[] renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
                MeshFilter[] filters = prefab.GetComponentsInChildren<MeshFilter>(true);
                Collider[] colliders = prefab.GetComponentsInChildren<Collider>(true);
                LODGroup lodGroup = prefab.GetComponent<LODGroup>();
                bool hasMaterials = renderers.Length > 0 &&
                                    renderers.All(r => r.sharedMaterials.Length > 0 &&
                                                       r.sharedMaterials.All(m => m != null));
                bool hasGeometry = filters.Any(f => f.sharedMesh != null &&
                                                    f.sharedMesh.vertexCount >= 3);
                bool colliderValid = colliders.Length > 0 &&
                    colliders.Any(c =>
                        (c is BoxCollider box && box.size.sqrMagnitude > 0.0001f) ||
                        (c is MeshCollider meshCollider && meshCollider.sharedMesh != null &&
                         meshCollider.sharedMesh.vertexCount >= 3));
                bool lodValid = !spec.IsHero ||
                                (lodGroup != null && lodGroup.GetLODs().Length >= 2);
                bool isValid = hasMaterials && hasGeometry && colliderValid && lodValid;

                if (isValid)
                {
                    valid++;
                    lines.Add("PASS | " + spec.Id + " | renderers=" + renderers.Length +
                              " | colliders=" + colliders.Length +
                              " | LODs=" + (lodGroup != null ? lodGroup.GetLODs().Length.ToString() : "n/a"));
                }
                else
                {
                    invalid++;
                    lines.Add("FAIL | " + spec.Id + " | renderers=" + renderers.Length +
                              " | geometry=" + hasGeometry +
                              " | materials=" + hasMaterials +
                              " | colliders=" + colliders.Length +
                              " | lod=" + lodValid);
                }
            }

            lines.Add("");
            lines.Add("SUMMARY | pass=" + valid + " | missing=" + missing + " | fail=" + invalid);
            lines.Add("This validator checks imported prefab structure, not visual art quality or device performance.");
            EnsureFolder("Assets/Generated");
            EnsureFolder(OutputRoot);
            EnsureFolder(ReportRoot);
            File.WriteAllLines(ReportRoot + "/ValidationReport.txt", lines);
            AssetDatabase.Refresh();

            if (missing == 0 && invalid == 0)
                Debug.Log("[Caspian Trawler] VALIDATION PASS: " + valid + " prefabs.");
            else
                Debug.LogError("[Caspian Trawler] VALIDATION INCOMPLETE: pass=" + valid +
                               ", missing=" + missing + ", invalid=" + invalid);
        }

        private static GameObject LoadImportedRoot(string path)
        {
            GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (root != null) return root;

            return AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<GameObject>()
                .OrderByDescending(go => go.transform.childCount)
                .FirstOrDefault();
        }

        private static List<Transform> FindMatchingMeshes(Transform root, string[] prefixes)
        {
            return root.GetComponentsInChildren<Transform>(true)
                .Where(t => t != root &&
                            prefixes.Any(prefix => t.name.StartsWith(prefix, StringComparison.Ordinal)) &&
                            t.GetComponent<MeshFilter>() != null &&
                            t.GetComponent<MeshFilter>().sharedMesh != null &&
                            t.GetComponent<MeshRenderer>() != null)
                .OrderBy(t => t.name, StringComparer.Ordinal)
                .ToList();
        }

        private static GameObject ExtractAsset(
            Transform sourceRoot, List<Transform> sourceNodes, AssetSpec spec)
        {
            GameObject root = new GameObject("DE_RB_" + spec.Id);
            List<MeshRenderer> createdRenderers = new List<MeshRenderer>();
            Matrix4x4 rootWorldToLocal = sourceRoot.worldToLocalMatrix;

            try
            {
                foreach (Transform sourceNode in sourceNodes)
                {
                    MeshFilter sourceFilter = sourceNode.GetComponent<MeshFilter>();
                    MeshRenderer sourceRenderer = sourceNode.GetComponent<MeshRenderer>();
                    if (sourceFilter == null || sourceFilter.sharedMesh == null || sourceRenderer == null)
                        continue;

                    Matrix4x4 localMatrix = rootWorldToLocal * sourceNode.localToWorldMatrix;
                    GameObject child = new GameObject(sourceNode.name);
                    child.transform.SetParent(root.transform, false);
                    child.transform.localPosition = localMatrix.GetColumn(3);
                    child.transform.localRotation = localMatrix.rotation;
                    child.transform.localScale = localMatrix.lossyScale;

                    MeshFilter filter = child.AddComponent<MeshFilter>();
                    filter.sharedMesh = sourceFilter.sharedMesh;
                    MeshRenderer renderer = child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials = sourceRenderer.sharedMaterials;
                    renderer.shadowCastingMode = sourceRenderer.shadowCastingMode;
                    renderer.receiveShadows = sourceRenderer.receiveShadows;
                    renderer.lightProbeUsage = sourceRenderer.lightProbeUsage;
                    renderer.reflectionProbeUsage = sourceRenderer.reflectionProbeUsage;
                    renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
                    createdRenderers.Add(renderer);
                }

                if (createdRenderers.Count == 0)
                    return null;

                CombineStaticMeshes(root, spec.Id);
                int collisionProxyCount = AddCollisionProxies(sourceRoot, root, spec, rootWorldToLocal);
                if (collisionProxyCount > 0)
                    Debug.Log("[Caspian Trawler] Imported " + collisionProxyCount +
                              " authored collision proxy/proxies for " + spec.Id + ".");
                createdRenderers = root.GetComponentsInChildren<MeshRenderer>(true).ToList();
                Bounds localBounds = CalculateLocalBounds(createdRenderers, root.transform);
                Vector3 pivotOffset = localBounds.center;
                foreach (Transform child in root.transform)
                    child.localPosition -= pivotOffset;

                AddColliders(root, createdRenderers, spec, localBounds, pivotOffset);
                ConfigureHeroLods(root, spec, createdRenderers);

                foreach (Transform child in root.transform)
                {
                    GameObjectUtility.SetStaticEditorFlags(
                        child.gameObject,
                        StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                }

                root.transform.position = Vector3.zero;
                root.transform.rotation = Quaternion.identity;
                root.transform.localScale = Vector3.one;
                root.name = "DE_RB_" + spec.Id;
                root.tag = "Untagged";
                root.layer = 0;

                return root;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                UnityEngine.Object.DestroyImmediate(root);
                return null;
            }
        }

        /// <summary>
        /// Combines static, single-material detail meshes into small per-material chunks.
        /// LOD source meshes are deliberately excluded so the LODGroup retains its own renderers.
        /// The 40k-vertex ceiling keeps each combined mesh on 16-bit indices for broad mobile support.
        /// </summary>
        private static void CombineStaticMeshes(GameObject root, string assetId)
        {
            const int maxVerticesPerChunk = 40000;
            var candidates = root.GetComponentsInChildren<MeshRenderer>(true)
                .Select(renderer => new
                {
                    Renderer = renderer,
                    Filter = renderer.GetComponent<MeshFilter>(),
                    Materials = renderer.sharedMaterials
                })
                .Where(x => x.Filter != null && x.Filter.sharedMesh != null &&
                            x.Materials != null && x.Materials.Length == 1 &&
                            x.Materials[0] != null &&
                            !x.Renderer.name.Contains("_LOD0") &&
                            !x.Renderer.name.Contains("_LOD1") &&
                            !x.Renderer.name.Contains("_LOD2"))
                .GroupBy(x => x.Materials[0]);

            foreach (var materialGroup in candidates)
            {
                var chunk = new List<CombineInstance>();
                var chunkSources = new List<GameObject>();
                int vertexCount = 0;
                int chunkIndex = 0;

                Action flush = () =>
                {
                    if (chunk.Count == 0) return;
                    Mesh combined = new Mesh
                    {
                        name = "DE_RB_" + assetId + "_" + SafeName(materialGroup.Key.name) +
                               "_" + chunkIndex.ToString("00")
                    };
                    combined.indexFormat = IndexFormat.UInt16;
                    combined.CombineMeshes(chunk.ToArray(), true, true, false);
                    combined.RecalculateBounds();

                    string meshPath = MeshRoot + "/" + combined.name + "_" +
                                      Guid.NewGuid().ToString("N").Substring(0, 8) + ".asset";
                    AssetDatabase.CreateAsset(combined, meshPath);

                    GameObject merged = new GameObject("COMBINED_" + combined.name);
                    merged.transform.SetParent(root.transform, false);
                    merged.AddComponent<MeshFilter>().sharedMesh = combined;
                    MeshRenderer renderer = merged.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = materialGroup.Key;
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                    renderer.receiveShadows = true;
                    renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;

                    foreach (GameObject source in chunkSources)
                        if (source != null) UnityEngine.Object.DestroyImmediate(source);

                    chunk.Clear();
                    chunkSources.Clear();
                    vertexCount = 0;
                    chunkIndex++;
                };

                foreach (var item in materialGroup)
                {
                    int vertices = item.Filter.sharedMesh.vertexCount;
                    if (vertices <= 0 || vertices > maxVerticesPerChunk)
                        continue;

                    if (chunk.Count > 0 && vertexCount + vertices > maxVerticesPerChunk)
                        flush();

                    chunk.Add(new CombineInstance
                    {
                        mesh = item.Filter.sharedMesh,
                        transform = root.transform.worldToLocalMatrix *
                                    item.Filter.transform.localToWorldMatrix
                    });
                    chunkSources.Add(item.Renderer.gameObject);
                    vertexCount += vertices;
                }

                flush();
            }
        }

        private static string SafeName(string value)
        {
            foreach (char invalid in Path.GetInvalidFileNameChars())
                value = value.Replace(invalid, '_');
            return value.Replace(' ', '_').Replace('/', '_').Replace('\\', '_');
        }

        private static Bounds CalculateLocalBounds(List<MeshRenderer> renderers, Transform root)
        {
            bool initialized = false;
            Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
            foreach (MeshRenderer renderer in renderers)
            {
                Bounds worldBounds = renderer.bounds;
                Vector3 center = worldBounds.center;
                Vector3 extents = worldBounds.extents;
                for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner = center + Vector3.Scale(extents, new Vector3(x, y, z));
                    Vector3 localCorner = root.InverseTransformPoint(corner);
                    if (!initialized)
                    {
                        bounds = new Bounds(localCorner, Vector3.zero);
                        initialized = true;
                    }
                    else bounds.Encapsulate(localCorner);
                }
            }

            if (!initialized)
                throw new InvalidOperationException("Cannot calculate bounds for an asset with no renderers.");
            return bounds;
        }

        /// <summary>
        /// Reuses the low-poly collision proxies authored in the DCC source instead of
        /// treating visible render geometry as physics. Convex moving props stay under
        /// Unity's 255-triangle convex MeshCollider limit; larger proxies fall back to
        /// a local BoxCollider envelope. The static hero hull remains non-convex.
        /// </summary>
        private static int AddCollisionProxies(
            Transform sourceRoot, GameObject prefabRoot, AssetSpec spec, Matrix4x4 rootWorldToLocal)
        {
            if (spec.CollisionProxyNames == null || spec.CollisionProxyNames.Length == 0)
                return 0;

            Transform[] allTransforms = sourceRoot.GetComponentsInChildren<Transform>(true);
            int created = 0;
            foreach (string proxyName in spec.CollisionProxyNames)
            {
                Transform sourceProxy = allTransforms.FirstOrDefault(t =>
                    string.Equals(t.name, proxyName, StringComparison.Ordinal));
                if (sourceProxy == null)
                {
                    Debug.LogWarning("[Caspian Trawler] Authored collision proxy missing: " + proxyName);
                    continue;
                }

                Matrix4x4 localMatrix = rootWorldToLocal * sourceProxy.localToWorldMatrix;
                GameObject proxy = new GameObject("COL_" + proxyName.Replace("RB_COL_", string.Empty));
                proxy.transform.SetParent(prefabRoot.transform, false);
                Vector4 position = localMatrix.GetColumn(3);
                proxy.transform.localPosition = new Vector3(position.x, position.y, position.z);
                proxy.transform.localRotation = localMatrix.rotation;
                proxy.transform.localScale = localMatrix.lossyScale;

                MeshFilter sourceFilter = sourceProxy.GetComponent<MeshFilter>();
                MeshCollider sourceMeshCollider = sourceProxy.GetComponent<MeshCollider>();
                BoxCollider sourceBoxCollider = sourceProxy.GetComponent<BoxCollider>();
                Mesh mesh = sourceFilter != null ? sourceFilter.sharedMesh :
                            sourceMeshCollider != null ? sourceMeshCollider.sharedMesh : null;

                if (mesh != null && mesh.vertexCount >= 3)
                {
                    int triangleCount = mesh.triangles.Length / 3;
                    if (!spec.ConvexCollisionProxies || triangleCount <= 255)
                    {
                        MeshCollider collider = proxy.AddComponent<MeshCollider>();
                        collider.sharedMesh = mesh;
                        collider.convex = spec.ConvexCollisionProxies;
                        collider.isTrigger = sourceMeshCollider != null && sourceMeshCollider.isTrigger;
                        if (sourceMeshCollider != null)
                            collider.sharedMaterial = sourceMeshCollider.sharedMaterial;
                    }
                    else
                    {
                        BoxCollider collider = proxy.AddComponent<BoxCollider>();
                        collider.center = mesh.bounds.center;
                        collider.size = Vector3.Max(mesh.bounds.size, Vector3.one * 0.02f);
                        collider.isTrigger = sourceMeshCollider != null && sourceMeshCollider.isTrigger;
                    }
                    created++;
                }
                else if (sourceBoxCollider != null)
                {
                    BoxCollider collider = proxy.AddComponent<BoxCollider>();
                    collider.center = sourceBoxCollider.center;
                    collider.size = sourceBoxCollider.size;
                    collider.isTrigger = sourceBoxCollider.isTrigger;
                    collider.sharedMaterial = sourceBoxCollider.sharedMaterial;
                    created++;
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(proxy);
                    Debug.LogWarning("[Caspian Trawler] Collision proxy has no supported collider geometry: " + proxyName);
                }
            }

            return created;
        }

        private static void AddColliders(
            GameObject root, List<MeshRenderer> renderers, AssetSpec spec,
            Bounds originalBounds, Vector3 pivotOffset)
        {
            // Prefer authored proxy geometry. Only synthesize conservative bounds
            // when the DCC source has no collision proxy for this asset family.
            if (root.GetComponentsInChildren<Collider>(true).Length > 0)
                return;

            if (spec.AddHullMeshCollider)
            {
                MeshFilter hull = root.GetComponentsInChildren<MeshFilter>(true)
                    .FirstOrDefault(f => f.name == "RB_HERO_Hull_WeldedSteel_LOD0");
                if (hull != null && hull.sharedMesh != null)
                {
                    GameObject hullCollisionObject = new GameObject("COL_Hull_Static");
                    hullCollisionObject.transform.SetParent(root.transform, false);
                    hullCollisionObject.transform.localPosition = hull.transform.localPosition;
                    hullCollisionObject.transform.localRotation = hull.transform.localRotation;
                    hullCollisionObject.transform.localScale = hull.transform.localScale;
                    MeshCollider hullCollider = hullCollisionObject.AddComponent<MeshCollider>();
                    hullCollider.sharedMesh = hull.sharedMesh;
                    hullCollider.convex = false;
                }

                MeshRenderer cabin = renderers.FirstOrDefault(r =>
                    r.name == "RB_HERO_Wheelhouse_WornSteel_LOD0");
                if (cabin != null)
                {
                    BoxCollider cabinCollider = root.AddComponent<BoxCollider>();
                    Bounds b = cabin.bounds;
                    // Child renderers have already been recentered by pivotOffset; do not subtract it twice.
                    cabinCollider.center = root.transform.InverseTransformPoint(b.center);
                    cabinCollider.size = b.size;
                }

                return;
            }

            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = originalBounds.center - pivotOffset;
            box.size = Vector3.Max(originalBounds.size * 0.94f, Vector3.one * 0.05f);
        }

        private static void ConfigureHeroLods(
            GameObject root, AssetSpec spec, List<MeshRenderer> renderers)
        {
            if (!spec.IsHero) return;

            // All static combined detail is assigned to LOD0 only. It disappears with
            // the authored low-detail hull/wheelhouse meshes at LOD1 and LOD2.
            Renderer[] lod0 = renderers
                .Where(r => r.name.Contains("_LOD0") || r.name.StartsWith("COMBINED_", StringComparison.Ordinal))
                .Cast<Renderer>().ToArray();
            Renderer[] lod1 = renderers.Where(r => r.name.Contains("_LOD1")).Cast<Renderer>().ToArray();
            Renderer[] lod2 = renderers.Where(r => r.name.Contains("_LOD2")).Cast<Renderer>().ToArray();
            if (lod0.Length == 0 || lod1.Length == 0)
            {
                Debug.LogWarning("[Caspian Trawler] Hero LODGroup not created: source GLB did not expose LOD0 and LOD1 renderers.");
                return;
            }

            LODGroup group = root.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = true;
            List<LOD> levels = new List<LOD>
            {
                new LOD(0.62f, lod0),
                new LOD(0.25f, lod1)
            };
            if (lod2.Length > 0) levels.Add(new LOD(0.08f, lod2));
            group.SetLODs(levels.ToArray());
            group.RecalculateBounds();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
#endif