using System;
using UnityEngine;
using DeadEarth.Audio;
using DeadEarth.Story;
using DeadEarth.Characters;

/// <summary>
/// A replayable, persistent environmental-memory interaction.
/// UI can subscribe to Revealed to present a waveform/transcript without a permanent HUD icon.
/// </summary>
[DisallowMultipleComponent]
public sealed class EchoTraceInteractable : MonoBehaviour, IInteractable, IActorEmbodimentCue
{
    [SerializeField] private EchoTraceDefinition definition;
    [SerializeField] private AudioSource playbackSource;
    [SerializeField] private string objectiveId;
    [SerializeField] private string requiredMissionId;
    private bool revealedThisInteraction;

    public event Action<EchoTraceDefinition, bool> Revealed;
    public ActorAction EmbodiedAction => ActorAction.Inspect;
    public float EmbodiedDuration => 1.15f;
    public bool EmbodiedCueValid => revealedThisInteraction;
    public Transform EmbodiedFocusTarget => transform;

    public string GetPrompt()
    {
        if (!definition || !IsAvailableForCurrentMission()) return string.Empty;
        AdventureSaveSystem save = AdventureSaveSystem.Instance;
        return save != null && save.HasDiscoveredTrace(definition.TraceId)
            ? definition.ReplayPromptKey
            : definition.DiscoverPromptKey;
    }

    private bool IsAvailableForCurrentMission()
    {
        if (string.IsNullOrWhiteSpace(requiredMissionId)) return true;
        CampaignDirector director = CampaignDirector.Instance;
        return director != null && director.CurrentMission != null &&
            string.Equals(director.CurrentMission.id, requiredMissionId, StringComparison.Ordinal);
    }

    public void Interact(GameObject actor)
    {
        revealedThisInteraction = false;
        if (!definition || !IsAvailableForCurrentMission()) return;
        revealedThisInteraction = true;

        AdventureSaveSystem save = AdventureSaveSystem.Instance;
        bool isNewDiscovery = save != null && save.TryDiscoverTrace(definition.TraceId);

        // Echo Trace is a persistent story collectible: commit a first discovery immediately
        // so an app interruption cannot erase the player's narrative progress.
        if (isNewDiscovery) save.Save();
        if (isNewDiscovery && CampaignDirector.Instance != null)
            CampaignDirector.Instance.DiscoverEvidence(definition.TraceId, 1);

        // Optional world-object binding: a recorder can complete its authored mission
        // objective as well as persist the evidence. Empty by default for legacy traces.
        if (!string.IsNullOrWhiteSpace(objectiveId) && CampaignDirector.Instance != null)
            CampaignDirector.Instance.CompleteObjective(objectiveId);

        if (playbackSource && definition.AudioFragment)
        {
            DeadEarthAudioDirector director = DeadEarthAudioDirector.EnsureInstance();
            if (director && definition.AudioFragment &&
                director.PlayClip3D(
                    definition.AudioFragment,
                    transform.position,
                    AudioBusId.ECHO_TRACE,
                    1f,
                    0.5f,
                    34f,
                    AudioSoundProfile.Dialogue,
                    transform))
            {
                if (playbackSource) playbackSource.Stop();
            }
            else if (playbackSource)
            {
                playbackSource.Stop();
                playbackSource.PlayOneShot(definition.AudioFragment);
            }
        }

        Revealed?.Invoke(definition, isNewDiscovery);
    }
}