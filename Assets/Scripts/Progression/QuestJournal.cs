using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.Progression
{
    [Serializable]
    public sealed class ObjectiveProgress
    {
        public string id;
        public int count;
        public bool complete;
    }

    [Serializable]
    public sealed class QuestProgress
    {
        public string questId;
        public bool complete;
        public List<ObjectiveProgress> objectives = new List<ObjectiveProgress>();
    }

    /// <summary>Single authoritative journal for authored exploration, story and combat objectives.</summary>
    public sealed class QuestJournal : MonoBehaviour
    {
        [SerializeField] private List<QuestProgress> active = new List<QuestProgress>();
        private readonly Dictionary<string, QuestDefinition> definitions = new Dictionary<string, QuestDefinition>();
        public IReadOnlyList<QuestProgress> Active => active;
        public event Action Changed;

        public void StartQuest(QuestDefinition definition)
        {
            if (!definition || string.IsNullOrWhiteSpace(definition.questId) ||
                active.Exists(q => q != null && q.questId == definition.questId)) return;

            definitions[definition.questId] = definition;
            QuestProgress progress = new QuestProgress { questId = definition.questId };
            if (definition.objectives != null)
            {
                foreach (QuestObjective objective in definition.objectives)
                {
                    if (objective == null) continue;
                    progress.objectives.Add(new ObjectiveProgress { id = objective.objectiveId });
                }
            }
            active.Add(progress);
            Changed?.Invoke();
        }

        public bool AddProgress(string questId, string objectiveId, int amount = 1)
        {
            if (amount <= 0 || string.IsNullOrWhiteSpace(questId) || string.IsNullOrWhiteSpace(objectiveId))
                return false;

            QuestProgress quest = active.Find(q => q != null && q.questId == questId);
            if (quest == null || quest.complete || !definitions.TryGetValue(questId, out QuestDefinition definition))
                return false;

            int index = quest.objectives.FindIndex(o => o != null && o.id == objectiveId);
            if (index < 0 || definition.objectives == null) return false;
            QuestObjective objective = Array.Find(definition.objectives, o => o != null && o.objectiveId == objectiveId);
            if (objective == null) return false;

            ObjectiveProgress progress = quest.objectives[index];
            if (progress.complete) return false;
            progress.count = Mathf.Min(Mathf.Max(1, objective.requiredCount), progress.count + amount);
            progress.complete = progress.count >= Mathf.Max(1, objective.requiredCount);
            RefreshCompletion(quest);
            Changed?.Invoke();
            return true;
        }

        public bool CompleteObjective(string questId, string objectiveId)
        {
            if (string.IsNullOrWhiteSpace(questId) || string.IsNullOrWhiteSpace(objectiveId))
                return false;

            QuestProgress quest = active.Find(q => q != null && q.questId == questId);
            if (quest == null || quest.complete || !definitions.TryGetValue(questId, out QuestDefinition definition))
                return false;

            int index = quest.objectives.FindIndex(o => o != null && o.id == objectiveId);
            if (index < 0 || definition.objectives == null) return false;
            QuestObjective objective = Array.Find(definition.objectives, o => o != null && o.objectiveId == objectiveId);
            if (objective == null || quest.objectives[index].complete) return false;

            quest.objectives[index].count = Mathf.Max(1, objective.requiredCount);
            quest.objectives[index].complete = true;
            RefreshCompletion(quest);
            Changed?.Invoke();
            return true;
        }

        private static void RefreshCompletion(QuestProgress quest)
        {
            quest.complete = quest.objectives.Count > 0 && quest.objectives.TrueForAll(o => o != null && o.complete);
        }
    }
}