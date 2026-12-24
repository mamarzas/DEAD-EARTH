using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using DeadEarth.World;
using DeadEarth.App;
using DeadEarth.Progression;

namespace DeadEarth.Story
{
    /// <summary>Single source of truth for authored campaign progress, choices, evidence and endings.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class CampaignDirector : MonoBehaviour
    {
        public static CampaignDirector Instance { get; private set; }
        public CampaignMission CurrentMission { get; private set; }
        public event Action<CampaignMission> MissionChanged;
        public event Action<string> ObjectiveCompleted;
        public event Action<CampaignMission> MissionReadyToAdvance;
        public event Action<CampaignChoice> ChoiceRequested;
        public event Action<string, bool> ChoiceResolved;
        public event Action<string> RadioRequested;
        public event Action<CampaignDialogueBeat> DialogueRequested;
        public event Action<string> EndingResolved;
        public event Action<string, string> ApproachResolved;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this; DontDestroyOnLoad(gameObject); EnsureState();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start() { EnsureState(); ResolveCurrentMission(); }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) { ResolveCurrentMission(); }

        public void StartCampaign()
        {
            AdventureSaveSystem save = AdventureSaveSystem.Instance;
            if (save == null) return;
            AdventureSaveData d = save.Current;
            d.lastScene = "Chapter01";
            d.campaignOptionAIds = Array.Empty<string>();
            d.hasPlayerPosition = d.hasCheckpoint = d.hasLoadout = d.medicalUsed = false;
            d.checkpointId = d.checkpointScene = string.Empty;
            d.playerPosition = new float[3]; d.checkpointPosition = new float[3];
            d.clearedPatrolIds = d.discoveredTraceIds = Array.Empty<string>();
            d.worldMemory = WorldMemoryLedger.CreateEmpty();
            d.worldConsequences = new WorldConsequenceSaveData();
            d.hasSurvivalState = true;
            d.survivalHydration = 100f; d.survivalNutrition = 100f;
            d.survivalFatigue = 0f; d.survivalStress = 0f;
            d.completedWorldActionIds = Array.Empty<string>();
            WeaponProgression.ResetForNewCampaign(d);
            d.campaignChapter=1; d.campaignMissionId="01-01"; d.campaignObjectiveIds=Array.Empty<string>();
            d.campaignChoiceIds=Array.Empty<string>(); d.campaignRadioBeatIds=Array.Empty<string>(); d.campaignDialogueBeatIds=Array.Empty<string>();
            d.campaignEvidenceIds=Array.Empty<string>(); d.campaignEvidenceScore=0; d.campaignSquadTrust=0;
            d.campaignSurvivorsSaved=0; d.campaignShadowRescued=false; d.campaignStealthEvidence=false;
            d.campaignEldraskiAlive=true; d.campaignCypherTrust=0; d.campaignEnding=string.Empty; d.storyChapter=1;
            save.Save(); ResolveCurrentMission();
        }

        public void BeginMission(string missionId)
        {
            CampaignMission mission=FindMission(missionId);
            if (mission==null || AdventureSaveSystem.Instance==null || !IsMissionUnlocked(mission)) return;
            AdventureSaveData d=AdventureSaveSystem.Instance.Current;
            bool changingMission = d.campaignMissionId != mission.id;
            string nextScene = CampaignMissionSceneCatalog.SceneNameFor(mission);
            bool changingScene = !string.Equals(d.lastScene, nextScene, StringComparison.Ordinal);
            if (changingScene && GameFlowController.Instance == null)
            {
                Debug.LogError("Cannot begin a mission in another scene because GameFlowController is missing.");
                return;
            }
            d.campaignMissionId=mission.id; d.campaignChapter=mission.chapter; d.storyChapter=mission.chapter;
            if (changingMission) d.campaignObjectiveIds=Array.Empty<string>();
            if (changingScene)
            {
                d.hasPlayerPosition = false;
                d.playerPosition = new float[3];
                d.hasCheckpoint = false;
                d.checkpointId = string.Empty;
                d.checkpointScene = string.Empty;
                d.checkpointPosition = new float[3];
            }
            d.lastScene=nextScene;
            AdventureSaveSystem.SaveCurrent();
            CurrentMission=mission;
            MissionChanged?.Invoke(mission);
            // GameFlowController remains the single owner of scene transitions.
            if (changingScene && GameFlowController.Instance != null)
                GameFlowController.Instance.LoadChapter(nextScene);
        }

        public bool CompleteObjective(string objectiveId)
        {
            if (string.IsNullOrWhiteSpace(objectiveId) || CurrentMission==null ||
                CurrentMission.objectiveIds==null ||
                Array.IndexOf(CurrentMission.objectiveIds,objectiveId)<0) return false;
            AdventureSaveData d=AdventureSaveSystem.Instance!=null?AdventureSaveSystem.Instance.Current:null;
            if (d==null || Contains(d.campaignObjectiveIds,objectiveId)) return false;
            d.campaignObjectiveIds=Append(d.campaignObjectiveIds,objectiveId);
            ObjectiveCompleted?.Invoke(objectiveId);
            RecordCampaignMemoryEvent("campaign.objective.completed", objectiveId, "objective.completed");
            if (objectiveId.IndexOf("safehouse", StringComparison.OrdinalIgnoreCase) >= 0)
                WorldConsequenceRuntime.ReportSignal(WorldConsequenceSignalKind.SafehouseSecured, objectiveId);
            else if (objectiveId.IndexOf("nest", StringComparison.OrdinalIgnoreCase) >= 0)
                WorldConsequenceRuntime.ReportSignal(WorldConsequenceSignalKind.InfectionNestDestroyed, objectiveId);
            AdventureSaveSystem.SaveCurrent();
            if (AreObjectivesComplete(CurrentMission)) MissionReadyToAdvance?.Invoke(CurrentMission);
            return true;
        }

        public bool RecordCurrentMissionCompletion()
        {
            if (CurrentMission==null || !AreObjectivesComplete(CurrentMission) ||
                AdventureSaveSystem.Instance==null) return false;
            WeaponProgression.CompleteMission(CurrentMission.id, AdventureSaveSystem.Instance.Current);
            RecordCampaignMemoryEvent("campaign.mission.completed", CurrentMission.id, "mission.completed");
            AdventureSaveSystem.SaveCurrent();
            return true;
        }

        public bool AdvanceMission()
        {
            if (CurrentMission==null || !AreObjectivesComplete(CurrentMission)) return false;
            int index=Array.IndexOf(CampaignContent.Missions,CurrentMission);
            if (index<0) return false;
            RecordCurrentMissionCompletion();
            if (index+1>=CampaignContent.Missions.Length)
            {
                string ending=ResolveEnding(); EndingResolved?.Invoke(ending); return true;
            }
            BeginMission(CampaignContent.Missions[index+1].id);
            return CurrentMission == CampaignContent.Missions[index+1];
        }

        public bool AreObjectivesComplete(CampaignMission mission)
        {
            AdventureSaveData d=AdventureSaveSystem.Instance!=null?AdventureSaveSystem.Instance.Current:null;
            if (mission==null || d==null || mission.objectiveIds==null || mission.objectiveIds.Length==0) return false;
            for(int i=0;i<mission.objectiveIds.Length;i++) if(!Contains(d.campaignObjectiveIds,mission.objectiveIds[i])) return false;
            return true;
        }

        public bool IsObjectiveComplete(string id)
        {
            AdventureSaveData d=AdventureSaveSystem.Instance!=null?AdventureSaveSystem.Instance.Current:null;
            return d!=null && Contains(d.campaignObjectiveIds,id);
        }

        public void RequestChoice(string choiceId)
        {
            CampaignChoice choice=FindChoice(choiceId);
            AdventureSaveData d=AdventureSaveSystem.Instance!=null?AdventureSaveSystem.Instance.Current:null;
            if(choice!=null && d!=null && !Contains(d.campaignChoiceIds,choiceId) &&
                IsChoiceAvailable(choiceId)) ChoiceRequested?.Invoke(choice);
        }

        public bool ResolveChoice(string choiceId,bool chooseA)
        {
            CampaignChoice c=FindChoice(choiceId);
            AdventureSaveData d=AdventureSaveSystem.Instance!=null?AdventureSaveSystem.Instance.Current:null;
            if(c==null || d==null || Contains(d.campaignChoiceIds,choiceId) ||
                !IsChoiceAvailable(choiceId)) return false;
            d.campaignChoiceIds=Append(d.campaignChoiceIds,choiceId);
            if (chooseA) d.campaignOptionAIds=Append(d.campaignOptionAIds,choiceId);
            d.campaignSquadTrust=Mathf.Clamp(d.campaignSquadTrust+(chooseA?c.trustA:c.trustB),-5,10);
            d.campaignEvidenceScore=Mathf.Clamp(d.campaignEvidenceScore+(chooseA?c.evidenceA:c.evidenceB),0,20);
            d.campaignSurvivorsSaved=Mathf.Clamp(d.campaignSurvivorsSaved+(chooseA?c.survivorA:c.survivorB),0,20);
            if(chooseA?c.stealthA:c.stealthB) d.campaignStealthEvidence=true;
            if(choiceId=="choice.shadow") d.campaignShadowRescued=chooseA;
            if(choiceId=="choice.cypher") d.campaignCypherTrust+=chooseA?1:-1;
            RecordCampaignMemoryEvent("campaign.choice.resolved", choiceId, chooseA ? "choice.a" : "choice.b");
            int survivorsSaved = chooseA ? c.survivorA : c.survivorB;
            if (survivorsSaved > 0)
                WorldConsequenceRuntime.ReportSignal(WorldConsequenceSignalKind.SurvivorRescued, choiceId, Mathf.Clamp01(survivorsSaved / 3f));
            if (choiceId == "choice.medkit" && chooseA)
                WorldConsequenceRuntime.ReportSignal(WorldConsequenceSignalKind.SuppliesRecovered, choiceId, 0.5f);
            AdventureSaveSystem.SaveCurrent(); ChoiceResolved?.Invoke(choiceId,chooseA); return true;
        }


        public bool HasResolvedApproach(string missionId)
        {
            AdventureSaveData data = AdventureSaveSystem.Instance != null ? AdventureSaveSystem.Instance.Current : null;
            WorldMemorySaveData memory = data != null ? data.worldMemory : null;
            if (memory == null || memory.events == null) return false;
            for (int i = 0; i < memory.events.Length; i++)
            {
                WorldMemoryEventData item = memory.events[i];
                if (item != null && item.eventType == "campaign.approach.resolved" && item.sourceId == missionId)
                    return true;
            }
            return false;
        }

        public string GetResolvedApproachId(string missionId)
        {
            AdventureSaveData data = AdventureSaveSystem.Instance != null ? AdventureSaveSystem.Instance.Current : null;
            WorldMemorySaveData memory = data != null ? data.worldMemory : null;
            if (memory == null || memory.events == null) return string.Empty;
            for (int i = memory.events.Length - 1; i >= 0; i--)
            {
                WorldMemoryEventData item = memory.events[i];
                if (item != null && item.eventType == "campaign.approach.resolved" &&
                    item.sourceId == missionId)
                    return item.detailCode ?? string.Empty;
            }
            return string.Empty;
        }

        public bool ResolveApproach(string approachId)
        {
            CampaignMission mission = CurrentMission;
            AdventureSaveData data = AdventureSaveSystem.Instance != null ? AdventureSaveSystem.Instance.Current : null;
            if (mission == null || data == null || HasResolvedApproach(mission.id)) return false;
            CampaignApproachOption option = CampaignApproachLibrary.FindOption(mission.id, approachId);
            if (option == null) return false;
            if (data.worldMemory == null) data.worldMemory = WorldMemoryLedger.CreateEmpty();

            string regionId = mission.chapter == 1 ? "redbay" : "chapter-" + mission.chapter.ToString("00");
            WorldMemoryEventData proposed = new WorldMemoryEventData
            {
                eventId = "event.campaign.approach." + mission.id,
                idempotencyKey = "campaign-approach:" + mission.id,
                regionId = regionId,
                eventType = "campaign.approach.resolved",
                sourceId = mission.id,
                detailCode = option.id,
                rulesetRevision = "freedom.approach.v1",
                targetIds = new[] { option.id },
                parentEventIds = Array.Empty<string>(),
                tick = data.worldMemory.nextTick,
                sequence = 0,
                persistenceTier = (int)WorldMemoryPersistenceTier.Campaign
            };

            WorldMemoryEventData committed;
            bool added;
            string error;
            if (!WorldMemoryLedger.TryAppendCampaignEvent(data.worldMemory, proposed, out committed, out added, out error))
            {
                if (!string.IsNullOrEmpty(error)) Debug.LogWarning("Campaign approach was not committed: " + error);
                return false;
            }
            if (!added) return false;

            if (!WorldConsequenceRuntime.ReportSignalOnce(option.signalKind,
                "approach-" + mission.id + "-" + option.id, option.strength))
                Debug.LogWarning("Approach was saved, but its regional consequence could not be applied: " + option.id);

            AdventureSaveSystem.SaveCurrent();
            ApproachResolved?.Invoke(mission.id, option.id);
            return true;
        }

        private bool IsChoiceAvailable(string choiceId)
        {
            if (CurrentMission == null) return false;
            string requiredMission;
            switch (choiceId)
            {
                case "choice.medkit": requiredMission = "01-01"; break;
                case "choice.eldraski": requiredMission = "01-02"; break;
                case "choice.convoy": requiredMission = "02-02"; break;
                case "choice.cypher": requiredMission = "04-01"; break;
                case "choice.shadow": requiredMission = "04-02"; break;
                case "choice.evidence": requiredMission = "05-02"; break;
                default: return false;
            }
            return CurrentMission.id == requiredMission;
        }

        public void SetEldraskiAlive(bool alive)
        {
            if (AdventureSaveSystem.Instance == null) return;
            AdventureSaveSystem.Instance.Current.campaignEldraskiAlive = alive;
            AdventureSaveSystem.SaveCurrent();
        }

        public bool DiscoverEvidence(string evidenceId,int score=1)
        {
            AdventureSaveData d=AdventureSaveSystem.Instance!=null?AdventureSaveSystem.Instance.Current:null;
            if(d==null || string.IsNullOrWhiteSpace(evidenceId) || Contains(d.campaignEvidenceIds,evidenceId)) return false;
            d.campaignEvidenceIds=Append(d.campaignEvidenceIds,evidenceId);
            d.campaignEvidenceScore=Mathf.Clamp(d.campaignEvidenceScore+Mathf.Max(0,score),0,20);
            RecordCampaignMemoryEvent("campaign.evidence.discovered", evidenceId, "evidence.discovered");
            WorldConsequenceRuntime.ReportSignal(WorldConsequenceSignalKind.EvidenceDocumented, evidenceId,
                Mathf.Clamp01(Mathf.Max(1, score) / 3f));
            AdventureSaveSystem.SaveCurrent(); return true;
        }

        public void RequestRadio(string radioId)
        {
            string line=CampaignContent.RadioLine(radioId);
            if(!string.IsNullOrEmpty(line)) RadioRequested?.Invoke(line);
        }

        public void RequestDialogueBeat(string dialogueId)
        {
            CampaignDialogueBeat beat=CampaignContent.FindDialogue(dialogueId);
            AdventureSaveData d=AdventureSaveSystem.Instance!=null?AdventureSaveSystem.Instance.Current:null;
            if(beat==null || d==null || Contains(d.campaignDialogueBeatIds,dialogueId)) return;
            if(CurrentMission!=null && beat.missionId!=CurrentMission.id) return;
            d.campaignDialogueBeatIds=Append(d.campaignDialogueBeatIds,dialogueId);
            AdventureSaveSystem.SaveCurrent();
            DialogueRequested?.Invoke(beat);
        }

        public string ResolveEnding()
        {
            AdventureSaveData d=AdventureSaveSystem.Instance!=null?AdventureSaveSystem.Instance.Current:null;
            if(d==null) return "ending.escape";
            if(d.campaignEvidenceScore>=5 && d.campaignStealthEvidence && d.campaignEldraskiAlive)
                d.campaignEnding="ending.truth";
            else if(d.campaignEvidenceScore>=3 && d.campaignSquadTrust>=2 && d.campaignEldraskiAlive && d.campaignShadowRescued)
                d.campaignEnding="ending.sacrifice";
            else d.campaignEnding="ending.escape";
            AdventureSaveSystem.SaveCurrent(); return d.campaignEnding;
        }

        public static CampaignMission FindMission(string id)
        { for(int i=0;i<CampaignContent.Missions.Length;i++) if(CampaignContent.Missions[i].id==id) return CampaignContent.Missions[i]; return null; }
        public static CampaignChoice FindChoice(string id)
        { for(int i=0;i<CampaignContent.Choices.Length;i++) if(CampaignContent.Choices[i].id==id) return CampaignContent.Choices[i]; return null; }

        private bool IsMissionUnlocked(CampaignMission mission)
        {
            AdventureSaveData d=AdventureSaveSystem.Instance.Current;
            if(mission.id=="01-01") return true;
            int index=Array.IndexOf(CampaignContent.Missions,mission);
            if(index<=0) return false;
            CampaignMission previous=CampaignContent.Missions[index-1];
            return d.campaignChapter>mission.chapter || d.campaignMissionId==mission.id ||
                (d.campaignMissionId==previous.id && AreObjectivesComplete(previous));
        }
        private void ResolveCurrentMission()
        {
            AdventureSaveData d=AdventureSaveSystem.Instance!=null?AdventureSaveSystem.Instance.Current:null;
            if(d==null) return;
            CurrentMission=FindMission(d.campaignMissionId);
            if(CurrentMission==null) { CurrentMission=CampaignContent.Missions[0]; d.campaignMissionId=CurrentMission.id; }
            MissionChanged?.Invoke(CurrentMission);
        }
        private void EnsureState()
        {
            AdventureSaveData d=AdventureSaveSystem.Instance!=null?AdventureSaveSystem.Instance.Current:null;
            if(d==null) return;
            if(string.IsNullOrEmpty(d.campaignMissionId)) d.campaignMissionId="01-01";
            if(d.campaignObjectiveIds==null) d.campaignObjectiveIds=Array.Empty<string>();
            if(d.campaignChoiceIds==null) d.campaignChoiceIds=Array.Empty<string>();
            if(d.campaignRadioBeatIds==null) d.campaignRadioBeatIds=Array.Empty<string>();
            if(d.campaignDialogueBeatIds==null) d.campaignDialogueBeatIds=Array.Empty<string>();
            if(d.campaignEvidenceIds==null) d.campaignEvidenceIds=Array.Empty<string>();
        }
        private void RecordCampaignMemoryEvent(string eventType, string sourceId, string detailCode)
        {
            AdventureSaveData data = AdventureSaveSystem.Instance != null
                ? AdventureSaveSystem.Instance.Current : null;
            if (data == null || string.IsNullOrWhiteSpace(sourceId)) return;
            if (data.worldMemory == null) data.worldMemory = WorldMemoryLedger.CreateEmpty();

            int chapter = Mathf.Max(1, data.campaignChapter);
            string regionId = chapter == 1 ? "redbay" : "chapter-" + chapter.ToString("00");
            WorldMemoryEventData proposed = new WorldMemoryEventData
            {
                eventId = eventType + "." + sourceId,
                idempotencyKey = eventType + ":" + sourceId,
                regionId = regionId,
                eventType = eventType,
                sourceId = sourceId,
                detailCode = detailCode,
                rulesetRevision = "cwm.runtime.v1",
                targetIds = new[] { sourceId },
                parentEventIds = Array.Empty<string>(),
                tick = data.worldMemory.nextTick,
                sequence = 0,
                persistenceTier = (int)WorldMemoryPersistenceTier.Campaign
            };
            WorldMemoryEventData committed;
            bool added;
            string error;
            if (!WorldMemoryLedger.TryAppendCampaignEvent(
                data.worldMemory, proposed, out committed, out added, out error) &&
                !string.IsNullOrEmpty(error))
                Debug.LogWarning("Campaign memory event was not recorded: " + error);
        }

        private static bool Contains(string[] values,string value)
        { if(values==null) return false; for(int i=0;i<values.Length;i++) if(values[i]==value) return true; return false; }
        private static string[] Append(string[] values,string value)
        { values=values??Array.Empty<string>(); string[] next=new string[values.Length+1]; Array.Copy(values,next,values.Length); next[next.Length-1]=value; return next; }
        private void OnDestroy() { if(Instance==this) { SceneManager.sceneLoaded -= HandleSceneLoaded; Instance=null; } }
    }
}