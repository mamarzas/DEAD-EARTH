using UnityEngine;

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
        EvidenceDocumented = 6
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
            if (completed) return hideAfterComplete ? string.Empty : promptKey + ".completed";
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
            save.Save();
            if (hideAfterComplete)
            {
                Collider[] colliders = GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < colliders.Length; i++)
                    if (colliders[i]) colliders[i].enabled = false;
            }
        }

        static WorldConsequenceSignalKind ToSignalKind(WorldConsequenceAction value)
        {
            switch (value)
            {
                case WorldConsequenceAction.GeneratorDestroyed: return WorldConsequenceSignalKind.GeneratorDestroyed;
                case WorldConsequenceAction.SuppliesRecovered: return WorldConsequenceSignalKind.SuppliesRecovered;
                case WorldConsequenceAction.SurvivorRescued: return WorldConsequenceSignalKind.SurvivorRescued;
                case WorldConsequenceAction.InfectionNestDestroyed: return WorldConsequenceSignalKind.InfectionNestDestroyed;
                case WorldConsequenceAction.AlarmDisabled: return WorldConsequenceSignalKind.AlarmDisabled;
                case WorldConsequenceAction.SafehouseSecured: return WorldConsequenceSignalKind.SafehouseSecured;
                case WorldConsequenceAction.EvidenceDocumented: return WorldConsequenceSignalKind.EvidenceDocumented;
                default: return WorldConsequenceSignalKind.NoiseHeard;
            }
        }
    }
}