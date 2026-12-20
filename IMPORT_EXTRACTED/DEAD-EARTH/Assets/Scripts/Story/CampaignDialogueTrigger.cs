using UnityEngine;

namespace DeadEarth.Story
{
    /// <summary>Triggers one authored dialogue beat once per campaign save.</summary>
    [DisallowMultipleComponent]
    public sealed class CampaignDialogueTrigger : MonoBehaviour
    {
        [SerializeField] private string dialogueBeatId;
        [SerializeField] private bool triggerOnStart;
        [SerializeField] private bool triggerOnEnter=true;
        [SerializeField] private string playerTag="Player";
        private void Start() { if(triggerOnStart) Fire(); }
        private void OnTriggerEnter(Collider other) { if(triggerOnEnter && other.CompareTag(playerTag)) Fire(); }
        public void Fire() { if(CampaignDirector.Instance!=null) CampaignDirector.Instance.RequestDialogueBeat(dialogueBeatId); }
    }
}