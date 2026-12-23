#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Imports and wraps the generated Red Bay Caspian skiff source without
    /// pretending that LODs, collision or gameplay integration already exist.
    /// The original GLB remains immutable under Assets/ArtSource.
    /// </summary>
    public static class RedBayHeroAssetPipeline
    {
        private const string SourcePath =
            "Assets/ArtSource/RedBay/Generated/DE_RB_CaspianFishingSkiff_Hero_Tripo.glb";
        private const string PrefabFolder = "Assets/Generated/RedBayHero/Prefabs";
        private const string PrefabPath =
            PrefabFolder + "/DE_RB_CaspianFishingSkiff_Hero.prefab";

        private sealed class MeshAudit
        {
            public int MeshCount;
            public int RendererCount;
            public int MaterialCount;
            public int TexturedMaterialCount;
            public long TriangleCount;
            public int MissingUvMeshes;
            public int MissingNormalMeshes;
            public Bounds Bounds;
            public bool HasBounds;
        }

        [MenuItem("DEAD-EARTH/Production/Validate Red Bay Tripo Hero GLB")]
        public static void ValidateSource()
        {
            if (!EnsureSourceFile()) return;

            AssetDatabase.ImportAsset(SourcePath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath);
            if (source == null)
            {
                UnityEngine.Object[] objects = AssetDatabase.LoadAllAssetsAtPath(SourcePath);
                string[] types = Array.ConvertAll(objects, item =>
                    item == null ? "<null>" : item.GetType().FullName + " (" + item.name + ")");
                Debug.LogError("[Red Bay Hero] glTFast did not expose a GameObject main asset at " +
                               SourcePath + ". Imported sub-assets: " + string.Join(", ", types));
                return;
            }

            MeshAudit audit = InspectHierarchy(source);
            LogAudit(audit, SourcePath);

            if (audit.MeshCount == 0 || audit.RendererCount == 0 || !audit.HasBounds)
                Debug.LogError("[Red Bay Hero] Source is not a usable renderable hierarchy.");
            else if (audit.MissingUvMeshes > 0 || audit.MissingNormalMeshes > 0)
                Debug.LogWarning("[Red Bay Hero] Geometry data needs review. No automatic UV or normal repair was applied.");
            else
                Debug.Log("[Red Bay Hero] Source structure passed the automated mesh/material audit. " +
                          "This does not certify visual quality, scale, LODs, collision or Android performance.");
        }

        [MenuItem("DEAD-EARTH/Production/Create Red Bay Hero Prefab Wrapper")]
        public static void CreateHeroPrefabWrapper()
        {
            if (!EnsureSourceFile()) return;

            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
            {
                Debug.LogWarning("[Red Bay Hero] Preserved existing prefab: " + PrefabPath +
                                 ". Remove or rename it deliberately before rebuilding.");
                return;
            }

            AssetDatabase.ImportAsset(SourcePath, ImportAssetOptions.ForceSynchronousImport);
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath);
            if (source == null)
            {
                Debug.LogError("[Red Bay Hero] GLB source has not imported as a GameObject. " +
                               "Check the glTFast importer in the Inspector.");
                return;
            }

            MeshAudit audit = InspectHierarchy(source);
            if (audit.MeshCount == 0 || audit.RendererCount == 0 || !audit.HasBounds)
            {
                Debug.LogError("[Red Bay Hero] Refusing to create a wrapper around an empty/invalid GLB hierarchy.");
                return;
            }

            EnsureFolder("Assets/Generated");
            EnsureFolder("Assets/Generated/RedBayHero");
            EnsureFolder(PrefabFolder);

            GameObject wrapper = new GameObject("DE_RB_CaspianFishingSkiff_Hero");
            try
            {
                wrapper.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                wrapper.transform.localScale = Vector3.one;

                GameObject artSource = UnityEngine.Object.Instantiate(source);
                artSource.name = "ART_SOURCE_Tripo_H3_1";
                artSource.transform.SetParent(wrapper.transform, false);
                artSource.transform.localPosition = Vector3.zero;
                artSource.transform.localRotation = Quaternion.identity;
                artSource.transform.localScale = Vector3.one;

                PrefabUtility.SaveAsPrefabAsset(wrapper, PrefabPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                GameObject saved = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (saved == null)
                    Debug.LogError("[Red Bay Hero] Prefab save returned without a loadable asset: " + PrefabPath);
                else
                    Debug.Log("[Red Bay Hero] Created source wrapper: " + PrefabPath +
                              ". Meshes=" + audit.MeshCount + ", triangles=" + audit.TriangleCount +
                              ", bounds=" + audit.Bounds.size.ToString("F3") + " Unity units. " +
                              "No LODGroup or Collider was fabricated; both remain explicit production gates.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(wrapper);
            }
        }

        [MenuItem("DEAD-EARTH/Production/Validate Red Bay Hero Prefab Wrapper")]
        public static void ValidatePrefabWrapper()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogError("[Red Bay Hero] Wrapper prefab is missing. Run Create Red Bay Hero Prefab Wrapper first.");
                return;
            }

            MeshAudit audit = InspectHierarchy(prefab);
            LogAudit(audit, PrefabPath);

            LODGroup[] lods = prefab.GetComponentsInChildren<LODGroup>(true);
            Collider[] colliders = prefab.GetComponentsInChildren<Collider>(true);
            Debug.LogWarning("[Red Bay Hero] LODGroup count=" + lods.Length +
                             ", Collider count=" + colliders.Length +
                             ". Zero is intentional at this stage: do not mark the hero runtime-ready until " +
                             "authored LOD meshes and reviewed collision proxies are supplied.");
        }

        private static bool EnsureSourceFile()
        {
            if (File.Exists(SourcePath)) return true;
            Debug.LogError("[Red Bay Hero] Generated GLB is not present at " + SourcePath +
                           ". Check the vendor-redbay-hero-asset GitHub Actions workflow and branch.");
            return false;
        }

        private static MeshAudit InspectHierarchy(GameObject root)
        {
            MeshAudit audit = new MeshAudit();
            var uniqueMeshes = new HashSet<Mesh>();
            var uniqueMaterials = new HashSet<Material>();
            var renderers = root.GetComponentsInChildren<Renderer>(true);

            foreach (Renderer renderer in renderers)
            {
                if (renderer == null) continue;
                audit.RendererCount++;
                if (!audit.HasBounds)
                {
                    audit.Bounds = renderer.bounds;
                    audit.HasBounds = true;
                }
                else audit.Bounds.Encapsulate(renderer.bounds);

                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null || !uniqueMaterials.Add(material)) continue;
                    audit.MaterialCount++;
                    if (material.GetTexturePropertyNames().Length > 0)
                        audit.TexturedMaterialCount++;
                }
            }

            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter == null || filter.sharedMesh == null || !uniqueMeshes.Add(filter.sharedMesh)) continue;
                AccumulateMesh(filter.sharedMesh, audit);
            }

            foreach (SkinnedMeshRenderer renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (renderer == null || renderer.sharedMesh == null || !uniqueMeshes.Add(renderer.sharedMesh)) continue;
                AccumulateMesh(renderer.sharedMesh, audit);
            }

            audit.MeshCount = uniqueMeshes.Count;
            return audit;
        }

        private static void AccumulateMesh(Mesh mesh, MeshAudit audit)
        {
            if (mesh.vertexCount <= 0) return;
            for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
                audit.TriangleCount += (long)mesh.GetIndexCount(subMesh) / 3L;

            if (mesh.uv == null || mesh.uv.Length != mesh.vertexCount)
                audit.MissingUvMeshes++;
            if (mesh.normals == null || mesh.normals.Length != mesh.vertexCount)
                audit.MissingNormalMeshes++;
        }

        private static void LogAudit(MeshAudit audit, string path)
        {
            Debug.Log("[Red Bay Hero] Audit: " + path +
                      " | meshes=" + audit.MeshCount +
                      " | renderers=" + audit.RendererCount +
                      " | triangles=" + audit.TriangleCount +
                      " | materials=" + audit.MaterialCount +
                      " | texturedMaterials=" + audit.TexturedMaterialCount +
                      " | missingUV=" + audit.MissingUvMeshes +
                      " | missingNormals=" + audit.MissingNormalMeshes +
                      " | bounds=" + (audit.HasBounds ? audit.Bounds.size.ToString("F3") : "none"));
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
