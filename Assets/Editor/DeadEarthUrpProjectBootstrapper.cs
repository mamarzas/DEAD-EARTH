#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Creates and assigns the project's missing URP 17 renderer/pipeline assets.
    /// Existing non-URP render pipelines are never silently replaced. Existing URP
    /// assets receive only the minimum feature settings required by Red Bay:
    /// HDR buffers, camera depth, SRP Batcher and bounded main-light shadow support.
    /// </summary>
    public static class DeadEarthUrpProjectBootstrapper
    {
        private const string SettingsRoot = "Assets/Settings";
        private const string RenderingRoot = SettingsRoot + "/Rendering";
        private const string RendererPath = RenderingRoot + "/DEAD_EARTH_UniversalRenderer.asset";
        private const string PipelinePath = RenderingRoot + "/DEAD_EARTH_UniversalPipeline.asset";
        private const string DefaultPostProcessDataPath =
            "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";

        [MenuItem("DEAD-EARTH/Rendering/Create + Assign URP Project Pipeline")]
        public static void CreateAndAssignMenu()
        {
            if (!EnsureProjectPipelineForBuild())
                return;

            UniversalRenderPipelineAsset active =
                GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

            EditorUtility.DisplayDialog(
                "DEAD-EARTH URP",
                "The active project pipeline is Universal Render Pipeline.\n\n" +
                "HDR: " + (active && active.supportsHDR) + "\n" +
                "Camera depth: " + (active && active.supportsCameraDepthTexture) + "\n" +
                "Main light shadows: " + (active && active.supportsMainLightShadows) + "\n" +
                "Soft shadows: " + (active && active.supportsSoftShadows) + "\n" +
                "SRP Batcher: " + (active && active.useSRPBatcher) + "\n\n" +
                "Review the generated/updated asset in Assets/Settings/Rendering before making a player build.",
                "Close");
        }

        [MenuItem("DEAD-EARTH/Rendering/Create + Assign URP Project Pipeline", true)]
        private static bool ValidateCreateAndAssignMenu()
        {
            return true;
        }

        /// <summary>
        /// Called before destructive Red Bay scene generation. If the project has no
        /// render pipeline, the user must explicitly approve creating and assigning URP.
        /// </summary>
        public static bool EnsureProjectPipelineForBuild()
        {
            RenderPipelineAsset activePipeline = GraphicsSettings.currentRenderPipeline;
            UniversalRenderPipelineAsset urp = activePipeline as UniversalRenderPipelineAsset;

            if (activePipeline != null && urp == null)
            {
                ShowBlockingError(
                    "DEAD-EARTH requires URP",
                    "The active render pipeline is " + activePipeline.GetType().Name +
                    ". Red Bay uses URP 17 shaders, URP Volumes, URP camera data and URP render requests. " +
                    "The existing pipeline will not be overwritten. Switch the project to URP explicitly, then rebuild.");
                return false;
            }

            if (urp == null)
            {
                RenderPipelineAsset configuredDefault = GraphicsSettings.defaultRenderPipeline;
                if (configuredDefault != null && !(configuredDefault is UniversalRenderPipelineAsset))
                {
                    ShowBlockingError(
                        "DEAD-EARTH requires URP",
                        "Graphics Settings already reference a non-URP pipeline asset. It will not be replaced automatically.");
                    return false;
                }

                const string approvalMessage =
                    "This repository contains the URP 17.7 package and URP shaders, but no assigned project render pipeline was detected.\n\n" +
                    "Create a UniversalRendererData asset and a UniversalRenderPipelineAsset, enable HDR/depth/SRP batching, " +
                    "and assign the URP asset to Graphics Settings?\n\n" +
                    "No scenes, materials, meshes, campaign data or player settings will be deleted.";
                bool approved = Application.isBatchMode
                    ? EditorDestructiveOperationGuard.Confirm(
                        "Create missing URP project settings?\n" + approvalMessage,
                        RendererPath, PipelinePath, "ProjectSettings/GraphicsSettings.asset")
                    : EditorUtility.DisplayDialog(
                        "Create missing URP project settings?",
                        approvalMessage,
                        "Create + Assign URP",
                        "Cancel");

                if (!approved)
                    return false;

                urp = LoadOrCreatePipelineAsset();
                if (!urp)
                    return false;

                GraphicsSettings.defaultRenderPipeline = urp;
                EditorUtility.SetDirty(urp);
                AssetDatabase.SaveAssets();
            }

            ConfigureRequiredFeatures(urp);
            if (GraphicsSettings.defaultRenderPipeline == null)
                GraphicsSettings.defaultRenderPipeline = urp;

            if (!EnsureScreenSpaceAmbientOcclusionRendererFeature(urp))
            {
                ShowBlockingError(
                    "DEAD-EARTH SSAO setup failed",
                    "The active URP default renderer could not be configured with the required Screen Space Ambient Occlusion Renderer Feature. " +
                    "The world build is blocked to prevent a false-ready environment stack. " +
                    "Inspect the Console and the active Universal Renderer asset.");
                return false;
            }

            EditorUtility.SetDirty(urp);
            AssetDatabase.SaveAssets();

            UniversalRenderPipelineAsset activeAfterAssignment =
                GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!activeAfterAssignment)
            {
                ShowBlockingError(
                    "URP assignment needs review",
                    "The URP asset was created/updated, but the active quality level still resolves to a different pipeline. " +
                    "Open Project Settings > Graphics and Project Settings > Quality, then remove any conflicting per-quality pipeline override.");
                return false;
            }

            if (!activeAfterAssignment.supportsHDR ||
                !activeAfterAssignment.supportsCameraDepthTexture ||
                !activeAfterAssignment.useSRPBatcher ||
                !activeAfterAssignment.supportsMainLightShadows ||
                !activeAfterAssignment.supportsSoftShadows)
            {
                ShowBlockingError(
                    "URP feature validation failed",
                    "The active URP asset does not expose every required capability. " +
                    "HDR, camera depth, SRP Batcher, main-light shadows and soft shadows are required by the Red Bay rendering stack.");
                return false;
            }

            return true;
        }

        private static void ShowBlockingError(string title, string message)
        {
            if (Application.isBatchMode)
            {
                Debug.LogError("[DEAD-EARTH URP] " + title + ": " + message);
                return;
            }

            EditorUtility.DisplayDialog(title, message, "Close");
        }

        private static bool EnsureScreenSpaceAmbientOcclusionRendererFeature(
            UniversalRenderPipelineAsset pipeline)
        {
            if (!pipeline)
                return false;

            var pipelineObject = new SerializedObject(pipeline);
            SerializedProperty defaultRendererIndexProperty =
                pipelineObject.FindProperty("m_DefaultRendererIndex");
            int defaultRendererIndex = defaultRendererIndexProperty != null
                ? defaultRendererIndexProperty.intValue
                : 0;

            var rendererDataList = pipeline.rendererDataList;
            if (rendererDataList.Length == 0)
            {
                Debug.LogError("[DEAD-EARTH URP] The active pipeline has no renderer data.");
                return false;
            }

            if (defaultRendererIndex < 0 || defaultRendererIndex >= rendererDataList.Length)
                defaultRendererIndex = 0;

            UniversalRendererData rendererData =
                rendererDataList[defaultRendererIndex] as UniversalRendererData;
            if (!rendererData)
            {
                Debug.LogError(
                    "[DEAD-EARTH URP] The active default renderer is not a UniversalRendererData asset. " +
                    "A Universal Renderer is required for SSAO and the Red Bay rendering path.");
                return false;
            }

            PostProcessData defaultPostProcessData =
                AssetDatabase.LoadAssetAtPath<PostProcessData>(DefaultPostProcessDataPath);
            if (!defaultPostProcessData)
            {
                Debug.LogError(
                    "[DEAD-EARTH URP] The package default PostProcessData asset is missing at " +
                    DefaultPostProcessDataPath + ". Restore URP 17.7.0 before continuing.");
                return false;
            }

            // A UniversalRendererData created with ScriptableObject.CreateInstance has
            // no PostProcessData reference by default. Without this package asset,
            // UniversalRenderer reports postProcessEnabled=false and URP Volume effects
            // (grading, motion blur, vignette and SSAO integration) are not rendered.
            if (rendererData.postProcessData != defaultPostProcessData)
            {
                rendererData.postProcessData = defaultPostProcessData;
                EditorUtility.SetDirty(rendererData);
                rendererData.SetDirty();
            }

            string rendererAssetPath = AssetDatabase.GetAssetPath(rendererData);
            if (string.IsNullOrEmpty(rendererAssetPath))
            {
                Debug.LogError(
                    "[DEAD-EARTH URP] The default UniversalRendererData is not a persistent asset. " +
                    "Save it as an asset before installing screen-space ambient occlusion.");
                return false;
            }

            if (rendererData.TryGetRendererFeature<ScreenSpaceAmbientOcclusion>(
                    out ScreenSpaceAmbientOcclusion existingFeature))
            {
                if (!existingFeature.isActive)
                    existingFeature.SetActive(true);

                existingFeature.hideFlags |= HideFlags.HideInHierarchy;
                EditorUtility.SetDirty(existingFeature);
                rendererData.SetDirty();
                EditorUtility.SetDirty(rendererData);
                return true;
            }

            var feature = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
            feature.name = "DEAD-EARTH | Screen Space Ambient Occlusion";
            feature.SetActive(true);
            feature.hideFlags |= HideFlags.HideInHierarchy;

            try
            {
                AssetDatabase.AddObjectToAsset(feature, rendererData);
                rendererData.rendererFeatures.Add(feature);
                rendererData.SetDirty();
                EditorUtility.SetDirty(feature);
                EditorUtility.SetDirty(rendererData);
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(rendererAssetPath);
                Debug.Log(
                    "[DEAD-EARTH URP] Added Screen Space Ambient Occlusion Renderer Feature to " +
                    rendererData.name + ". Runtime quality and strength are controlled by the Red Bay Volume Profile.");
                return true;
            }
            catch (Exception exception)
            {
                rendererData.rendererFeatures.Remove(feature);
                if (AssetDatabase.Contains(feature))
                    AssetDatabase.RemoveObjectFromAsset(feature);
                UnityEngine.Object.DestroyImmediate(feature);
                rendererData.SetDirty();
                EditorUtility.SetDirty(rendererData);
                Debug.LogException(exception);
                return false;
            }
        }

        private static UniversalRenderPipelineAsset LoadOrCreatePipelineAsset()
        {
            EnsureFolder(SettingsRoot);
            EnsureFolder(RenderingRoot);

            UniversalRenderPipelineAsset existing =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (existing)
                return existing;

            UniversalRendererData rendererData =
                AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            bool createdRenderer = false;
            try
            {
                if (!rendererData)
                {
                    rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                    rendererData.name = "DEAD-EARTH Universal Renderer";
                    PostProcessData defaultPostProcessData =
                        AssetDatabase.LoadAssetAtPath<PostProcessData>(DefaultPostProcessDataPath);
                    if (!defaultPostProcessData)
                        throw new InvalidOperationException(
                            "URP package default PostProcessData is missing: " + DefaultPostProcessDataPath);
                    rendererData.postProcessData = defaultPostProcessData;
                    AssetDatabase.CreateAsset(rendererData, RendererPath);
                    createdRenderer = true;
                }

                UniversalRenderPipelineAsset pipeline =
                    UniversalRenderPipelineAsset.Create(rendererData);
                if (!pipeline)
                    throw new InvalidOperationException("Unity did not create a UniversalRenderPipelineAsset.");

                pipeline.name = "DEAD-EARTH Universal Render Pipeline";
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
                EditorUtility.SetDirty(rendererData);
                EditorUtility.SetDirty(pipeline);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                return pipeline;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (createdRenderer)
                    AssetDatabase.DeleteAsset(RendererPath);
                ShowBlockingError(
                    "URP asset creation failed",
                    "Unity could not create the URP renderer/pipeline assets. See the Console for the full exception.\n\n" +
                    exception.Message);
                return null;
            }
        }

        private static void ConfigureRequiredFeatures(UniversalRenderPipelineAsset pipeline)
        {
            if (!pipeline)
                throw new ArgumentNullException(nameof(pipeline));

            // Public URP 17.7 settings.
            pipeline.supportsHDR = true;
            pipeline.supportsCameraDepthTexture = true;
            pipeline.supportsCameraOpaqueTexture = false;
            pipeline.useSRPBatcher = true;
            pipeline.supportsDynamicBatching = false;
            pipeline.msaaSampleCount = 1;
            pipeline.renderScale = 1f;
            pipeline.mainLightShadowmapResolution = 2048;
            pipeline.shadowDistance = 95f;
            pipeline.shadowCascadeCount = 2;
            pipeline.maxAdditionalLightsCount = 2;
            pipeline.colorGradingMode = ColorGradingMode.HighDynamicRange;
            pipeline.colorGradingLutSize = 32;

            // URP currently exposes these two capability toggles as read-only API
            // properties. Set their serialized backing fields through SerializedObject,
            // not reflection, and only when those fields exist in the installed package.
            var serialized = new SerializedObject(pipeline);
            bool serializedChanged = false;
            serializedChanged |= SetBooleanIfPresent(
                serialized, "m_MainLightShadowsSupported", true);
            serializedChanged |= SetBooleanIfPresent(
                serialized, "m_SoftShadowsSupported", true);
            if (serializedChanged)
                serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(pipeline);
        }

        private static bool SetBooleanIfPresent(
            SerializedObject serialized, string propertyName, bool value)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.propertyType != SerializedPropertyType.Boolean)
            {
                Debug.LogWarning(
                    "[DEAD-EARTH URP] Serialized field not found: " + propertyName +
                    ". The installed URP package may have changed its asset schema.");
                return false;
            }

            if (property.boolValue == value)
                return false;

            property.boolValue = value;
            return true;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string folder = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif