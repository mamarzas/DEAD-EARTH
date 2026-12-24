using System;
using UnityEngine;
using DeadEarth.World;

namespace DeadEarth.Story
{
    [Serializable]
    public sealed class CampaignApproachOption
    {
        public string id;
        public string titleEn;
        public string titleFa;
        public string descriptionEn;
        public string descriptionFa;
        public string consequenceEn;
        public string consequenceFa;
        public WorldConsequenceSignalKind signalKind;
        [Range(-1, 1)] public int entryLane;
        [Range(0f, 1f)] public float strength = 0.5f;
    }

    [Serializable]
    public sealed class CampaignMissionApproachPlan
    {
        public string missionId;
        public string chapterThemeFa;
        public string chapterThemeEn;
        public CampaignApproachOption[] options = Array.Empty<CampaignApproachOption>();
    }

    [Serializable]
    public sealed class CampaignApproachFile
    {
        public int schemaVersion;
        public string product;
        public string designRevision;
        public CampaignMissionApproachPlan[] missions = Array.Empty<CampaignMissionApproachPlan>();
    }

    /// <summary>
    /// Loads the authored approach layer. It does not own mission progress or saves;
    /// CampaignDirector remains the only authority allowed to commit a selection.
    /// </summary>
    public static class CampaignApproachLibrary
    {
        private const string ResourcePath = "Campaign/FreedomApproaches";
        private static CampaignApproachFile cached;
        private static bool loadAttempted;

        public static CampaignApproachFile Content
        {
            get
            {
                if (!loadAttempted)
                {
                    loadAttempted = true;
                    TextAsset asset = Resources.Load<TextAsset>(ResourcePath);
                    if (asset)
                    {
                        string error;
                        if (!TryParse(asset.text, out cached, out error))
                            Debug.LogError("Campaign freedom content rejected: " + error);
                    }
                    if (cached == null)
                        Debug.LogWarning("Campaign freedom content is unavailable; the original mission flow remains playable.");
                }
                return cached;
            }
        }

        public static bool TryParse(string json, out CampaignApproachFile content, out string error)
        {
            content = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
                return Fail("JSON content is empty.", out error);
            try
            {
                content = JsonUtility.FromJson<CampaignApproachFile>(json);
            }
            catch (Exception exception)
            {
                return Fail("JSON parse failed: " + exception.Message, out error);
            }
            return Validate(content, out error);
        }

        public static bool Validate(CampaignApproachFile content, out string error)
        {
            error = string.Empty;
            if (content == null || content.schemaVersion != 1 ||
                content.product != "DEAD-EARTH" || content.missions == null)
                return Fail("Unsupported schema or missing campaign metadata.", out error);
            if (content.missions.Length != CampaignContent.Missions.Length)
                return Fail("Freedom content must cover all 15 canonical missions.", out error);

            for (int i = 0; i < content.missions.Length; i++)
            {
                CampaignMissionApproachPlan plan = content.missions[i];
                if (plan == null || CampaignDirector.FindMission(plan.missionId) == null)
                    return Fail("Freedom content references an unknown mission at index " + i + ".", out error);
                if (plan.missionId != CampaignContent.Missions[i].id)
                    return Fail("Mission order differs from the canonical campaign at index " + i + ".", out error);
                if (plan.options == null || plan.options.Length != 3)
                    return Fail("Every mission must expose exactly three approach options: " + plan.missionId, out error);

                bool[] laneSeen = new bool[3];
                for (int j = 0; j < plan.options.Length; j++)
                {
                    CampaignApproachOption option = plan.options[j];
                    if (option == null || !IsStableId(option.id) ||
                        !option.id.StartsWith(plan.missionId + ".", StringComparison.Ordinal) ||
                        string.IsNullOrWhiteSpace(option.titleEn) || string.IsNullOrWhiteSpace(option.titleFa) ||
                        string.IsNullOrWhiteSpace(option.descriptionEn) || string.IsNullOrWhiteSpace(option.descriptionFa) ||
                        string.IsNullOrWhiteSpace(option.consequenceEn) || string.IsNullOrWhiteSpace(option.consequenceFa) ||
                        option.entryLane < -1 || option.entryLane > 1 ||
                        !IsFinite(option.strength) || option.strength < 0f || option.strength > 1f ||
                        !Enum.IsDefined(typeof(WorldConsequenceSignalKind), option.signalKind))
                        return Fail("Invalid approach option in mission " + plan.missionId + ".", out error);

                    laneSeen[option.entryLane + 1] = true;
                    for (int k = 0; k < j; k++)
                        if (plan.options[k].id == option.id)
                            return Fail("Duplicate approach ID in mission " + plan.missionId + ".", out error);
                }
                if (!laneSeen[0] || !laneSeen[1] || !laneSeen[2])
                    return Fail("Every mission must provide left, centre, and right insertion lanes: " + plan.missionId, out error);
            }
            return true;
        }

        public static CampaignMissionApproachPlan FindMission(string missionId)
        {
            CampaignApproachFile content = Content;
            if (content == null || content.missions == null) return null;
            for (int i = 0; i < content.missions.Length; i++)
                if (content.missions[i] != null && content.missions[i].missionId == missionId)
                    return content.missions[i];
            return null;
        }

        public static CampaignApproachOption FindOption(string missionId, string optionId)
        {
            CampaignMissionApproachPlan plan = FindMission(missionId);
            if (plan == null || plan.options == null) return null;
            for (int i = 0; i < plan.options.Length; i++)
                if (plan.options[i] != null && plan.options[i].id == optionId)
                    return plan.options[i];
            return null;
        }

        private static bool IsStableId(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > 96) return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '.' || c == '-' || c == '_'))
                    return false;
            }
            return true;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool Fail(string message, out string error) { error = message; return false; }
    }
}
