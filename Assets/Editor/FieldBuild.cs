using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using DeadEarth.Story;
using DeadEarth.EditorTools;

namespace DeadEarth.Editor
{
    public static class FieldBuild
    {
        const string Dir="Assets/Settings/RedBay";

        /// <summary>
        /// Returns the complete enabled Build Settings scene list after validating that every
        /// canonical campaign mission is actually buildable. Never replace the project's scene
        /// list with a reduced hard-coded subset during Android preparation.
        /// </summary>
        internal static string[] GetValidatedBuildScenes()
        {
            EditorBuildSettingsScene[] configured = EditorBuildSettings.scenes ??
                new EditorBuildSettingsScene[0];
            var enabled = new List<string>(configured.Length);
            var enabledPaths = new HashSet<string>(System.StringComparer.Ordinal);

            for (int i = 0; i < configured.Length; i++)
            {
                EditorBuildSettingsScene scene = configured[i];
                if (scene == null || !scene.enabled) continue;
                if (string.IsNullOrWhiteSpace(scene.path))
                    throw new BuildFailedException("An enabled Build Settings entry has an empty scene path.");
                if (!enabledPaths.Add(scene.path))
                    throw new BuildFailedException("Build Settings contains a duplicate scene: " + scene.path);
                if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path))
                    throw new BuildFailedException("An enabled Build Settings scene is missing: " + scene.path);
                enabled.Add(scene.path);
            }

            var required = new HashSet<string>(System.StringComparer.Ordinal)
            {
                "Assets/Scenes/MainMenu.unity",
                "Assets/Scenes/Chapter01.unity"
            };

            if (CampaignContent.Missions == null || CampaignContent.Missions.Length == 0)
                throw new BuildFailedException("The canonical campaign mission catalogue is empty.");

            foreach (CampaignMission mission in CampaignContent.Missions)
            {
                string sceneName = CampaignMissionSceneCatalog.SceneNameFor(mission);
                if (string.IsNullOrWhiteSpace(sceneName))
                    throw new BuildFailedException("A campaign mission has no valid scene mapping: " +
                        (mission != null ? mission.id : "<null>"));
                required.Add("Assets/Scenes/" + sceneName + ".unity");
            }

            foreach (string path in required)
            {
                if (!enabledPaths.Contains(path))
                    throw new BuildFailedException(
                        "Required campaign scene is missing or disabled in Editor Build Settings: " + path);
            }

            return enabled.ToArray();
        }

        [MenuItem("DEAD-EARTH/Prepare Android project")]
        public static void Prepare()
        {
            if (!EditorDestructiveOperationGuard.Confirm(
                "Apply the canonical Android player, graphics, quality and input settings. Existing publisher/build settings in these paths will be updated.",
                "Assets/Settings/RedBay",
                "ProjectSettings/ProjectSettings.asset",
                "ProjectSettings/QualitySettings.asset",
                "ProjectSettings/GraphicsSettings.asset"))
                return;

            PrepareAndroidSettings();
        }

        private static void PrepareAndroidSettings()
        {
            if (Application.unityVersion != "6000.7.1f1")
                throw new BuildFailedException("Expected 6000.7.1f1");

            // Resolve and validate the canonical URP stack before deriving quality tiers.
            // In particular, preserve its post-processing data, SSAO Renderer Feature,
            // renderer references, HDR/depth support and SRP Batcher configuration.
            if (!DeadEarthUrpProjectBootstrapper.EnsureProjectPipelineForBuild())
                throw new BuildFailedException("The canonical DEAD-EARTH URP project pipeline could not be validated.");

            UniversalRenderPipelineAsset canonicalPipeline =
                GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!canonicalPipeline)
                throw new BuildFailedException("No active URP pipeline is available after project bootstrap.");

            var pipelineObject = new SerializedObject(canonicalPipeline);
            SerializedProperty defaultRendererIndexProperty =
                pipelineObject.FindProperty("m_DefaultRendererIndex");
            int defaultRendererIndex = defaultRendererIndexProperty != null
                ? defaultRendererIndexProperty.intValue : 0;
            ScriptableRendererData[] rendererDataList = canonicalPipeline.rendererDataList;
            if (rendererDataList == null || rendererDataList.Length == 0 ||
                defaultRendererIndex < 0 || defaultRendererIndex >= rendererDataList.Length ||
                !(rendererDataList[defaultRendererIndex] is UniversalRendererData))
                throw new BuildFailedException("The canonical URP default renderer is missing or is not UniversalRendererData.");

            // Freeze the fully validated pipeline before changing any quality tier. Each
            // generated tier receives a serialized clone of the complete canonical URP
            // asset; only its scale, shadow distance and MSAA budget differ.
            UniversalRenderPipelineAsset baseline =
                UnityEngine.Object.Instantiate(canonicalPipeline);
            if (!baseline)
                throw new BuildFailedException("Could not snapshot the canonical URP pipeline.");

            try
            {
                if (!AssetDatabase.IsValidFolder("Assets/Settings"))
                    AssetDatabase.CreateFolder("Assets", "Settings");
                if (!AssetDatabase.IsValidFolder(Dir))
                    AssetDatabase.CreateFolder("Assets/Settings", "RedBay");

                var names = new[] { "Low", "Medium", "High" };
                var renderScales = new[] { .66f, .82f, 1f };
                var shadowDistances = new[] { 0f, 16f, 28f };

                for (int i = 0; i < names.Length; i++)
                {
                    string assetPath = Dir + "/" + names[i] + ".asset";
                    UniversalRenderPipelineAsset tier =
                        AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
                    if (!tier)
                    {
                        tier = UniversalRenderPipelineAsset.Create(
                            rendererDataList[defaultRendererIndex]);
                        if (!tier)
                            throw new BuildFailedException("Unity could not create the " + names[i] + " URP quality asset.");
                        AssetDatabase.CreateAsset(tier, assetPath);
                    }

                    EditorUtility.CopySerialized(baseline, tier);
                    tier.name = "DEAD-EARTH URP " + names[i];
                    tier.supportsHDR = true;
                    tier.supportsCameraDepthTexture = true;
                    tier.supportsCameraOpaqueTexture = false;
                    tier.useSRPBatcher = true;
                    tier.renderScale = renderScales[i];
                    tier.shadowDistance = shadowDistances[i];
                    tier.msaaSampleCount = i == 2 ? 2 : 1;
                    EditorUtility.SetDirty(tier);

                    if (i == 1)
                        GraphicsSettings.defaultRenderPipeline = tier;

                    if (i < QualitySettings.names.Length)
                    {
                        QualitySettings.SetQualityLevel(i, true);
                        QualitySettings.renderPipeline = tier;
                    }
                }

                if (QualitySettings.names.Length > 1)
                    QualitySettings.SetQualityLevel(1, true);

                // Reassert the project-level canonical defaults. Per-quality references
                // still select the matching cloned asset for Low / Medium / High.
                UniversalRenderPipelineAsset medium =
                    AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Dir + "/Medium.asset");
                if (!medium)
                    throw new BuildFailedException("The generated Medium URP quality asset is missing.");
                GraphicsSettings.defaultRenderPipeline = medium;
                QualitySettings.renderPipeline = medium;

                PlayerSettings.companyName = "DEAD-EARTH";
                PlayerSettings.productName = "DEAD-EARTH";
                PlayerSettings.bundleVersion = "0.1.0";
                PlayerSettings.Android.bundleVersionCode = 1;
                PlayerSettings.SetApplicationIdentifier(
                    NamedBuildTarget.Android, "com.mamarzas.deadearth");
                PlayerSettings.SetScriptingBackend(
                    NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
                PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

                // DEAD-EARTH is a landscape third-person mobile game.
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
                PlayerSettings.allowedAutorotateToPortrait = false;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                PlayerSettings.allowedAutorotateToLandscapeLeft = true;
                PlayerSettings.allowedAutorotateToLandscapeRight = true;
                PlayerSettings.colorSpace = ColorSpace.Linear;

                // MobileInputService and StandaloneInputModule currently use Input Manager.
                var settingsAssets =
                    AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (settingsAssets != null && settingsAssets.Length > 0 && settingsAssets[0])
                {
                    var player = new SerializedObject(settingsAssets[0]);
                    SerializedProperty input = player.FindProperty("activeInputHandler");
                    if (input != null)
                    {
                        input.intValue = 0;
                        player.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
                else
                {
                    Debug.LogWarning(
                        "Could not edit activeInputHandler through AssetDatabase. Keep the project's legacy Input Manager enabled for FieldUI and MobileInputService.");
                }

                AssetDatabase.SaveAssets();

                // Fail before packaging if any generated quality asset lost the canonical
                // render path required by Red Bay (notably SSAO and depth/HDR).
                for (int i = 0; i < names.Length; i++)
                {
                    UniversalRenderPipelineAsset tier =
                        AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                            Dir + "/" + names[i] + ".asset");
                    var tierSerialized = tier ? new SerializedObject(tier) : null;
                    SerializedProperty tierRendererIndexProperty = tierSerialized != null
                        ? tierSerialized.FindProperty("m_DefaultRendererIndex") : null;
                    int tierRendererIndex = tierRendererIndexProperty != null
                        ? tierRendererIndexProperty.intValue : 0;
                    ScriptableRendererData[] tierRenderers =
                        tier ? tier.rendererDataList : null;
                    if (!tier || !tier.supportsHDR ||
                        !tier.supportsCameraDepthTexture || !tier.useSRPBatcher ||
                        tierRenderers == null || tierRendererIndex < 0 ||
                        tierRendererIndex >= tierRenderers.Length ||
                        !(tierRenderers[tierRendererIndex] is UniversalRendererData))
                        throw new BuildFailedException(
                            "Generated " + names[i] + " URP asset did not preserve the canonical default renderer and required capabilities.");

                    var tierRenderer = tierRenderers[tierRendererIndex] as UniversalRendererData;
                    bool hasSsao = false;
                    foreach (var feature in tierRenderer.rendererFeatures)
                    {
                        if (feature is ScreenSpaceAmbientOcclusion && feature.isActive)
                        {
                            hasSsao = true;
                            break;
                        }
                    }
                    if (!hasSsao)
                        throw new BuildFailedException(
                            "Generated " + names[i] + " URP asset lost the active SSAO Renderer Feature.");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(baseline);
            }
        }

        [MenuItem("DEAD-EARTH/Production/Build audited Red Bay Android development APK")]
        public static void ProductionDevelopment()
        {
            if (!Application.isBatchMode)
                throw new BuildFailedException("ProductionDevelopment is a CI-only entry point and must run in Unity batch mode.");

            if (!string.Equals(
                Environment.GetEnvironmentVariable("DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS"),
                "1",
                StringComparison.Ordinal))
                throw new BuildFailedException(
                    "Red Bay production generation requires the explicit DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS=1 authorization.");

            const string auditPath = "Documentation/Reports/RED_BAY_WORLD_AUDIT.md";
            DateTime buildStartedUtc = DateTime.UtcNow;

            // This canonical builder regenerates the 1 km Chapter 01 world, original PBR
            // textures/materials, architecture/prop prefabs, LODs, collider proxies and
            // baked NavMesh. It also writes a structural audit report for this exact run.
            RedBayOpenWorldBuilder.BuildAndInstallChapter01();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            if (!File.Exists(auditPath) ||
                File.GetLastWriteTimeUtc(auditPath) < buildStartedUtc.AddSeconds(-1))
                throw new BuildFailedException(
                    "Red Bay generation did not produce a fresh Editor audit report. " +
                    "The world build may have been cancelled or the URP bootstrap may have failed.");

            string audit = File.ReadAllText(auditPath);
            if (!audit.Contains("- FAIL: 0"))
                throw new BuildFailedException(
                    "Red Bay structural production audit reported one or more failures. " +
                    "Review " + auditPath + " before building Android.");

            Debug.Log("[DEAD-EARTH] Red Bay generation and structural audit passed. Starting Android ARM64 IL2CPP development build.");
            Build(false);

            // Validate the final serialized world/rendering state again after Android
            // player settings and quality-tier selection have been applied.
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string finalAudit = RedBayOpenWorldAudit.Run();
            if (!finalAudit.Contains("- FAIL: 0"))
                throw new BuildFailedException(
                    "Final post-build Red Bay production audit reported failures. Review " + auditPath + ".");
        }

        [MenuItem("DEAD-EARTH/Build development APK")]
        public static void Development() => Build(false);
        [MenuItem("DEAD-EARTH/Build signed release bundle")]
        public static void Release() => Build(true);

        private static void Build(bool release)
        {
            if (release && !PlayerSettings.Android.useCustomKeystore)
                throw new BuildFailedException("Release signing must be configured by the publisher.");

            string output = "build/Android/DEAD-EARTH" + (release ? ".aab" : ".apk");
            if (!EditorDestructiveOperationGuard.Confirm(
                release
                    ? "Apply canonical Android settings and replace the existing release App Bundle."
                    : "Apply canonical Android settings and replace the existing development APK.",
                "Assets/Settings/RedBay",
                "ProjectSettings/ProjectSettings.asset",
                "ProjectSettings/QualitySettings.asset",
                "ProjectSettings/GraphicsSettings.asset",
                "ProjectSettings/EditorBuildSettings.asset",
                output))
                return;

            PrepareAndroidSettings();
            Directory.CreateDirectory("build/Android");

            bool previousBuildAppBundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                EditorUserBuildSettings.buildAppBundle = release;
                BuildReport result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = GetValidatedBuildScenes(),
                    locationPathName = output,
                    target = BuildTarget.Android,
                    options = release ? BuildOptions.None : BuildOptions.Development
                });

                if (result.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException(result.summary.result.ToString());
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = previousBuildAppBundle;
            }
        }
    }
}