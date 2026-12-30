using System;
using System.Collections.Generic;
using System.IO;
using DeadEarth.Characters;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadEarth.Editor
{
    /// <summary>
    /// Static content audit for the currently open scene. This is not a GPU/CPU device profile.
    /// Reports Android texture overrides and measurable renderer/mesh complexity without guessing runtime timings.
    /// </summary>
    public static class QuarantineDocksMobileBudgetAudit
    {
        private const string ReportPath = "Library/DEAD-EARTH/Reports/QuarantineDocksMobileAudit.json";

        [Serializable]
        private sealed class TextureSample
        {
            public string name;
            public string assetPath;
            public string androidFormat;
            public int width;
            public int height;
            public int androidMaxTextureSize;
            public int androidEffectiveWidth;
            public int androidEffectiveHeight;
            public bool androidOverride;
            public bool mipmapEnabled;
        }

        [Serializable]
        private sealed class ActorSample
        {
            public string name;
            public int skinnedMeshRenderers;
            public int materialSlots;
            public long triangles;
        }

        [Serializable]
        private sealed class AuditReport
        {
            public string schemaVersion = "1.0";
            public string captureKind = "EDITOR_STATIC_CONTENT_AUDIT_NOT_DEVICE_PROFILE";
            public string sceneName;
            public string generatedUtc;
            public int targetFramesPerSecond = 30;
            public float targetFrameBudgetMilliseconds = 1000f / 30f;
            public float measuredCpuMilliseconds = -1f;
            public float measuredGpuMilliseconds = -1f;
            public bool deviceProfilerCaptured;
            public string deviceModel = "NOT_CAPTURED";
            public int rendererCount;
            public int meshRendererCount;
            public int skinnedMeshRendererCount;
            public int materialSlotCount;
            public int maximumMaterialSlotsPerRenderer;
            public long triangleCount;
            public int lodGroupCount;
            public int lodLevelCount;
            public int activeRealtimeLightCount;
            public int transparentMaterialCount;
            public int uniqueMaterialCount;
            public int uniqueTextureCount;
            public int androidTextureOverrideCount;
            public int androidAstc6x6TextureCount;
            public int maximumTextureDimension;
            public int actorCount;
            public int maximumSkinnedRenderersPerCharacter;
            public int maximumMaterialSlotsPerCharacter;
            public List<TextureSample> textures = new List<TextureSample>();
            public List<ActorSample> actors = new List<ActorSample>();
            public string limitations =
                "Static Editor content audit only. CPU/GPU frame time, thermal throttling, actual Android texture residency, overdraw and device memory were not captured.";
        }

        [MenuItem("DEAD-EARTH/Production/Audit Current Scene - Mobile Content Budget")]
        public static void AuditCurrentScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError("[DEAD-EARTH Mobile Audit] No valid loaded scene is active.");
                return;
            }

            AuditReport report = Audit(scene);
            string absolutePath = Path.GetFullPath(ReportPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absolutePath));
            File.WriteAllText(absolutePath, JsonUtility.ToJson(report, true));
            Debug.Log(
                "[DEAD-EARTH Mobile Audit] " + scene.name +
                " | Triangles: " + report.triangleCount +
                " | Renderers: " + report.rendererCount +
                " | Material slots: " + report.materialSlotCount +
                " | Textures: " + report.uniqueTextureCount +
                " | Android overrides: " + report.androidTextureOverrideCount +
                " | LOD groups: " + report.lodGroupCount +
                " | Actors: " + report.actorCount +
                " | Device profile: NOT CAPTURED" +
                " | Report: " + ReportPath);
        }

        private static AuditReport Audit(Scene scene)
        {
            AuditReport report = new AuditReport
            {
                sceneName = scene.name,
                generatedUtc = DateTime.UtcNow.ToString("O")
            };

            HashSet<Material> materials = new HashSet<Material>();
            HashSet<Texture> textures = new HashSet<Texture>();
            HashSet<Renderer> renderers = new HashSet<Renderer>();

            GameObject[] roots = scene.GetRootGameObjects();
            for (int rootIndex = 0; rootIndex < roots.Length; rootIndex++)
            {
                Renderer[] found = roots[rootIndex].GetComponentsInChildren<Renderer>(true);
                for (int rendererIndex = 0; rendererIndex < found.Length; rendererIndex++)
                {
                    Renderer renderer = found[rendererIndex];
                    if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                        continue;

                    renderers.Add(renderer);
                    if (renderer is SkinnedMeshRenderer skinned)
                    {
                        report.skinnedMeshRendererCount++;
                        report.triangleCount += CountTriangles(skinned.sharedMesh);
                    }
                    else
                    {
                        report.meshRendererCount++;
                        MeshFilter filter = renderer.GetComponent<MeshFilter>();
                        if (filter)
                            report.triangleCount += CountTriangles(filter.sharedMesh);
                    }

                    Material[] slots = renderer.sharedMaterials;
                    int slotCount = slots != null ? slots.Length : 0;
                    report.materialSlotCount += slotCount;
                    report.maximumMaterialSlotsPerRenderer =
                        Mathf.Max(report.maximumMaterialSlotsPerRenderer, slotCount);

                    if (slots == null)
                        continue;

                    for (int slot = 0; slot < slots.Length; slot++)
                    {
                        Material material = slots[slot];
                        if (!material)
                            continue;

                        materials.Add(material);
                        if (material.renderQueue >= 2500)
                            report.transparentMaterialCount++;

                        string[] propertyNames = material.GetTexturePropertyNames();
                        for (int propertyIndex = 0; propertyIndex < propertyNames.Length; propertyIndex++)
                        {
                            Texture texture = material.GetTexture(propertyNames[propertyIndex]);
                            if (texture)
                                textures.Add(texture);
                        }
                    }
                }
            }

            report.rendererCount = renderers.Count;
            report.uniqueMaterialCount = materials.Count;
            report.uniqueTextureCount = textures.Count;

            foreach (Texture texture in textures)
            {
                TextureSample sample = DescribeTexture(texture);
                report.textures.Add(sample);
                report.maximumTextureDimension = Mathf.Max(
                    report.maximumTextureDimension, Mathf.Max(sample.width, sample.height));
                if (sample.androidOverride)
                {
                    report.androidTextureOverrideCount++;
                    if (sample.androidFormat.IndexOf("ASTC_6x6", StringComparison.OrdinalIgnoreCase) >= 0)
                        report.androidAstc6x6TextureCount++;
                }
            }

            LODGroup[] lodGroups = FindSceneComponents<LODGroup>(scene);
            report.lodGroupCount = lodGroups.Length;
            for (int i = 0; i < lodGroups.Length; i++)
                if (lodGroups[i])
                    report.lodLevelCount += lodGroups[i].lodCount;

            Light[] lights = FindSceneComponents<Light>(scene);
            for (int i = 0; i < lights.Length; i++)
            {
                Light light = lights[i];
                if (light && light.enabled && light.gameObject.activeInHierarchy &&
                    light.lightmapBakeType != LightmapBakeType.Baked)
                    report.activeRealtimeLightCount++;
            }

            FieldActor[] actors = FindSceneComponents<FieldActor>(scene);
            report.actorCount = actors.Length;
            for (int i = 0; i < actors.Length; i++)
            {
                FieldActor actor = actors[i];
                if (!actor || !actor.isActiveAndEnabled || !actor.gameObject.activeInHierarchy)
                    continue;

                ActorSample actorSample = new ActorSample { name = actor.name };
                SkinnedMeshRenderer[] skinned = actor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                actorSample.skinnedMeshRenderers = skinned.Length;

                Renderer[] actorRenderers = actor.GetComponentsInChildren<Renderer>(true);
                for (int j = 0; j < actorRenderers.Length; j++)
                {
                    Renderer renderer = actorRenderers[j];
                    if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                        continue;

                    Material[] slots = renderer.sharedMaterials;
                    actorSample.materialSlots += slots != null ? slots.Length : 0;
                    if (renderer is SkinnedMeshRenderer skinnedRenderer)
                        actorSample.triangles += CountTriangles(skinnedRenderer.sharedMesh);
                    else
                    {
                        MeshFilter filter = renderer.GetComponent<MeshFilter>();
                        if (filter)
                            actorSample.triangles += CountTriangles(filter.sharedMesh);
                    }
                }

                report.maximumSkinnedRenderersPerCharacter =
                    Mathf.Max(report.maximumSkinnedRenderersPerCharacter, actorSample.skinnedMeshRenderers);
                report.maximumMaterialSlotsPerCharacter =
                    Mathf.Max(report.maximumMaterialSlotsPerCharacter, actorSample.materialSlots);
                report.actors.Add(actorSample);
            }

            return report;
        }

        private static long CountTriangles(Mesh mesh)
        {
            if (!mesh)
                return 0L;

            long triangles = 0L;
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                if (mesh.GetTopology(submesh) != MeshTopology.Triangles)
                    continue;
                triangles += (long)(mesh.GetIndexCount(submesh) / 3UL);
            }
            return triangles;
        }

        private static TextureSample DescribeTexture(Texture texture)
        {
            TextureSample sample = new TextureSample
            {
                name = texture.name,
                width = texture.width,
                height = texture.height,
                androidMaxTextureSize = 0,
                androidEffectiveWidth = 0,
                androidEffectiveHeight = 0,
                assetPath = AssetDatabase.GetAssetPath(texture),
                androidFormat = "UNKNOWN",
                androidOverride = false,
                mipmapEnabled = false
            };

            if (texture is Texture2D)
            {
                TextureImporter importer = AssetImporter.GetAtPath(sample.assetPath) as TextureImporter;
                if (importer)
                {
                    sample.mipmapEnabled = importer.mipmapEnabled;
                    try
                    {
                        importer.GetSourceTextureWidthAndHeight(out sample.width, out sample.height);
                    }
                    catch (Exception)
                    {
                        // Texture.width/height remain as a safe fallback when source metadata is still importing.
                    }

                    TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                    sample.androidOverride = android.overridden;
                    sample.androidFormat = android.overridden
                        ? android.format.ToString()
                        : "NOT_OVERRIDDEN";
                    if (android.overridden)
                    {
                        sample.androidMaxTextureSize = android.maxTextureSize;
                        int maximumDimension = Mathf.Max(sample.width, sample.height);
                        int limit = android.maxTextureSize > 0 ? android.maxTextureSize : maximumDimension;
                        float scale = maximumDimension > limit && maximumDimension > 0
                            ? limit / (float)maximumDimension
                            : 1f;
                        sample.androidEffectiveWidth = Mathf.Max(1, Mathf.RoundToInt(sample.width * scale));
                        sample.androidEffectiveHeight = Mathf.Max(1, Mathf.RoundToInt(sample.height * scale));
                    }
                }
            }
            return sample;
        }

        private static T[] FindSceneComponents<T>(Scene scene) where T : Component
        {
            List<T> components = new List<T>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                components.AddRange(roots[i].GetComponentsInChildren<T>(true));
            return components.ToArray();
        }
    }
}
