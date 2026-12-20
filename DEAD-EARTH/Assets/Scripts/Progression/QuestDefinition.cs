using System;
using UnityEngine;

namespace DeadEarth.Progression
{
    [CreateAssetMenu(menuName = "Dead Earth/Quest", fileName = "Quest_")]
    public sealed class QuestDefinition : ScriptableObject
    {
        public string questId;
        public string titleKey;
        [TextArea] public string descriptionKey;
        public QuestObjective[] objectives;
    }

    [Serializable]
    public sealed class QuestObjective
    {
        public string objectiveId;
        public string descriptionKey;
        [Min(1)] public int requiredCount = 1;
    }
}