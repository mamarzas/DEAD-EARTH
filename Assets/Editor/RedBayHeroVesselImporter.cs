#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Imports the Red Bay Caspian hero vessel GLB as a reusable prefab.
    /// Builds Unity LODGroups from the exported LOD0/LOD1/LOD2 node hierarchy
    /// and adds conservative compound box-collider proxies for a static wreck.
    /// This tool never opens or saves mission scenes.
    /// </summary>
    public static class RedBayHeroVesselImporter
    {
        private const string SourceGlb =
            "Assets/ArtSource/RedBay/HeroVessel/DE_RB_Caspian_Fishing_Vessel_Hero.glb";
        private const string OutputRoot = "Assets/Generated/RedBayHeroVessel";
        private const string PrefabRoot = OutputRoot + "/Prefabs";
        private const string PrefabPath =
            PrefabRoot + "/DE_RB_Caspian_Fishing_Vessel_Hero.prefab";

        private const float Lod0Height = 0.58f;
        private const float Lod1Height = 0.22f;
        private const float Lod2Height = 0.035f;

        [MenuItem("DEAD-EARTH/Production/Create Red Bay Hero Vessel Prefab")]
        public static void CreatePrefab()
        {
            if (!System.IO.File.Exists(SourceGlb))
            {
                Debug.LogError(
                    "[Red Bay Hero Vessel] GLB source is missing. Download the R06 GLB " +
                    "from the Red Bay 3D Jutsu delivery and place it at: " + SourceGlb);
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
            {
                Debug.LogWarning(
                    "[Red Bay Hero Vessel] Existing prefab preserved; no overwrite performed: " +
                    PrefabPath);
                return;
            }

            AssetDatabase.ImportAsset(
                SourceGlb,
                ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SourceGlb);
            if (source == null)
            {
                Debug.LogError(
                    "[Red Bay Hero Vessel] glTFast did not expose a GameObject for the GLB. " +
                    "Inspect the GLB importer errors before trying again.");
                return;
            }

            EnsureFolder("Assets/Generated");
            EnsureFolder(OutputRoot);
            EnsureFolder(PrefabRoot);

            GameObject wrapper = new GameObject("DE_RB_Caspian_Fishing_Vessel_Hero");
            try
            {
                GameObject model = PrefabUtility.InstantiatePrefab(source) as GameObject;
                if (model == null)
                    model = UnityEngine.Object.Instantiate(source);

                model.name = "Vessel_GLB_Source";
                model.transform.SetParent(wrapper.transform, false);

                RedBayHeroVesselMetadata metadata =
                    wrapper.AddComponent<RedBayHeroVesselMetadata>();
                metadata.assetId = "RED_BAY_CASPIAN_FISHING_VESSEL_R06";
                metadata.artRevision = "R06";
                metadata.lengthMeters = 7.47f;
                metadata.beamMeters = 2.38f;
                metadata.maxHeightMeters = 4.9f;
                metadata.forwardAxis = "+X";
                metadata.isStaticEnvironmentAsset = true;

                int lodGroups = BuildLodGroups(model.transform);
                int colliders = BuildCollisionProxies(model.transform);

                ConfigureRenderers(model);
                GameObjectUtility.SetStaticEditorFlags(
                    wrapper,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);

                if (lodGroups < 3)
                {
                    Debug.LogWarning(
                        "[Red Bay Hero Vessel] Only " + lodGroups +
                        " module LODGroups were found. Verify the GLB contains the expected " +
                        "LOD0/LOD1/LOD2 nodes before scene placement.");
                }

                bool success;
                PrefabUtility.SaveAsPrefabAsset(wrapper, PrefabPath, out success);
                if (!success)
                {
                    Debug.LogError("[Red Bay Hero Vessel] Prefab save failed: " + PrefabPath);
                    return;
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log(
                    "[Red Bay Hero Vessel] Prefab created: " + PrefabPath +
                    " | LODGroups=" + lodGroups +
                    " | collider proxies=" + colliders +
                    " | mission scenes modified=0");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(wrapper);
            }
        }

        [MenuItem("DEAD-EARTH/Production/Validate Red Bay Hero Vessel Prefab")]
        public static void ValidatePrefab()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogError(
                    "[Red Bay Hero Vessel] Prefab is not built. Run Create Red Bay Hero Vessel Prefab.");
                return;
            }

            int lodGroups = 0;
            int invalidLods = 0;
            foreach (LODGroup group in prefab.GetComponentsInChildren<LODGroup>(true))
            {
                lodGroups++;
                LOD[] lods = group.GetLODs();
                if (lods.Length < 2)
                {
                    invalidLods++;
                    Debug.LogError("[Red Bay Hero Vessel] LODGroup has fewer than two levels: " +
                                   group.name);
                    continue;
                }

                for (int i = 0; i < lods.Length; i++)
                {
                    if (lods[i].renderers == null || lods[i].renderers.Length == 0)
                    {
                        invalidLods++;
                        Debug.LogError("[Red Bay Hero Vessel] Empty LOD" + i + " renderer set: " +
                                       group.name);
                    }
                }
            }

            Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
            int missingMaterials = 0;
            int missingMesh = 0;
            int meshesWithUv = 0;
            int triangleCount = 0;

            foreach (Renderer renderer in renderers)
            {
                Material[] materials = renderer.sharedMaterials;
                if (materials == null || materials.Length == 0)
                {
                    missingMaterials++;
                }
                else
                {
                    foreach (Material material in materials)
                        if (material == null) missingMaterials++;
                }

                Mesh mesh = GetMesh(renderer);
                if (mesh == null) continue;
                triangleCount += mesh.triangles.Length / 3;
                if (mesh.uv != null && mesh.uv.Length == mesh.vertexCount)
                    meshesWithUv++;
                else
                    missingMesh++;
            }

            BoxCollider[] colliders = prefab.GetComponentsInChildren<BoxCollider>(true);
            RedBayHeroVesselMetadata metadata =
                prefab.GetComponent<RedBayHeroVesselMetadata>();

            bool pass = lodGroups >= 3 && invalidLods == 0 &&
                        renderers.Length > 0 && missingMaterials == 0 &&
                        missingMesh == 0 && colliders.Length >= 3 && metadata != null;

            string report =
                "[Red Bay Hero Vessel] " + (pass ? "VALIDATION PASS" : "VALIDATION FAIL") +
                " | LODGroups=" + lodGroups +
                " | renderers=" + renderers.Length +
                " | meshesWithUV=" + meshesWithUv +
                " | triangles=" + triangleCount +
                " | BoxColliders=" + colliders.Length +
                " | missingMaterials=" + missingMaterials +
                " | missingUV=" + missingMesh +
                " | invalidLODs=" + invalidLods;

            if (pass) Debug.Log(report, prefab);
            else Debug.LogError(report, prefab);
        }

        private static int BuildLodGroups(Transform modelRoot)
        {
            int built = 0;
            Transform[] nodes = modelRoot.GetComponentsInChildren<Transform>(true);
            foreach (Transform node in nodes)
            {
                Transform lod0 = FindDirectChild(node, "LOD0");
                Transform lod1 = FindDirectChild(node, "LOD1");
                Transform lod2 = FindDirectChild(node, "LOD2");
                if (lod0 == null || lod1 == null) continue;

                Renderer[] high = lod0.GetComponentsInChildren<Renderer>(true);
                Renderer[] medium = lod1.GetComponentsInChildren<Renderer>(true);
                Renderer[] low = lod2 != null
                    ? lod2.GetComponentsInChildren<Renderer>(true)
                    : Array.Empty<Renderer>();

                if (high.Length == 0 || medium.Length == 0)
                {
                    Debug.LogWarning(
                        "[Red Bay Hero Vessel] Skipping incomplete LOD hierarchy: " + node.name);
                    continue;
                }

                List<LOD> levels = new List<LOD>
                {
                    new LOD(Lod0Height, high),
                    new LOD(Lod1Height, medium)
                };
                if (low.Length > 0)
                    levels.Add(new LOD(Lod2Height, low));

                LODGroup group = node.GetComponent<LODGroup>();
                if (group == null) group = node.gameObject.AddComponent<LODGroup>();
                group.fadeMode = LODFadeMode.CrossFade;
                group.animateCrossFading = false;
                group.SetLODs(levels.ToArray());
                group.RecalculateBounds();
                built++;
            }
            return built;
        }

        private static int BuildCollisionProxies(Transform modelRoot)
        {
            int count = 0;
            Transform hull = FindDescendant(modelRoot, "MODULE_01_Hull_7p6m");
            Transform deck = FindDescendant(modelRoot, "MODULE_02_Deck_And_Gunwales");
            Transform wheelhouse = FindDescendant(modelRoot, "MODULE_03_Wheelhouse_Assembly");

            if (hull != null)
            {
                AddBoxCollider(hull, "COL_Hull_Main", new Vector3(0f, 0.02f, 0f),
                    new Vector3(7.35f, 0.86f, 2.12f));
                AddBoxCollider(hull, "COL_Hull_Bow", new Vector3(2.75f, 0.16f, 0f),
                    new Vector3(1.55f, 0.62f, 1.22f));
                count += 2;
            }

            if (deck != null)
            {
                AddBoxCollider(deck, "COL_Deck_Walkable", new Vector3(-0.15f, 0.53f, 0f),
                    new Vector3(6.7f, 0.16f, 1.70f));
                count++;
            }

            if (wheelhouse != null)
            {
                AddBoxCollider(wheelhouse, "COL_Wheelhouse", new Vector3(0f, 0.82f, 0f),
                    new Vector3(1.92f, 1.64f, 1.84f));
                count++;
            }

            // Standalone equipment props get inexpensive bounds colliders, never MeshColliders.
            Transform[] transforms = modelRoot.GetComponentsInChildren<Transform>(true);
            foreach (Transform node in transforms)
            {
                if (!node.name.StartsWith("PROP_RB_", StringComparison.Ordinal)) continue;
                if (node.GetComponentInChildren<Collider>(true) != null) continue;
                Bounds bounds;
                if (!TryGetLocalBounds(node, out bounds)) continue;
                BoxCollider collider = node.gameObject.AddComponent<BoxCollider>();
                collider.center = bounds.center;
                collider.size = Vector3.Max(bounds.size, Vector3.one * 0.05f);
                collider.name = "COL_" + node.name;
                count++;
            }
            return count;
        }

        private static void AddBoxCollider(
            Transform owner, string colliderName, Vector3 center, Vector3 size)
        {
            BoxCollider collider = owner.gameObject.AddComponent<BoxCollider>();
            collider.name = colliderName;
            collider.center = center;
            collider.size = size;
        }

        private static bool TryGetLocalBounds(Transform owner, out Bounds bounds)
        {
            Renderer[] renderers = owner.GetComponentsInChildren<Renderer>(true);
            bool initialized = false;
            Vector3 min = Vector3.one * float.MaxValue;
            Vector3 max = Vector3.one * float.MinValue;

            foreach (Renderer renderer in renderers)
            {
                Bounds world = renderer.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = new Vector3(
                        (i & 1) == 0 ? world.min.x : world.max.x,
                        (i & 2) == 0 ? world.min.y : world.max.y,
                        (i & 4) == 0 ? world.min.z : world.max.z);
                    Vector3 local = owner.InverseTransformPoint(corner);
                    min = Vector3.Min(min, local);
                    max = Vector3.Max(max, local);
                    initialized = true;
                }
            }

            bounds = initialized
                ? new Bounds((min + max) * 0.5f, max - min)
                : new Bounds(Vector3.zero, Vector3.zero);
            return initialized;
        }

        private static void ConfigureRenderers(GameObject model)
        {
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Object;
            }
        }

        private static Mesh GetMesh(Renderer renderer)
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter != null) return filter.sharedMesh;
            SkinnedMeshRenderer skinned = renderer as SkinnedMeshRenderer;
            return skinned != null ? skinned.sharedMesh : null;
        }

        private static Transform FindDirectChild(Transform parent, string childName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (string.Equals(child.name, childName, StringComparison.Ordinal))
                    return child;
            }
            return null;
        }

        private static Transform FindDescendant(Transform root, string name)
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform transform in transforms)
                if (string.Equals(transform.name, name, StringComparison.Ordinal))
                    return transform;
            return null;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            string leaf = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }

    [DisallowMultipleComponent]
    public sealed class RedBayHeroVesselMetadata : MonoBehaviour
    {
        public string assetId = "RED_BAY_CASPIAN_FISHING_VESSEL_R06";
        public string artRevision = "R06";
        public float lengthMeters = 7.47f;
        public float beamMeters = 2.38f;
        public float maxHeightMeters = 4.9f;
        public string forwardAxis = "+X";
        public bool isStaticEnvironmentAsset = true;
    }
}
#endif
