using System;
using System.Collections.Generic;
using UnityEngine;
using DeadEarth.World;
namespace DeadEarth.Story
{
    [Serializable] public sealed class CampaignMissionLayoutCollection
    {
        public int schemaVersion;
        public CampaignMissionLayoutEntry[] layouts = Array.Empty<CampaignMissionLayoutEntry>();
    }
    [Serializable] public sealed class CampaignMissionLayoutEntry
    {
        public string missionId;
        public string environment;
        [TextArea(2, 4)] public string designNote;
        public LandingData data;
    }
    public static class CampaignMissionLayoutLibrary
    {
        private const string ResourcePath = "Campaign/MissionLayouts";
        private static CampaignMissionLayoutCollection cached;
        private static bool loadAttempted;
        public static CampaignMissionLayoutCollection Content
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
                            cached = JsonUtility.FromJson<CampaignMissionLayoutCollection>(asset.text);
                            if (cached == null || cached.schemaVersion != 1) cached = null;
                        }
                        catch (Exception exception)
                        {
                            cached = null;
                            Debug.LogError("Campaign mission layouts could not be parsed: " + exception.Message);
                        }
                    }
                    if (cached == null)
                        Debug.LogWarning("Campaign mission layout catalog is unavailable. Safe objective fallback will be used.");
                }
                return cached;
            }
        }
        public static LandingData Find(string missionId)
        {
            CampaignMissionLayoutCollection content = Content;
            if (content == null || content.layouts == null || string.IsNullOrWhiteSpace(missionId)) return null;
            for (int i=0;i<content.layouts.Length;i++)
            {
                CampaignMissionLayoutEntry entry = content.layouts[i];
                if (entry != null && entry.missionId == missionId)
                {
                    if (entry.data != null)
                    {
                        entry.data.missionId = entry.missionId;
                        entry.data.environment = entry.environment;
                    }
                    return entry.data;
                }
            }
            return null;
        }
        public static bool ValidateAgainstCampaign(out string validationError)
        {
            validationError = string.Empty;
            CampaignMissionLayoutCollection content = Content;
            if (content == null || content.layouts == null ||
                content.layouts.Length != CampaignContent.Missions.Length-1)
                return Fail("Expected exactly fourteen later mission layouts.", out validationError);
            var patrolIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i=1;i<CampaignContent.Missions.Length;i++)
            {
                CampaignMission mission=CampaignContent.Missions[i];
                CampaignMissionLayoutEntry entry=FindEntry(content,mission.id);
                if (entry==null || entry.data==null) return Fail("Missing layout: "+mission.id,out validationError);
                LandingData data=entry.data;
                if (string.IsNullOrWhiteSpace(entry.environment) || data.targets==null ||
                    data.targets.Length!=mission.objectiveIds.Length)
                    return Fail("Invalid mission metadata or objective count: "+mission.id,out validationError);
                if (data.props==null || data.props.Length<8 || data.enemies==null || data.enemies.Length<2)
                    return Fail("Mission needs landmarks and patrols: "+mission.id,out validationError);
                if (mission.id=="01-02" && data.enemies.Length!=17)
                    return Fail("Chapter 01 mission 01-02 must contain exactly 17 authored enemy presences.",out validationError);
                if (mission.id=="01-03" && data.enemies.Length!=16)
                    return Fail("Chapter 01 mission 01-03 must contain exactly 16 authored enemy presences.",out validationError);
                if (mission.chapter==1 && data.enemies.Length>18)
                    return Fail("Chapter 01 mission exceeds the 18-presence authored budget: "+mission.id,out validationError);
                for (int j=0;j<mission.objectiveIds.Length;j++)
                {
                    LandingData.Task target=data.targets[j];
                    if (target==null || target.id!=mission.objectiveIds[j] ||
                        string.IsNullOrWhiteSpace(target.model) || string.IsNullOrWhiteSpace(target.en) ||
                        string.IsNullOrWhiteSpace(target.fa) || target.x < -18f || target.x > 18f ||
                        target.z < 0f || target.z > 283f)
                        return Fail("Invalid objective target: "+mission.id,out validationError);
                }
                for (int j=0;j<data.enemies.Length;j++)
                {
                    LandingData.Patrol patrol=data.enemies[j];
                    if (patrol==null || string.IsNullOrWhiteSpace(patrol.id) ||
                        (patrol.model!="Sentry" && patrol.model!="Warden") ||
                        patrol.x < -18f || patrol.x > 18f || patrol.x2 < -18f || patrol.x2 > 18f ||
                        patrol.z < 0f || patrol.z > 283f || patrol.z2 < 0f || patrol.z2 > 283f)
                        return Fail("Invalid patrol data: "+mission.id,out validationError);
                    if (!patrolIds.Add(patrol.id))
                        return Fail("Duplicate campaign patrol ID: "+patrol.id,out validationError);
                }
            }
            if (!CampaignMissionWorldProfileLibrary.ValidateAgainstCampaign(out validationError)) return false;
            return true;
        }
        private static CampaignMissionLayoutEntry FindEntry(CampaignMissionLayoutCollection content,string missionId)
        {
            if (content==null || content.layouts==null) return null;
            for (int i=0;i<content.layouts.Length;i++)
                if (content.layouts[i]!=null && content.layouts[i].missionId==missionId) return content.layouts[i];
            return null;
        }
        private static bool Fail(string message,out string error) { error=message; return false; }
    }
}
