using System;
using UnityEngine;

namespace DeadEarth.Story
{
    [Serializable]
    public sealed class DialogueLine
    {
        public string speakerKey;
        [TextArea(2, 5)] public string textKey;
        public string nextNodeId;
    }

    [CreateAssetMenu(menuName = "Dead Earth/Dialogue", fileName = "Dialogue_")]
    public sealed class DialogueSequence : ScriptableObject
    {
        public string sequenceId;
        public DialogueLine[] lines;
    }

    /// <summary>Data-driven dialogue cursor. UI subscribes to LineChanged.</summary>
    public sealed class DialoguePlayer : MonoBehaviour
    {
        public event Action<DialogueLine> LineChanged;
        private DialogueSequence sequence;
        private int index = -1;
        public bool IsPlaying => sequence && index >= 0 && index < sequence.lines.Length;

        public void Begin(DialogueSequence value)
        {
            if (!value || value.lines == null || value.lines.Length == 0) return;
            sequence = value;
            index = 0;
            LineChanged?.Invoke(sequence.lines[index]);
        }

        public void Advance()
        {
            if (!IsPlaying) return;
            index++;
            LineChanged?.Invoke(IsPlaying ? sequence.lines[index] : null);
        }

        public void End()
        {
            sequence = null;
            index = -1;
            LineChanged?.Invoke(null);
        }
    }
}