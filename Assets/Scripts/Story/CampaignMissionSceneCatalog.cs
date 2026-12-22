using System;
namespace DeadEarth.Story
{
    public static class CampaignMissionSceneCatalog
    {
        public static string SceneNameFor(CampaignMission mission)
        {
            return mission == null ? string.Empty : SceneNameForId(mission.id);
        }
        public static string SceneNameForId(string missionId)
        {
            if (CampaignDirector.FindMission(missionId) == null) return string.Empty;
            return missionId == "01-01" ? "Chapter01" : "Mission" + missionId.Replace("-", string.Empty);
        }
        public static bool IsCampaignScene(string sceneName)
        {
            return !string.IsNullOrWhiteSpace(sceneName) &&
                (sceneName.StartsWith("Chapter", StringComparison.Ordinal) ||
                 sceneName.StartsWith("Mission", StringComparison.Ordinal));
        }
    }
}
