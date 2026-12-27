#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Creates a new mesh asset with deterministic vertex masks. The source mesh is
    /// never edited. RGBA channels encode grime, moss propensity, edge wear and
    /// upward-facing water receptivity for RealityImperfectionLit materials.
    /// </summary>
    public static class RealityImperfectionBaker
    {
        private const string OutputRoot = "Assets/Generated/RealityImperfection/Meshes";

        [MenuItem("DEAD-EARTH/Art/Bake Reality Imperfection Masks", false, 220)]
        private static void BakeSelectedMeshes()
        {
            MeshFilter[] filters = Selection.GetFiltered<MeshFilter>(
                SelectionMode.Editable | SelectionMode.Deep);

            if (filters.Length == 0)
            {
                Debug.LogWarning("Select one or more objects with readable MeshFilter meshes before baking.");
                return;
            }

            var affectedPaths = new List<string> { OutputRoot };
            foreach (MeshFilter filter in filters)
            {
                if (!filter) continue;
                string assetPath = filter.sharedMesh
                    ? AssetDatabase.GetAssetPath(filter.sharedMesh)
                    : string.Empty;
                affectedPaths.Add(!string.IsNullOrWhiteSpace(assetPath)
                    ? assetPath
                    : "Scene object: " + filter.gameObject.name);
            }

            if (!EditorDestructiveOperationGuard.Confirm(
                "Create derived vertex-mask meshes and assign them to the selected MeshFilters. " +
                "Source meshes remain unchanged, but selected scene/prefab references will be updated.",
                affectedPaths.ToArray()))
                return;

            EnsureFolder("Assets/Generated");
            EnsureFolder("Assets/Generated/RealityImperfection");
            EnsureFolder(OutputRoot);

            int bakedCount = 0;
            int skippedCount = 0;

            foreach (MeshFilter filter in filters)
            {
                if (!filter || !filter.sharedMesh || !filter.sharedMesh.isReadable)
                {
                    skippedCount++;
                    continue;
                }

                Mesh source = filter.sharedMesh;
                Mesh baked = Object.Instantiate(source);
                baked.name = source.name + "_RealityMasks";

                Color[] masks = BuildMasks(baked, StableSeed(source.name));
                baked.colors = masks;
                baked.UploadMeshData(false);

                string assetPath = AssetDatabase.GenerateUniqueAssetPath(
                    OutputRoot + "/" + Sanitize(source.name) + "_RealityMasks.asset");
                AssetDatabase.CreateAsset(baked, assetPath);

                Undo.RecordObject(filter, "Assign Reality Imperfection mesh");
                filter.sharedMesh = baked;
                EditorUtility.SetDirty(filter);
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                bakedCount++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Reality Imperfection bake complete. Created " + bakedCount +
                " non-destructive mesh asset(s); skipped " + skippedCount +
                " unreadable or missing mesh(es). RGBA = grime / moss / edge wear / water receptivity.");
        }

        [MenuItem("DEAD-EARTH/Art/Bake Reality Imperfection Masks", true)]
        private static bool ValidateBakeSelectedMeshes()
        {
            return Selection.GetFiltered<MeshFilter>(
                SelectionMode.Editable | SelectionMode.Deep).Length > 0;
        }

        private static Color[] BuildMasks(Mesh mesh, int seed)
        {
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            if (normals == null || normals.Length != vertices.Length)
            {
                mesh.RecalculateNormals();
                normals = mesh.normals;
            }

            Color[] colors = new Color[vertices.Length];
            if (vertices.Length == 0)
                return colors;

            float minY = float.PositiveInfinity;
            float maxY = float.NegativeInfinity;
            for (int i = 0; i < vertices.Length; i++)
            {
                minY = Mathf.Min(minY, vertices[i].y);
                maxY = Mathf.Max(maxY, vertices[i].y);
            }

            // Estimate sharp edges from incident face-normal disagreement.
            // This computation runs only in the editor bake step.
            float[] edgeSum = new float[vertices.Length];
            int[] edgeCount = new int[vertices.Length];
            int[] triangles = mesh.triangles;
            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                int a = triangles[i];
                int b = triangles[i + 1];
                int c = triangles[i + 2];
                Vector3 faceNormal = Vector3.Cross(
                    vertices[b] - vertices[a], vertices[c] - vertices[a]).normalized;

                AccumulateEdge(a, faceNormal, normals, edgeSum, edgeCount);
                AccumulateEdge(b, faceNormal, normals, edgeSum, edgeCount);
                AccumulateEdge(c, faceNormal, normals, edgeSum, edgeCount);
            }

            float heightRange = Mathf.Max(0.0001f, maxY - minY);
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 vertex = vertices[i];
                Vector3 normal = normals[i].sqrMagnitude > 0.0001f
                    ? normals[i].normalized
                    : Vector3.up;

                float height01 = Mathf.Clamp01((vertex.y - minY) / heightRange);
                float lowZone = 1f - Mathf.SmoothStep(0.08f, 0.46f, height01);
                float noise = Hash01(vertex, seed);

                float verticalExposure = 1f - Mathf.Abs(normal.y);
                float moss = Mathf.Clamp01(
                    lowZone * 0.34f + verticalExposure * 0.38f + noise * 0.12f);
                float edgeDisagreement = edgeCount[i] > 0
                    ? edgeSum[i] / edgeCount[i]
                    : 0f;
                float creaseAccumulation = Mathf.Clamp01(edgeDisagreement * 1.8f);
                float grime = Mathf.Clamp01(
                    lowZone * (0.66f + noise * 0.34f) + creaseAccumulation * 0.18f);
                float edgeWear = Mathf.Clamp01(
                    (edgeDisagreement - 0.025f) * 2.8f + noise * 0.045f);
                float waterReceptivity = Mathf.Clamp01(
                    (normal.y - 0.58f) * 2.25f) * (0.78f + noise * 0.22f);

                colors[i] = new Color(grime, moss, edgeWear, waterReceptivity);
            }

            return colors;
        }

        private static void AccumulateEdge(
            int index, Vector3 faceNormal, Vector3[] normals,
            float[] sums, int[] counts)
        {
            float agreement = Mathf.Clamp01(Vector3.Dot(
                faceNormal, normals[index].sqrMagnitude > 0.0001f
                    ? normals[index].normalized
                    : Vector3.up));
            sums[index] += 1f - agreement;
            counts[index]++;
        }

        private static float Hash01(Vector3 value, int seed)
        {
            float dot = value.x * 127.1f + value.y * 311.7f +
                value.z * 74.7f + seed * 0.0137f;
            float hash = Mathf.Sin(dot) * 43758.5453f;
            return hash - Mathf.Floor(hash);
        }

        private static int StableSeed(string value)
        {
            unchecked
            {
                int hash = 23;
                for (int i = 0; i < value.Length; i++)
                    hash = hash * 31 + value[i];
                return hash;
            }
        }

        private static string Sanitize(string value)
        {
            foreach (char invalid in Path.GetInvalidFileNameChars())
                value = value.Replace(invalid, '_');
            return value.Replace('/', '_').Replace('\\', '_');
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string folder = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif