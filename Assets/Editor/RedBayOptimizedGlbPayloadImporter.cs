#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Restores the R63 lossless GLB bytes from the RGBA8 PNG transport payload,
    /// verifies SHA-256 and the required glTF extensions, then imports the result
    /// through the project's pinned glTFast ScriptedImporter. No gameplay scene is
    /// modified by this source-import action.
    /// </summary>
    public static class RedBayOptimizedGlbPayloadImporter
    {
        private const string OutputPath =
            "Assets/ArtSource/RedBay/Generated/RedBay_OpenWorld_Optimized_R63.glb";
        private const int PayloadHeaderBytes = 52;
        private static readonly byte[] PayloadMagic =
            { (byte)'D', (byte)'E', (byte)'R', (byte)'B', (byte)'G', (byte)'L', (byte)'B', (byte)'1' };

        [MenuItem("DEAD-EARTH/Production/Import Optimized Red Bay R63 GLB Payload")]
        public static void ImportPayload()
        {
            string pngPath = EditorUtility.OpenFilePanel(
                "Select RedBay_R63_Optimized_GLTF_Payload.png", string.Empty, "png");
            if (string.IsNullOrEmpty(pngPath)) return;

            try
            {
                byte[] pngBytes = File.ReadAllBytes(pngPath);
                byte[] glbBytes = DecodePayloadPng(pngBytes);

                string absoluteOutput = Path.GetFullPath(OutputPath);
                string outputDirectory = Path.GetDirectoryName(absoluteOutput);
                if (string.IsNullOrEmpty(outputDirectory))
                    throw new InvalidOperationException("Could not resolve GLB output folder.");
                Directory.CreateDirectory(outputDirectory);

                if (File.Exists(absoluteOutput) && !EditorUtility.DisplayDialog(
                    "Replace optimized Red Bay GLB?",
                    "This replaces the generated R63 source file only. It does not modify Chapter01.unity or any placed scene instances.\n\n" + OutputPath,
                    "Replace GLB", "Cancel"))
                    return;

                string temporaryPath = absoluteOutput + ".tmp";
                string backupPath = absoluteOutput + ".r63-backup";
                File.WriteAllBytes(temporaryPath, glbBytes);
                try
                {
                    if (File.Exists(absoluteOutput))
                    {
                        File.Copy(absoluteOutput, backupPath, true);
                        File.Delete(absoluteOutput);
                    }
                    File.Move(temporaryPath, absoluteOutput);
                    if (File.Exists(backupPath)) File.Delete(backupPath);
                }
                catch
                {
                    if (File.Exists(backupPath))
                    {
                        if (File.Exists(absoluteOutput)) File.Delete(absoluteOutput);
                        File.Move(backupPath, absoluteOutput);
                    }
                    throw;
                }
                finally
                {
                    if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
                }

                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.ImportAsset(OutputPath, ImportAssetOptions.ForceSynchronousImport);

                GameObject importedRoot = AssetDatabase.LoadAssetAtPath<GameObject>(OutputPath);
                if (importedRoot == null)
                {
                    UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(OutputPath);
                    string summary = string.Join(", ", subAssets.Select(x =>
                        x == null ? "<null>" : x.GetType().Name + "(" + x.name + ")").ToArray());
                    throw new InvalidOperationException(
                        "glTFast did not expose a GameObject main asset. Imported sub-assets: " + summary +
                        ". Check the Unity Console for importer/extension errors.");
                }

                MeshFilter[] filters = importedRoot.GetComponentsInChildren<MeshFilter>(true);
                SkinnedMeshRenderer[] skinned = importedRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Renderer[] renderers = importedRoot.GetComponentsInChildren<Renderer>(true);
                var meshes = new HashSet<Mesh>();
                var materials = new HashSet<Material>();
                long triangles = 0;
                int missingUv = 0;
                int missingNormals = 0;

                foreach (MeshFilter filter in filters)
                {
                    if (filter == null || filter.sharedMesh == null || !meshes.Add(filter.sharedMesh)) continue;
                    AuditMesh(filter.sharedMesh, ref triangles, ref missingUv, ref missingNormals);
                }
                foreach (SkinnedMeshRenderer renderer in skinned)
                {
                    if (renderer == null || renderer.sharedMesh == null || !meshes.Add(renderer.sharedMesh)) continue;
                    AuditMesh(renderer.sharedMesh, ref triangles, ref missingUv, ref missingNormals);
                }
                foreach (Renderer renderer in renderers)
                {
                    if (renderer == null) continue;
                    foreach (Material material in renderer.sharedMaterials)
                        if (material != null) materials.Add(material);
                }

                string report =
                    "GLB verified and imported as an immutable source asset.\n\n" +
                    "Bytes: " + glbBytes.Length.ToString("N0") + "\n" +
                    "Unique meshes: " + meshes.Count + "\n" +
                    "Renderers: " + renderers.Length + "\n" +
                    "Materials: " + materials.Count + "\n" +
                    "Triangles: " + triangles.ToString("N0") + "\n" +
                    "Meshes missing UV0: " + missingUv + "\n" +
                    "Meshes missing normals: " + missingNormals + "\n\n" +
                    "No scene was changed. Review the imported prefab, extension handling, materials, bounds and draw calls before deployment.";

                Debug.Log("[Red Bay R63] " + report.Replace("\n", " | ") + " Source: " + OutputPath);
                EditorUtility.DisplayDialog("Red Bay R63 GLB Import", report, "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Red Bay R63 import failed", exception.Message, "OK");
            }
        }

        private static byte[] DecodePayloadPng(byte[] pngBytes)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!ImageConversion.LoadImage(texture, pngBytes, false))
                    throw new InvalidDataException("Unity could not decode the PNG payload.");

                if (texture.width <= 0 || texture.height <= 0 || texture.width > 8192 || texture.height > 8192)
                    throw new InvalidDataException("Payload PNG dimensions are outside the approved bounds.");

                NativeArray<byte> nativePixels = texture.GetRawTextureData<byte>();
                byte[] pixels = new byte[nativePixels.Length];
                nativePixels.CopyTo(pixels);

                if (TryExtractGlb(pixels, out byte[] glb)) return glb;

                // Unity texture memory can be exposed with the vertical origin reversed.
                byte[] flipped = ReverseRows(pixels, texture.width, texture.height, 4);
                if (TryExtractGlb(flipped, out glb)) return glb;

                throw new InvalidDataException(
                    "The PNG decoded, but neither row orientation produced a valid DERBGLB1 payload. " +
                    "Use the supplied Python extraction script to diagnose the transport file.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static bool TryExtractGlb(byte[] rgbaBytes, out byte[] glb)
        {
            glb = null;
            if (rgbaBytes == null || rgbaBytes.Length < PayloadHeaderBytes) return false;
            for (int i = 0; i < PayloadMagic.Length; i++)
                if (rgbaBytes[i] != PayloadMagic[i]) return false;

            uint version = ReadUInt32LE(rgbaBytes, 8);
            ulong glbLength = ReadUInt64LE(rgbaBytes, 12);
            if (version != 1 || glbLength < 20 || glbLength > (ulong)(rgbaBytes.Length - PayloadHeaderBytes))
                return false;

            int length = checked((int)glbLength);
            var candidate = new byte[length];
            Buffer.BlockCopy(rgbaBytes, PayloadHeaderBytes, candidate, 0, length);

            byte[] expectedHash = new byte[32];
            Buffer.BlockCopy(rgbaBytes, 20, expectedHash, 0, expectedHash.Length);
            byte[] actualHash;
            using (SHA256 sha = SHA256.Create()) actualHash = sha.ComputeHash(candidate);
            if (!FixedTimeEquals(expectedHash, actualHash)) return false;

            if (candidate[0] != (byte)'g' || candidate[1] != (byte)'l' ||
                candidate[2] != (byte)'T' || candidate[3] != (byte)'F') return false;
            if (ReadUInt32LE(candidate, 4) != 2 || ReadUInt32LE(candidate, 8) != (uint)candidate.Length)
                return false;

            // Validate the exact extensions this asset requires before handing it to glTFast.
            uint jsonLength = ReadUInt32LE(candidate, 12);
            uint jsonType = ReadUInt32LE(candidate, 16);
            if (jsonType != 0x4E4F534A || jsonLength == 0 || 20UL + jsonLength > (ulong)candidate.Length)
                return false;

            string json = Encoding.UTF8.GetString(candidate, 20, checked((int)jsonLength))
                .TrimEnd('\0', ' ', '\t', '\r', '\n');
            GltfExtensionManifest manifest = JsonUtility.FromJson<GltfExtensionManifest>(json);
            if (manifest == null || manifest.extensionsUsed == null || manifest.extensionsRequired == null)
                return false;
            if (Array.IndexOf(manifest.extensionsUsed, "EXT_meshopt_compression") < 0 ||
                Array.IndexOf(manifest.extensionsRequired, "EXT_meshopt_compression") < 0 ||
                Array.IndexOf(manifest.extensionsUsed, "EXT_mesh_gpu_instancing") < 0)
                return false;

            glb = candidate;
            return true;
        }

        [Serializable]
        private sealed class GltfExtensionManifest
        {
            public string[] extensionsUsed;
            public string[] extensionsRequired;
        }

        private static void AuditMesh(Mesh mesh, ref long triangles, ref int missingUv, ref int missingNormals)
        {
            for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
                triangles += (long)mesh.GetIndexCount(subMesh) / 3L;
            if (mesh.uv == null || mesh.uv.Length != mesh.vertexCount) missingUv++;
            if (mesh.normals == null || mesh.normals.Length != mesh.vertexCount) missingNormals++;
        }

        private static byte[] ReverseRows(byte[] source, int width, int height, int bytesPerPixel)
        {
            int rowBytes = checked(width * bytesPerPixel);
            if (source.Length != checked(rowBytes * height))
                throw new InvalidDataException("Decoded RGBA byte count does not match PNG dimensions.");

            var result = new byte[source.Length];
            for (int row = 0; row < height; row++)
                Buffer.BlockCopy(source, row * rowBytes, result, (height - 1 - row) * rowBytes, rowBytes);
            return result;
        }

        private static uint ReadUInt32LE(byte[] data, int offset)
        {
            return (uint)data[offset] |
                   ((uint)data[offset + 1] << 8) |
                   ((uint)data[offset + 2] << 16) |
                   ((uint)data[offset + 3] << 24);
        }

        private static ulong ReadUInt64LE(byte[] data, int offset)
        {
            uint low = ReadUInt32LE(data, offset);
            uint high = ReadUInt32LE(data, offset + 4);
            return ((ulong)high << 32) | low;
        }

        private static bool FixedTimeEquals(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length) return false;
            int diff = 0;
            for (int i = 0; i < left.Length; i++) diff |= left[i] ^ right[i];
            return diff == 0;
        }
    }
}
#endif
