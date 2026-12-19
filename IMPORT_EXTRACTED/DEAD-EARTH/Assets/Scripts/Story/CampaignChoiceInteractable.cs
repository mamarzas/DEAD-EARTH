using UnityEngine;

namespace DeadEarth.Story
{
    /// <summary>World-space choice prompt. UI listens to ChoiceRequested and resolves after explicit confirmation.</summary>
    [DisallowMultipleComponent]
    public sealed class CampaignChoiceInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string choiceId;
        [SerializeField] private string promptKey="interaction.story_choice";
        [SerializeField] private bool hideAfterResolved=true;
        public string GetPrompt() => hideAfterResolved && IsResolved() ? string.Empty : promptKey;
        public void Interact(GameObject actor) { if(CampaignDirector.Instance!=null) CampaignDirector.Instance.RequestChoice(choiceId); }
        private bool IsResolved()
        {
            AdventureSaveData d=AdventureSaveSystem.Instance!=null?AdventureSaveSystem.Instance.Current:null;
            return d!=null && d.campaignChoiceIds!=null && System.Array.IndexOf(d.campaignChoiceIds,choiceId)>=0;
        }
    }
}