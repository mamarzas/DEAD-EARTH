using System;
using UnityEngine;

namespace DeadEarth.Dialogue
{
    [CreateAssetMenu(menuName = "Dead Earth/Dialogue/Node", fileName = "DialogueNode")]
    public sealed class DialogueNode : ScriptableObject
    {
        [Serializable]
        public sealed class Choice
        {
            public string text;
            public DialogueNode next;
        }
        public string speaker;
        [TextArea(2, 6)] public string text;
        public Choice[] choices = Array.Empty<Choice>();
        public DialogueNode next;
    }
}