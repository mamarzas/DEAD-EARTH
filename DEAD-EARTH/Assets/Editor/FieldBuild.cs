using System.IO;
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
        static readonly string[] Scenes={"Assets/Scenes/MainMenu.unity","Assets/Scenes/Chapter01.unity"};

        [MenuItem("DEAD-EARTH/Prepare Android project")]
        public static void Prepare()
        {
            if (Application.unityVersion!="6000.7.1f1") throw new BuildFailedException("Expected 6000.7.1f1");
            foreach(string path in Scenes) if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(path)) throw new BuildFailedException(path);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scenes[0],true),new EditorBuildSettingsScene(Scenes[1],true)};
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
            PlayerSettings.bundleVersion="0.2.0";PlayerSettings.Android.bundleVersionCode=2;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.mamarzas.deadearth");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft=true;PlayerSettings.allowedAutorotateToLandscapeRight=true;
            PlayerSettings.allowedAutorotateToPortrait=false;PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.colorSpace=ColorSpace.Linear;
            // MobileInputService and StandaloneInputModule both use Input Manager for this slice.
            var player=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var input=player.FindProperty("activeInputHandler");
            if(input!=null){input.intValue=0;player.ApplyModifiedPropertiesWithoutUndo();}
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
                scenes=Scenes,locationPathName="build/Android/DEAD-EARTH"+(release?".aab":".apk"),
                target=BuildTarget.Android,options=release?BuildOptions.None:BuildOptions.Development
            });
            if(result.summary.result!=BuildResult.Succeeded)throw new BuildFailedException(result.summary.result.ToString());
        }
    }
}