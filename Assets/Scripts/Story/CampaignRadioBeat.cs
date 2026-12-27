using UnityEngine;

namespace DeadEarth.Story
{
    /// <summary>One-shot radio line trigger. Subscribe to CampaignDirector.RadioRequested for subtitle/audio presentation.</summary>
    [DisallowMultipleComponent]
    public sealed class CampaignRadioBeat : MonoBehaviour
    {
        [SerializeField] private string radioId;
        [SerializeField] private bool triggerOnStart;
        [SerializeField] private bool triggerOnEnter=true;
        [SerializeField] private string playerTag="Player";
        [SerializeField] private string persistentBeatId;
        private bool fired;
        private void Start() { if(triggerOnStart) Fire(); }
        private void OnTriggerEnter(Collider other) { if(triggerOnEnter && other.CompareTag(playerTag)) Fire(); }
        public void Fire()
        {
            if(fired || CampaignDirector.Instance==null) return;
            AdventureSaveData d=AdventureSaveSystem.Instance!=null?AdventureSaveSystem.Instance.Current:null;
            if(!string.IsNullOrEmpty(persistentBeatId) && d!=null)
            {
                if(d.campaignRadioBeatIds!=null && System.Array.IndexOf(d.campaignRadioBeatIds,persistentBeatId)>=0) { fired=true; return; }
                string[] old=d.campaignRadioBeatIds??System.Array.Empty<string>();
                string[] next=new string[old.Length+1]; System.Array.Copy(old,next,old.Length); next[next.Length-1]=persistentBeatId;
                d.campaignRadioBeatIds=next; AdventureSaveSystem.SaveCurrentImmediate();
            }
            fired=true; if(CampaignDirector.Instance!=null) CampaignDirector.Instance.RequestRadio(radioId);
        }
    }
}