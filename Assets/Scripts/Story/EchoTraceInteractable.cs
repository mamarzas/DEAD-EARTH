using System;
using UnityEngine;
using DeadEarth.Story;

/// <summary>
/// A replayable, persistent environmental-memory interaction.
/// UI can subscribe to Revealed to present a waveform/transcript without a permanent HUD icon.
/// </summary>
[DisallowMultipleComponent]
public sealed class EchoTraceInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private EchoTraceDefinition definition;
    [SerializeField] private AudioSource playbackSource;

    public event Action<EchoTraceDefinition, bool> Revealed;

    public string GetPrompt()
    {
        if (!definition) return string.Empty;
        AdventureSaveSystem save = AdventureSaveSystem.Instance;
        return save != null && save.HasDiscoveredTrace(definition.TraceId)
            ? definition.ReplayPromptKey
            : definition.DiscoverPromptKey;
    }

    public void Interact(GameObject actor)
    {
        if (!definition) return;

        AdventureSaveSystem save = AdventureSaveSystem.Instance;
        bool isNewDiscovery = save != null && save.TryDiscoverTrace(definition.TraceId);

        if (playbackSource && definition.AudioFragment)
        {
            playbackSource.Stop();
            playbackSource.PlayOneShot(definition.AudioFragment);
        }

        Revealed?.Invoke(definition, isNewDiscovery);
    }
}