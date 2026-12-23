using System;
using UnityEngine;

namespace DeadEarth.Story
{
    [Serializable]
    public sealed class CampaignMissionWorldProfile
    {
        public string missionId;
        public string title;
        public float widthMeters;
        public float lengthMeters;
        public float routeLengthMeters;
        public float terrainReliefMeters;
        public int verticalLevels;
        public int targetPlaytimeMinutes;
        public string terrainClass;
        public bool applyRuntimeScale;
        [TextArea(2, 5)] public string designIntent;
        public string verticality;

        public float ScaleX => Mathf.Max(0.001f, widthMeters / 36f);
        public float ScaleZ => Mathf.Max(0.001f, lengthMeters / 288f);
        public float AreaSquareKilometers => widthMeters * lengthMeters / 1000000f;

        public Vector3 MapPosition(Vector3 legacyPosition)
        {
            return new Vector3(
                (legacyPosition.x / 36f) * widthMeters,
                legacyPosition.y,
                (legacyPosition.z / 288f) * lengthMeters);
        }
    }

    [Serializable]
    public sealed class CampaignMissionWorldProfileCollection
    {
        public int schemaVersion;
        public string coordinateSystem;
        public string boundsMeaning;
        public CampaignMissionWorldProfile[] profiles = Array.Empty<CampaignMissionWorldProfile>();
    }

    /// <summary>Canonical story-authored world dimensions and local-to-world mapping for all 15 missions.</summary>
    public static class CampaignMissionWorldProfileLibrary
    {
        private const string ResourcePath = "Campaign/MissionWorldProfiles";
        private static CampaignMissionWorldProfileCollection cached;
        private static bool loadAttempted;

        public static CampaignMissionWorldProfileCollection Content
        {
            get
            {
                if (!loadAttempted)
                {
                    loadAttempted = true;
                    TextAsset asset = Resources.Load<TextAsset>(ResourcePath);
                    if (asset)
                    {
                        try
                        {
                            cached = JsonUtility.FromJson<CampaignMissionWorldProfileCollection>(asset.text);
                            if (cached == null || cached.schemaVersion != 1) cached = null;
                        }
                        catch (Exception exception)
                        {
                            cached = null;
                            Debug.LogError("Campaign world-scale profiles could not be parsed: " + exception.Message);
                        }
                    }
                    if (cached == null)
                        Debug.LogError("Campaign world-scale profile catalogue is missing. Runtime must not guess mission dimensions.");
                }
                return cached;
            }
        }

        public static CampaignMissionWorldProfile Find(string missionId)
        {
            CampaignMissionWorldProfileCollection content = Content;
            if (content == null || content.profiles == null || string.IsNullOrWhiteSpace(missionId))
                return null;
            for (int i = 0; i < content.profiles.Length; i++)
            {
                CampaignMissionWorldProfile profile = content.profiles[i];
                if (profile != null && profile.missionId == missionId) return profile;
            }
            return null;
        }

        public static Vector3 MapPosition(string missionId, Vector3 legacyPosition)
        {
            CampaignMissionWorldProfile profile = Find(missionId);
            return profile != null && profile.applyRuntimeScale
                ? profile.MapPosition(legacyPosition)
                : legacyPosition;
        }

        public static bool ValidateAgainstCampaign(out string validationError)
        {
            validationError = string.Empty;
            CampaignMissionWorldProfileCollection content = Content;
            if (content == null || content.profiles == null ||
                content.profiles.Length != CampaignContent.Missions.Length)
                return Fail("Expected one world-scale profile for each of the fifteen campaign missions.", out validationError);

            for (int i = 0; i < CampaignContent.Missions.Length; i++)
            {
                CampaignMission mission = CampaignContent.Missions[i];
                CampaignMissionWorldProfile profile = Find(mission.id);
                if (profile == null || profile.widthMeters < 400f || profile.widthMeters > 3000f ||
                    profile.lengthMeters < 400f || profile.lengthMeters > 3000f ||
                    profile.routeLengthMeters < Mathf.Max(profile.widthMeters, profile.lengthMeters) * 0.45f ||
                    profile.terrainReliefMeters < 0f || profile.verticalLevels < 1 ||
                    profile.targetPlaytimeMinutes < 10 || string.IsNullOrWhiteSpace(profile.terrainClass) ||
                    string.IsNullOrWhiteSpace(profile.designIntent))
                    return Fail("Invalid spatial profile for mission " + mission.id + ".", out validationError);

                bool shouldScaleRuntime = mission.id != "01-01";
                if (profile.applyRuntimeScale != shouldScaleRuntime)
                    return Fail("Runtime scaling policy must preserve the opening map and scale later missions: " + mission.id, out validationError);

                Vector3 westSouth = profile.MapPosition(new Vector3(-18f, 0f, 0f));
                Vector3 eastNorth = profile.MapPosition(new Vector3(18f, 0f, 288f));
                if (Mathf.Abs(westSouth.x + profile.widthMeters * 0.5f) > 0.01f ||
                    Mathf.Abs(eastNorth.x - profile.widthMeters * 0.5f) > 0.01f ||
                    Mathf.Abs(westSouth.z) > 0.01f ||
                    Mathf.Abs(eastNorth.z - profile.lengthMeters) > 0.01f)
                    return Fail("World-coordinate transform does not match the declared bounds: " + mission.id, out validationError);
            }
            return true;
        }

        private static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}
