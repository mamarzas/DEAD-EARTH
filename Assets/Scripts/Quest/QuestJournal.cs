using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.Quests
{
    [Serializable]
    public sealed class ObjectiveProgress
    {
        public string objectiveId;
        public int count;
        public ObjectiveProgress(string id) { objectiveId = id; }
    }

    [Serializable]
    public sealed class QuestProgress
    {
        public string questId;
        public bool completed;
        public List<ObjectiveProgress> objectives = new List<ObjectiveProgress>();
        public QuestProgress(string id) { questId = id; }
    }

    public sealed class QuestJournal : MonoBehaviour
    {
        private readonly Dictionary<string, QuestDefinition> definitions = new Dictionary<string, QuestDefinition>();
        private readonly Dictionary<string, QuestProgress> progress = new Dictionary<string, QuestProgress>();
        public event Action Changed;
        public IReadOnlyDictionary<string, QuestProgress> Progress => progress;

        public void Register(QuestDefinition quest)
        {
            if (quest == null || string.IsNullOrWhiteSpace(quest.questId)) return;
            definitions[quest.questId] = quest;
        }

        public bool StartQuest(string id)
        {
            if (!definitions.TryGetValue(id, out QuestDefinition definition) || progress.ContainsKey(id)) return false;
            QuestProgress state = new QuestProgress(id);
            if (definition.objectives != null)
            {
                for (int i = 0; i < definition.objectives.Length; i++)
                {
                    QuestDefinition.Objective objective = definition.objectives[i];
                    state.objectives.Add(new ObjectiveProgress(objective == null ? string.Empty : objective.id));
                }
            }
            progress.Add(id, state);
            Changed?.Invoke();
            return true;
        }

        public bool AddObjectiveProgress(string questId, string objectiveId, int amount = 1)
        {
            if (amount <= 0 || string.IsNullOrWhiteSpace(objectiveId) ||
                !progress.TryGetValue(questId, out QuestProgress state) || state.completed ||
                !definitions.TryGetValue(questId, out QuestDefinition definition)) return false;

            int index = state.objectives.FindIndex(x => x != null && x.objectiveId == objectiveId);
            if (index < 0 || definition.objectives == null || index >= definition.objectives.Length) return false;
            QuestDefinition.Objective objective = definition.objectives[index];
            if (objective == null) return false;

            state.objectives[index].count = Mathf.Min(Mathf.Max(1, objective.requiredCount),
                state.objectives[index].count + amount);
            bool done = true;
            for (int i = 0; i < definition.objectives.Length; i++)
            {
                QuestDefinition.Objective required = definition.objectives[i];
                if (required != null && (i >= state.objectives.Count || state.objectives[i] == null ||
                    state.objectives[i].count < Mathf.Max(1, required.requiredCount)))
                {
                    done = false;
                    break;
                }
            }
            state.completed = done;
            Changed?.Invoke();
            return true;
        }
    }
}
