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
                for (int i = 0; i < definition.objectives.Length; i++)
                    if (definition.objectives[i] != null) state.objectives.Add(new ObjectiveProgress(definition.objectives[i].id));
            progress.Add(id, state); Changed?.Invoke(); return true;
        }

        public bool AddObjectiveProgress(string questId, string objectiveId, int amount = 1)
        {
            if (amount <= 0 || !progress.TryGetValue(questId, out QuestProgress state) || state.completed ||
                !definitions.TryGetValue(questId, out QuestDefinition definition)) return false;
            int index = state.objectives.FindIndex(x => x.objectiveId == objectiveId);
            if (index < 0 || index >= definition.objectives.Length) return false;
            state.objectives[index].count = Mathf.Min(definition.objectives[index].requiredCount, state.objectives[index].count + amount);
            bool done = true;
            for (int i = 0; i < state.objectives.Count; i++)
                if (state.objectives[i].count < definition.objectives[i].requiredCount) { done = false; break; }
            state.completed = done; Changed?.Invoke(); return true;
        }
    }
}