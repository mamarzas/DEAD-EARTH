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

        [MenuItem("DEAD-EARTH/Build Web release (WebGL)")]
        public static void BuildWebRelease() => BuildWebGL();

        // Supports a licensed Unity batch build after the operator explicitly enables
        // DEAD_EARTH_ALLOW_DESTRUCTIVE_EDITOR_OPERATIONS=1 for the guarded output path.
        public static void BuildWebReleaseFromCommandLine() => BuildWebGL();

        private static void BuildWebGL()
        {
            if (Application.unityVersion != "6000.7.1f1")
                throw new BuildFailedException("Expected Unity 6000.7.1f1 for the canonical DEAD-EARTH Web build.");

            const string output = "Web/Build";
            if (!EditorDestructiveOperationGuard.Confirm(
                "Build the canonical DEAD-EARTH Unity game for desktop and mobile browsers. This replaces Web/Build only; it does not rewrite Android settings or generate unfinished campaign/world content.",
                output,
                "ProjectSettings/EditorBuildSettings.asset"))
                return;

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new BuildFailedException(
                    "Unity Web Build Support is not installed. Add the Web Build Support module to Unity 6000.7.1f1 in Unity Hub.");

            // Use the canonical build scene catalogue. This preserves the main menu and
            // all 15 mission scene entries, rather than producing a Chapter-01-only build.
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                throw new BuildFailedException(
                    "Select WebGL in File > Build Profiles, wait for the Editor to finish importing/compiling, then run Build Web release (WebGL) again. Do not switch build targets from inside a running build callback.");

            string[] scenes = GetValidatedBuildScenes();

            // The browser has no managed C# worker threads. Save writes use the guarded
            // synchronous Web path; Unity native/Burst threading is deliberately not enabled.
            PlayerSettings.WebGL.template = "PROJECT:DeadEarth";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
            PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.WebGL.maximumMemorySize = 2048;
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
            PlayerSettings.WebGL.closeOnQuit = false;

            if (Directory.Exists(output)) Directory.Delete(output, true);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("DEAD-EARTH Web build failed: " + report.summary.result);

            Debug.Log("[DEAD-EARTH Web] Build succeeded. Scenes: " + scenes.Length +
                "; output: " + output +
                "; size: " + report.summary.totalSize + " bytes. Browser and scene QA are still required.");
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