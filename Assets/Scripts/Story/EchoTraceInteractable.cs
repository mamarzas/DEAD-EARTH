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
    private bool revealedThisInteraction;

    public event Action<EchoTraceDefinition, bool> Revealed;
    public ActorAction EmbodiedAction => ActorAction.Inspect;
    public float EmbodiedDuration => 1.15f;
    public bool EmbodiedCueValid => revealedThisInteraction;
    public Transform EmbodiedFocusTarget => transform;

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
        revealedThisInteraction = false;
        if (!definition) return;
        revealedThisInteraction = true;

        AdventureSaveSystem save = AdventureSaveSystem.Instance;
        bool isNewDiscovery = save != null && save.TryDiscoverTrace(definition.TraceId);

        // Echo Trace and its evidence projection share one durable commit when possible.
        // If the campaign evidence already existed, still commit the new discovery ID.
        if (isNewDiscovery)
        {
            bool evidenceRecorded = CampaignDirector.Instance != null &&
                CampaignDirector.Instance.DiscoverEvidence(definition.TraceId, 1);
            if (!evidenceRecorded && save != null)
                save.SaveImmediate();
        }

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