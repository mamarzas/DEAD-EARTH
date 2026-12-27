using System.IO;
using System.Collections.Generic;
using DeadEarth.Story;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DeadEarth.Editor
{
    public static class FieldBuild
    {
        const string Dir="Assets/Settings/RedBay";
        private static string[] GetValidatedBuildScenes()
        {
            EditorBuildSettingsScene[] configured = EditorBuildSettings.scenes ?? new EditorBuildSettingsScene[0];
            var enabledPaths = new List<string>(configured.Length);
            var enabledSet = new HashSet<string>(System.StringComparer.Ordinal);

            foreach (EditorBuildSettingsScene scene in configured)
            {
                if (scene == null || !scene.enabled) continue;
                if (string.IsNullOrWhiteSpace(scene.path))
                    throw new BuildFailedException("An enabled Build Settings entry has an empty scene path.");
                if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path))
                    throw new BuildFailedException("An enabled Build Settings scene is missing: " + scene.path);
                if (!enabledSet.Add(scene.path))
                    throw new BuildFailedException("A scene appears more than once in Build Settings: " + scene.path);
                enabledPaths.Add(scene.path);
            }

            var requiredPaths = new HashSet<string>(System.StringComparer.Ordinal)
            {
                "Assets/Scenes/MainMenu.unity",
                "Assets/Scenes/Chapter01.unity"
            };

            if (CampaignContent.Missions == null || CampaignContent.Missions.Length == 0)
                throw new BuildFailedException("The canonical campaign mission catalog is empty.");

            foreach (CampaignMission mission in CampaignContent.Missions)
            {
                string sceneName = CampaignMissionSceneCatalog.SceneNameFor(mission);
                if (string.IsNullOrWhiteSpace(sceneName))
                    throw new BuildFailedException("A campaign mission has no valid scene mapping.");
                requiredPaths.Add("Assets/Scenes/" + sceneName + ".unity");
            }

            foreach (string requiredPath in requiredPaths)
            {
                if (!enabledSet.Contains(requiredPath))
                    throw new BuildFailedException(
                        "Required campaign scene is missing or disabled in Editor Build Settings: " + requiredPath);
            }

            return enabledPaths.ToArray();
        }

        [MenuItem("DEAD-EARTH/Prepare Android project")]
        public static void Prepare()
        {
            if (Application.unityVersion!="6000.7.1f1") throw new BuildFailedException("Expected 6000.7.1f1");
            // Validate the existing authored Build Settings list. Do not rewrite it:
            // doing so would silently remove later campaign scenes from the Android player.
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

        [MenuItem("DEAD-EARTH/Build development APK")]
        public static void Development() => Build(false);
        [MenuItem("DEAD-EARTH/Build signed release bundle")]
        public static void Release() => Build(true);
        static void Build(bool release)
        {
            if (release && !PlayerSettings.Android.useCustomKeystore)throw new BuildFailedException("Release signing must be configured by the publisher.");
            Prepare();
            Directory.CreateDirectory("build/Android");
            EditorUserBuildSettings.buildAppBundle=release;
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=GetValidatedBuildScenes(),locationPathName="build/Android/DEAD-EARTH"+(release?".aab":".apk"),
                target=BuildTarget.Android,options=release?BuildOptions.None:BuildOptions.Development
            });
            if(result.summary.result!=BuildResult.Succeeded)throw new BuildFailedException(result.summary.result.ToString());
        }
    }
}