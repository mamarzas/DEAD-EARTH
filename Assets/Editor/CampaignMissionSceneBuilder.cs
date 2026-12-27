using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using DeadEarth.Story;
using DeadEarth.EditorTools;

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
            if (CampaignContent.Missions == null || CampaignContent.Missions.Length != 15)
                throw new InvalidOperationException("The canonical campaign scene builder requires exactly fifteen authored missions.");

            EditorBuildSettingsScene[] configured = EditorBuildSettings.scenes ??
                new EditorBuildSettingsScene[0];
            var buildScenes = new List<EditorBuildSettingsScene>(configured);
            var indexes = new Dictionary<string, int>(StringComparer.Ordinal);
            var canonicalPaths = new HashSet<string>(StringComparer.Ordinal);
            var affectedPaths = new List<string> { "ProjectSettings/EditorBuildSettings.asset" };
            int missingSceneCount = 0;
            bool buildSettingsChange = false;

            // Resolve every canonical path and validate the existing list before creating
            // any asset. Unrelated scene entries and their enabled states are retained.
            foreach (CampaignMission mission in CampaignContent.Missions)
            {
                string sceneName = CampaignMissionSceneCatalog.SceneNameFor(mission);
                if (string.IsNullOrWhiteSpace(sceneName))
                    throw new InvalidOperationException("Mission has no canonical scene mapping: " + mission.id);

                string scenePath = SceneFolder + "/" + sceneName + ".unity";
                canonicalPaths.Add(scenePath);

                if (mission.id != "01-01" && !File.Exists(scenePath))
                {
                    affectedPaths.Add(scenePath);
                    if (!File.Exists(scenePath + ".meta"))
                        affectedPaths.Add(scenePath + ".meta");
                    missingSceneCount++;
                }
                else if (!File.Exists(scenePath))
                {
                    throw new FileNotFoundException("The opening Chapter 01 scene is missing.", scenePath);
                }
            }

            for (int i = 0; i < buildScenes.Count; i++)
            {
                EditorBuildSettingsScene entry = buildScenes[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.path)) continue;
                if (!canonicalPaths.Contains(entry.path)) continue;

                if (indexes.ContainsKey(entry.path))
                    throw new InvalidOperationException(
                        "Build Settings contains duplicate canonical campaign scene entries: " + entry.path);

                indexes.Add(entry.path, i);
                if (!entry.enabled)
                {
                    affectedPaths.Add(entry.path + " (enable in Build Settings)");
                    buildSettingsChange = true;
                }
            }

            foreach (string scenePath in canonicalPaths)
            {
                if (!indexes.ContainsKey(scenePath))
                {
                    affectedPaths.Add(scenePath + " (register in Build Settings)");
                    buildSettingsChange = true;
                }
            }

            if (missingSceneCount == 0 && !buildSettingsChange)
            {
                Debug.Log("All fifteen campaign scenes already exist and are enabled in Build Settings. No files were modified.");
                return;
            }

            if (!EditorDestructiveOperationGuard.Confirm(
                "Generate only missing campaign scene files and enable/register the canonical fifteen scenes. " +
                "Existing scene contents are never overwritten; unrelated Build Settings entries are preserved.",
                affectedPaths.ToArray()))
                return;

            string template = File.ReadAllText(TemplateScene);
            int created = 0;
            foreach (CampaignMission mission in CampaignContent.Missions)
            {
                string sceneName = CampaignMissionSceneCatalog.SceneNameFor(mission);
                string scenePath = SceneFolder + "/" + sceneName + ".unity";

                if (mission.id != "01-01" && !File.Exists(scenePath))
                {
                    string label = "MISSION " + mission.id + " - " + SceneLabel(mission.id);
                    File.WriteAllText(scenePath,
                        template.Replace("m_Name: Red Bay", "m_Name: " + label));
                    WriteSceneMeta(scenePath);
                    created++;
                }

                if (!File.Exists(scenePath))
                    throw new FileNotFoundException("Mission scene was not generated: " + scenePath, scenePath);

                if (indexes.TryGetValue(scenePath, out int index))
                {
                    if (!buildScenes[index].enabled)
                        buildScenes[index] = new EditorBuildSettingsScene(scenePath, true);
                }
                else
                {
                    indexes.Add(scenePath, buildScenes.Count);
                    buildScenes.Add(new EditorBuildSettingsScene(scenePath, true));
                }
            }

            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.SaveAssets();
            Debug.Log("Campaign scene registration complete. " + CampaignContent.Missions.Length +
                " canonical scene entries enabled; " + created +
                " missing scene assets generated. Existing scene contents were preserved. Review greybox layouts and run Unity/device QA.");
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
