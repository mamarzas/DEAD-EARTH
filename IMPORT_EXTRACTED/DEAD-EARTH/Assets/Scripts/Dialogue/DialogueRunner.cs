using System;
using UnityEngine;

namespace DeadEarth.Dialogue
{
    public sealed class DialogueRunner : MonoBehaviour
    {
        public DialogueNode Current { get; private set; }
        public bool IsRunning => Current != null;
        public event Action<DialogueNode> NodeChanged;
        public event Action Ended;

        public void Begin(DialogueNode first)
        {
            if (first == null) { End(); return; }
            Current = first;
            NodeChanged?.Invoke(Current);
        }

        public void Continue()
        {
            if (Current == null || (Current.choices != null && Current.choices.Length > 0)) return;
            MoveTo(Current.next);
        }

        public bool Choose(int index)
        {
            if (Current == null || Current.choices == null ||
                index < 0 || index >= Current.choices.Length) return false;
            DialogueNode.Choice choice = Current.choices[index];
            if (choice == null) return false;
            MoveTo(choice.next);
            return true;
        }

        public void End()
        {
            if (Current == null) return;
            Current = null;
            NodeChanged?.Invoke(null);
            Ended?.Invoke();
        }

        private void MoveTo(DialogueNode next)
        {
            if (next == null) { End(); return; }
            Current = next;
            NodeChanged?.Invoke(Current);
        }
    }
}
