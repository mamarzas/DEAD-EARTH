using UnityEngine;

namespace DeadEarth.Story
{
    /// <summary>Attach to mission props, rescue points, evidence terminals and extraction triggers.</summary>
    [DisallowMultipleComponent]
    public sealed class CampaignObjectiveInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string objectiveId;
        [SerializeField] private string promptKey="interaction.objective";
        [SerializeField] private bool hideAfterComplete=true;
        public string GetPrompt()
        {
            CampaignDirector d=CampaignDirector.Instance;
            return hideAfterComplete && d!=null && d.IsObjectiveComplete(objectiveId) ? string.Empty : promptKey;
        }
        public void Interact(GameObject actor) { if(CampaignDirector.Instance!=null) CampaignDirector.Instance.CompleteObjective(objectiveId); }
    }
}