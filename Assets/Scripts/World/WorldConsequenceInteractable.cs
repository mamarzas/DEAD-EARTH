using UnityEngine;
using DeadEarth.Audio;
using DeadEarth.Characters;

namespace DeadEarth.World
{
    public enum WorldConsequenceAction
    {
        GeneratorDestroyed = 0,
        SuppliesRecovered = 1,
        SurvivorRescued = 2,
        InfectionNestDestroyed = 3,
        AlarmDisabled = 4,
        SafehouseSecured = 5,
        EvidenceDocumented = 6,
        GeneratorRestored = 7,
        AlarmTriggered = 8
    }

    /// <summary>
    /// Asset-ready bridge for authored generators, caches, rescue points, nests,
    /// alarms, safehouses and evidence props. The stable action ID is saved once.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldConsequenceInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] string actionId;
        [SerializeField] WorldConsequenceAction action;
        [SerializeField, Range(0f, 1f)] float strength = 1f;
        [SerializeField] string promptKey = "interaction.world_action";
        [SerializeField] bool hideAfterComplete = true;

        public string GetPrompt()
        {
            AdventureSaveSystem save = AdventureSaveSystem.Instance;
            if (string.IsNullOrWhiteSpace(actionId)) return string.Empty;
            bool completed = save != null && save.HasCompletedWorldAction(actionId);
            if (completed) return string.Empty;
            return promptKey;
        }

        public void Interact(GameObject actor)
        {
            AdventureSaveSystem save = AdventureSaveSystem.Instance;
            if (save == null || string.IsNullOrWhiteSpace(actionId) ||
                save.HasCompletedWorldAction(actionId))
                return;

            if (!System.Enum.IsDefined(typeof(WorldConsequenceAction), action))
                return;
            WorldConsequenceSignalKind signalKind = ToSignalKind(action);
            if (!save.TryCompleteWorldAction(actionId))
                return;

            // The action ID is committed before the consequence call so a retry after
            // an interruption cannot apply the same authored world action twice.
            if (!WorldConsequenceRuntime.ReportSignalOnce(signalKind, actionId, strength))
                Debug.LogWarning("World action was recorded but its consequence could not be applied: " + actionId);

            float noiseRadius = GetActionNoiseRadius(action);
            if (noiseRadius > 0f)
                PerceptionNoiseBus.Emit(transform.position, noiseRadius, transform, AcousticStimulusKind.Impact);

            if (save.Current.worldMemory == null)
                save.Current.worldMemory = WorldMemoryLedger.CreateEmpty();
            int chapter = Mathf.Max(1, save.Current.campaignChapter);
            string regionId = chapter == 1 ? "redbay" : "chapter-" + chapter.ToString("00");
            WorldMemoryEventData worldEvent = new WorldMemoryEventData
            {
                eventId = "world-action." + actionId,
                idempotencyKey = "world-action:" + actionId,
                regionId = regionId,
                eventType = "world.action.completed",
                sourceId = actionId,
                detailCode = action.ToString(),
                rulesetRevision = "cwm.runtime.v1",
                targetIds = new[] { actionId },
                parentEventIds = System.Array.Empty<string>(),
                tick = save.Current.worldMemory.nextTick,
                sequence = 0,
                persistenceTier = (int)WorldMemoryPersistenceTier.Campaign
            };
            WorldMemoryEventData committed;
            bool eventAdded;
            string memoryError;
            if (!WorldMemoryLedger.TryAppendCampaignEvent(
                save.Current.worldMemory, worldEvent, out committed, out eventAdded, out memoryError))
                Debug.LogWarning("World action was saved, but its memory event was not appended: " + memoryError);

            save.SaveImmediate();
            if (hideAfterComplete)
            {
                Collider[] colliders = GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < colliders.Length; i++)
                    if (colliders[i]) colliders[i].enabled = false;
                Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                    if (renderers[i]) renderers[i].enabled = false;
            }
        }

        static float GetActionNoiseRadius(WorldConsequenceAction value)
        {
            switch (value)
            {
                case WorldConsequenceAction.AlarmTriggered: return 70f;
                case WorldConsequenceAction.GeneratorDestroyed: return 48f;
                case WorldConsequenceAction.GeneratorRestored: return 28f;
                case WorldConsequenceAction.InfectionNestDestroyed: return 36f;
                default: return 0f;
            }
        }

        static WorldConsequenceSignalKind ToSignalKind(WorldConsequenceAction value)
        {
            switch (value)
            {
                case WorldConsequenceAction.GeneratorDestroyed: return WorldConsequenceSignalKind.GeneratorDestroyed;
                case WorldConsequenceAction.GeneratorRestored: return WorldConsequenceSignalKind.GeneratorRestored;
                case WorldConsequenceAction.SuppliesRecovered: return WorldConsequenceSignalKind.SuppliesRecovered;
                case WorldConsequenceAction.SurvivorRescued: return WorldConsequenceSignalKind.SurvivorRescued;
                case WorldConsequenceAction.InfectionNestDestroyed: return WorldConsequenceSignalKind.InfectionNestDestroyed;
                case WorldConsequenceAction.AlarmDisabled: return WorldConsequenceSignalKind.AlarmDisabled;
                case WorldConsequenceAction.AlarmTriggered: return WorldConsequenceSignalKind.AlarmTriggered;
                case WorldConsequenceAction.SafehouseSecured: return WorldConsequenceSignalKind.SafehouseSecured;
                case WorldConsequenceAction.EvidenceDocumented: return WorldConsequenceSignalKind.EvidenceDocumented;
                default: return WorldConsequenceSignalKind.NoiseHeard;
            }
        }
    }
}