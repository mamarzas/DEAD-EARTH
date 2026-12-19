using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.Progression
{
    [Serializable] public sealed class ObjectiveProgress
    {
        public string id;
        public int count;
        public bool complete;
    }
    [Serializable] public sealed class QuestProgress
    {
        public string questId;
        public bool complete;
        public List<ObjectiveProgress> objectives = new List<ObjectiveProgress>();
    }

    /// <summary>Tracks exploration/story objectives only; no combat task model.</summary>
    public sealed class QuestJournal : MonoBehaviour
    {
        [SerializeField] private List<QuestProgress> active = new List<QuestProgress>();
        public IReadOnlyList<QuestProgress> Active => active;
        public event Action Changed;

        public void StartQuest(QuestDefinition definition)
        {
            if (!definition || string.IsNullOrWhiteSpace(definition.questId) ||
                active.Exists(q => q.questId == definition.questId)) return;
            var progress = new QuestProgress { questId = definition.questId };
            foreach (var objective in definition.objectives)
                progress.objectives.Add(new ObjectiveProgress { id = objective.objectiveId });
            active.Add(progress);
            Changed?.Invoke();
        }

        public void AddProgress(string questId, string objectiveId, int amount = 1)
        {
            var quest = active.Find(q => q.questId == questId);
            if (quest == null || quest.complete || amount <= 0) return;
            var objective = quest.objectives.Find(o => o.id == objectiveId);
            if (objective == null || objective.complete) return;
            objective.count += amount;
            Changed?.Invoke();
        }

        public void CompleteObjective(string questId, string objectiveId)
        {
            var quest = active.Find(q => q.questId == questId);
            var objective = quest?.objectives.Find(o => o.id == objectiveId);
            if (objective == null) return;
            objective.complete = true;
            quest.complete = quest.objectives.Count > 0 && quest.objectives.TrueForAll(o => o.complete);
            Changed?.Invoke();
        }
    }
}