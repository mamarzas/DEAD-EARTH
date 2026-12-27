using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using DeadEarth.Characters;

/// <summary>Offline save-point interaction with a stable authored ID.</summary>
[DisallowMultipleComponent]
public sealed class CheckpointInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string checkpointId = "checkpoint.coastal";
    [SerializeField] private string promptKey = "interaction.checkpoint.activate";
    [SerializeField] private string activePromptKey = "interaction.checkpoint.active";

    public event Action<string> Activated;

    public bool IsActive
    {
        get
        {
            AdventureSaveSystem save = AdventureSaveSystem.Instance;
            return save != null && save.Current.checkpointId == checkpointId;
        }
    }

    public string GetPrompt() => IsActive ? activePromptKey : promptKey;

    public void Interact(GameObject actor)
    {
        if (!actor || string.IsNullOrWhiteSpace(checkpointId)) return;
        AdventureSaveSystem save = AdventureSaveSystem.Instance;
        if (save == null) return;

        FieldActor fieldActor = actor.GetComponent<FieldActor>();
        if (!fieldActor) fieldActor = actor.GetComponentInParent<FieldActor>();
        if (fieldActor == null || fieldActor.Health == null || !fieldActor.Health.IsAlive)
            return;

        fieldActor.Snapshot();
        save.SetCheckpoint(actor.transform, SceneManager.GetActiveScene().name, checkpointId);
        save.SaveImmediate();
        Activated?.Invoke(checkpointId);
    }
}
