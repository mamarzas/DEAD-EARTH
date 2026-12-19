using System;
using UnityEngine;

namespace DeadEarth.Quests
{
    [CreateAssetMenu(menuName = "Dead Earth/Quests/Quest", fileName = "Quest")]
    public sealed class QuestDefinition : ScriptableObject
    {
        [Serializable]
        public sealed class Objective
        {
            public string id;
            [TextArea] public string description;
            [Min(1)] public int requiredCount = 1;
        }

        public string questId;
        public string title;
        [TextArea] public string description;
        public Objective[] objectives = Array.Empty<Objective>();

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(questId)) questId = name.Trim().ToLowerInvariant().Replace(" ", "-");
            if (objectives == null) objectives = Array.Empty<Objective>();
            for (int i = 0; i < objectives.Length; i++)
                if (objectives[i] != null) objectives[i].requiredCount = Mathf.Max(1, objectives[i].requiredCount);
        }
    }
}