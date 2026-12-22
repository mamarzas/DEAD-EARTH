using System;
using UnityEngine;

namespace DeadEarth.Story
{
    [Serializable]
    public sealed class CampaignStoryScriptFile
    {
        public int schemaVersion;
        public string product;
        public string narrativeRevision;
        public CampaignStoryMissionScript[] missions = Array.Empty<CampaignStoryMissionScript>();
        public CampaignStoryEndingScript[] endings = Array.Empty<CampaignStoryEndingScript>();
    }

    [Serializable]
    public sealed class CampaignStoryMissionScript
    {
        public string missionId;
        public int chapter;
        public string title;
        public string location;
        public string logline;
        public string playerGoal;
        public CampaignStoryObjectiveBeat[] objectiveBeats = Array.Empty<CampaignStoryObjectiveBeat>();
        public string debriefEn;
        public string debriefFa;
    }

    [Serializable]
    public sealed class CampaignStoryObjectiveBeat
    {
        public string objectiveId;
        public string[] dialogueBeatIds = Array.Empty<string>();
    }

    [Serializable]
    public sealed class CampaignStoryEndingScript
    {
        public string endingId;
        public string titleFa;
        public string titleEn;
        public string[] dialogueBeatIds = Array.Empty<string>();
        public string epilogueFa;
        public string epilogueEn;
    }

    /// <summary>
    /// Loads the authored campaign director script and routes objective beats through the
    /// existing CampaignDirector dialogue queue. It does not own mission progress or saves.
    /// </summary>
    public static class CampaignStoryScriptLibrary
    {
        private const string ResourcePath = "Campaign/DirectorScripts";
        private static CampaignStoryScriptFile cached;
        private static bool loadAttempted;

        public static CampaignStoryScriptFile Content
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
                            cached = JsonUtility.FromJson<CampaignStoryScriptFile>(asset.text);
                            if (cached == null || cached.schemaVersion != 1)
                                cached = null;
                        }
                        catch (Exception exception)
                        {
                            cached = null;
                            Debug.LogError("Campaign director script could not be parsed: " + exception.Message);
                        }
                    }

                    if (cached == null)
                        Debug.LogWarning("Campaign director script is unavailable. Existing campaign behavior remains active.");
                }
                return cached;
            }
        }

        public static int RequestObjectiveBeats(string missionId, string objectiveId,
            CampaignDirector director = null)
        {
            director = director != null ? director : CampaignDirector.Instance;
            if (director == null || string.IsNullOrWhiteSpace(missionId) ||
                string.IsNullOrWhiteSpace(objectiveId))
                return 0;

            CampaignStoryMissionScript mission = FindMission(missionId);
            if (mission == null || mission.objectiveBeats == null)
                return 0;

            for (int i = 0; i < mission.objectiveBeats.Length; i++)
            {
                CampaignStoryObjectiveBeat beat = mission.objectiveBeats[i];
                if (beat == null || beat.objectiveId != objectiveId || beat.dialogueBeatIds == null)
                    continue;

                int requested = 0;
                for (int j = 0; j < beat.dialogueBeatIds.Length; j++)
                {
                    string id = beat.dialogueBeatIds[j];
                    if (string.IsNullOrWhiteSpace(id)) continue;
                    director.RequestDialogueBeat(id);
                    requested++;
                }
                return requested;
            }
            return 0;
        }

        public static string GetMissionDebrief(string missionId, bool persian)
        {
            CampaignStoryMissionScript mission = FindMission(missionId);
            if (mission == null) return string.Empty;
            return persian ? mission.debriefFa ?? string.Empty : mission.debriefEn ?? string.Empty;
        }

        /// <summary>
        /// Returns the narrative line mapped to the final objective of a mission.
        /// QuietLanding presents this line on the debrief card so its queue is not
        /// interrupted by the mission-complete screen transition.
        /// </summary>
        public static string GetFinalObjectiveDialogueId(string missionId)
        {
            CampaignMission canonical = CampaignDirector.FindMission(missionId);
            CampaignStoryMissionScript script = FindMission(missionId);
            if (canonical == null || script == null || canonical.objectiveIds == null ||
                canonical.objectiveIds.Length == 0 || script.objectiveBeats == null)
                return string.Empty;

            string finalObjectiveId = canonical.objectiveIds[canonical.objectiveIds.Length - 1];
            for (int i = 0; i < script.objectiveBeats.Length; i++)
            {
                CampaignStoryObjectiveBeat beat = script.objectiveBeats[i];
                if (beat != null && beat.objectiveId == finalObjectiveId &&
                    beat.dialogueBeatIds != null && beat.dialogueBeatIds.Length > 0)
                    return beat.dialogueBeatIds[0] ?? string.Empty;
            }
            return string.Empty;
        }

        public static CampaignStoryEndingScript FindEnding(string endingId)
        {
            CampaignStoryScriptFile content = Content;
            if (content == null || content.endings == null || string.IsNullOrWhiteSpace(endingId))
                return null;
            for (int i = 0; i < content.endings.Length; i++)
                if (content.endings[i] != null && content.endings[i].endingId == endingId)
                    return content.endings[i];
            return null;
        }

        public static string[] GetEndingDialogueIds(string endingId)
        {
            CampaignStoryEndingScript ending = FindEnding(endingId);
            if (ending == null || ending.dialogueBeatIds == null)
                return Array.Empty<string>();
            string[] result = new string[ending.dialogueBeatIds.Length];
            Array.Copy(ending.dialogueBeatIds, result, result.Length);
            return result;
        }

        public static string GetEndingTitle(string endingId, bool persian)
        {
            CampaignStoryEndingScript ending = FindEnding(endingId);
            if (ending == null) return endingId ?? string.Empty;
            return persian ? ending.titleFa ?? string.Empty : ending.titleEn ?? string.Empty;
        }

        public static string GetEndingEpilogue(string endingId, bool persian)
        {
            CampaignStoryEndingScript ending = FindEnding(endingId);
            if (ending == null) return string.Empty;
            return persian ? ending.epilogueFa ?? string.Empty : ending.epilogueEn ?? string.Empty;
        }

        public static bool ValidateAgainstCampaign(out string validationError)
        {
            validationError = string.Empty;
            CampaignStoryScriptFile content = Content;
            if (content == null)
                return Fail("DirectorScripts resource is missing or has an unsupported schema.", out validationError);
            if (content.missions == null || content.missions.Length != CampaignContent.Missions.Length)
                return Fail("Director script must contain exactly the 15 canonical missions.", out validationError);

            for (int i = 0; i < CampaignContent.Missions.Length; i++)
            {
                CampaignMission canonical = CampaignContent.Missions[i];
                CampaignStoryMissionScript script = FindMission(canonical.id);
                if (script == null || script.chapter != canonical.chapter)
                    return Fail("Missing or mismatched mission script: " + canonical.id, out validationError);
                if (string.IsNullOrWhiteSpace(script.debriefEn) || string.IsNullOrWhiteSpace(script.debriefFa))
                    return Fail("Mission debrief must be bilingual: " + canonical.id, out validationError);

                string[] mappedObjectives = new string[script.objectiveBeats == null ? 0 : script.objectiveBeats.Length];
                for (int j = 0; j < mappedObjectives.Length; j++)
                {
                    CampaignStoryObjectiveBeat objectiveBeat = script.objectiveBeats[j];
                    if (objectiveBeat == null || string.IsNullOrWhiteSpace(objectiveBeat.objectiveId) ||
                        Array.IndexOf(canonical.objectiveIds, objectiveBeat.objectiveId) < 0)
                        return Fail("Story cue references an objective outside " + canonical.id, out validationError);
                    for (int k = 0; k < j; k++)
                        if (mappedObjectives[k] == objectiveBeat.objectiveId)
                            return Fail("Duplicate objective story cue: " + objectiveBeat.objectiveId, out validationError);
                    mappedObjectives[j] = objectiveBeat.objectiveId;

                    if (objectiveBeat.dialogueBeatIds == null || objectiveBeat.dialogueBeatIds.Length == 0)
                        return Fail("Objective story cue has no dialogue: " + objectiveBeat.objectiveId, out validationError);
                    for (int k = 0; k < objectiveBeat.dialogueBeatIds.Length; k++)
                    {
                        CampaignDialogueBeat dialogue = CampaignContent.FindDialogue(objectiveBeat.dialogueBeatIds[k]);
                        if (dialogue == null || dialogue.missionId != canonical.id)
                            return Fail("Objective story cue has no matching dialogue: " + objectiveBeat.dialogueBeatIds[k], out validationError);
                    }
                }

                // Later chapters use the shared greybox runtime and therefore require a
                // narrative response for every generated objective. Chapter 01 already
                // has its authored objective/dialogue flow in QuietLanding.
                if (canonical.chapter > 1)
                {
                    for (int j = 0; j < canonical.objectiveIds.Length; j++)
                        if (Array.IndexOf(mappedObjectives, canonical.objectiveIds[j]) < 0)
                            return Fail("Later-chapter objective has no director cue: " + canonical.objectiveIds[j], out validationError);
                }
            }

            string[] requiredEndings = { "ending.truth", "ending.sacrifice", "ending.escape" };
            for (int i = 0; i < requiredEndings.Length; i++)
            {
                CampaignStoryEndingScript ending = FindEnding(requiredEndings[i]);
                if (ending == null || ending.dialogueBeatIds == null || ending.dialogueBeatIds.Length == 0 ||
                    string.IsNullOrWhiteSpace(ending.epilogueEn) || string.IsNullOrWhiteSpace(ending.epilogueFa))
                    return Fail("Missing complete ending script: " + requiredEndings[i], out validationError);
                for (int j = 0; j < ending.dialogueBeatIds.Length; j++)
                {
                    CampaignDialogueBeat dialogue = CampaignContent.FindDialogue(ending.dialogueBeatIds[j]);
                    if (dialogue == null || dialogue.missionId != "05-03")
                        return Fail("Ending dialogue is not registered for 05-03: " + ending.dialogueBeatIds[j], out validationError);
                }
            }

            return true;
        }

        private static CampaignStoryMissionScript FindMission(string missionId)
        {
            CampaignStoryScriptFile content = Content;
            if (content == null || content.missions == null) return null;
            for (int i = 0; i < content.missions.Length; i++)
                if (content.missions[i] != null && content.missions[i].missionId == missionId)
                    return content.missions[i];
            return null;
        }

        private static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}
