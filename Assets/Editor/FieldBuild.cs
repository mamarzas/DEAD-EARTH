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
            if (Application.unityVersion!="6000.7.1f1") throw new BuildFailedException("Expected 6000.7.1f1");
            // Validate, but never overwrite, the authored scene list. The 15 campaign
            // scenes must remain available to both mission transitions and Android builds.
            GetValidatedBuildScenes();
            if(!AssetDatabase.IsValidFolder("Assets/Settings"))AssetDatabase.CreateFolder("Assets","Settings");
            if(!AssetDatabase.IsValidFolder(Dir))AssetDatabase.CreateFolder("Assets/Settings","RedBay");
            var data=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Dir+"/Forward.asset");
            if(!data)
            {
                data=ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(data,Dir+"/Forward.asset");
            }
            var names=new[]{"Low","Medium","High"};
            for(int i=0;i<3;i++)
            {
                string path=Dir+"/"+names[i]+".asset";
                var asset=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if(!asset){asset=UniversalRenderPipelineAsset.Create(data);AssetDatabase.CreateAsset(asset,path);}
                asset.supportsHDR=false;asset.msaaSampleCount=i==2?2:1;
                asset.renderScale=new[]{.66f,.82f,1f}[i];asset.shadowDistance=new[]{0f,16f,28f}[i];
                asset.supportsCameraDepthTexture=false;asset.supportsCameraOpaqueTexture=false;
                EditorUtility.SetDirty(asset);
                if(i==1)GraphicsSettings.defaultRenderPipeline=asset;
                if(i<QualitySettings.names.Length){QualitySettings.SetQualityLevel(i,true);QualitySettings.renderPipeline=asset;}
            }
            if(QualitySettings.names.Length>1)QualitySettings.SetQualityLevel(1,true);
            PlayerSettings.companyName="DEAD-EARTH";PlayerSettings.productName="DEAD-EARTH";
            PlayerSettings.bundleVersion="0.1.0";PlayerSettings.Android.bundleVersionCode=1;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.mamarzas.deadearth");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
            // DEAD-EARTH is a landscape third-person mobile game. Keep both
            // landscape rotations available while preventing accidental portrait flips.
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait=false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.allowedAutorotateToLandscapeLeft=true;
            PlayerSettings.allowedAutorotateToLandscapeRight=true;
            PlayerSettings.colorSpace=ColorSpace.Linear;
            // MobileInputService and StandaloneInputModule both use Input Manager for this slice.
            // ProjectSettings.asset is not a normal imported AssetDatabase asset in every
            // checkout. Guard the lookup instead of indexing an empty result during CI.
            var settingsAssets=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if(settingsAssets!=null && settingsAssets.Length>0 && settingsAssets[0])
            {
                var player=new SerializedObject(settingsAssets[0]);
                var input=player.FindProperty("activeInputHandler");
                if(input!=null){input.intValue=0;player.ApplyModifiedPropertiesWithoutUndo();}
            }
            else
            {
                Debug.LogWarning("Could not edit activeInputHandler through AssetDatabase. Keep the project's legacy Input Manager enabled for FieldUI and MobileInputService.");
            }
            AssetDatabase.SaveAssets();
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