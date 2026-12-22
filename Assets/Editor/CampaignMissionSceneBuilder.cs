using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using DeadEarth.Story;

namespace DeadEarth.Editor
{
    /// <summary>Recreates missing campaign scene assets from the validated opening bootstrap.</summary>
    public static class CampaignMissionSceneBuilder
    {
        private const string TemplateScene = "Assets/Scenes/Chapter01.unity";
        private const string SceneFolder = "Assets/Scenes";

        [MenuItem("DEAD-EARTH/Campaign/Build All 15 Mission Scenes")]
        public static void BuildAll()
        {
            if (!File.Exists(TemplateScene))
                throw new FileNotFoundException("The playable Chapter 01 template scene is missing.", TemplateScene);

            string template = File.ReadAllText(TemplateScene);
            var buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            var registered = new HashSet<string>();
            foreach (EditorBuildSettingsScene item in buildScenes)
                if (item != null) registered.Add(item.path);

            int created = 0;
            foreach (CampaignMission mission in CampaignContent.Missions)
            {
                string sceneName = CampaignMissionSceneCatalog.SceneNameFor(mission);
                string path = SceneFolder + "/" + sceneName + ".unity";
                if (mission.id != "01-01" && !File.Exists(path))
                {
                    string label = "MISSION " + mission.id + " - " + SceneLabel(mission.id);
                    File.WriteAllText(path, template.Replace("m_Name: Red Bay", "m_Name: " + label));
                    WriteSceneMeta(path);
                    created++;
                }

                if (!File.Exists(path))
                    throw new FileNotFoundException("Mission scene was not generated: " + path, path);

                if (registered.Add(path))
                    buildScenes.Add(new EditorBuildSettingsScene(path, true));
            }

            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.Refresh();
            AssetDatabase.SaveAssets();
            Debug.Log("Campaign scene registration complete. " + CampaignContent.Missions.Length +
                " scene entries mapped; " + created + " missing scene assets generated. Review greybox layouts and run Unity/device QA.");
        }

        private static void WriteSceneMeta(string scenePath)
        {
            string metaPath = scenePath + ".meta";
            if (File.Exists(metaPath)) return;
            string guid = Guid.NewGuid().ToString("N");
            File.WriteAllText(metaPath,
                "fileFormatVersion: 2\nguid: " + guid +
                "\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n");
        }

        private static string SceneLabel(string id)
        {
            switch (id)
            {
                case "01-02": return "FOG WOODS";
                case "01-03": return "RIVER ESCAPE";
                case "02-01": return "FOGLINE";
                case "02-02": return "SILENT CONVOY";
                case "02-03": return "RELAY STATION";
                case "03-01": return "BLACKSITE";
                case "03-02": return "ASH ARCHIVE";
                case "03-03": return "THE WITNESS";
                case "04-01": return "BROKEN COMMAND";
                case "04-02": return "SHADOW SIGNAL";
                case "04-03": return "CROW'S COURT";
                case "05-01": return "CORE DESCENT";
                case "05-02": return "LAST TRANSMISSION";
                case "05-03": return "FINAL SIGNAL";
                default: return "CAMPAIGN MISSION";
            }
        }
    }
}
