using UnityEngine;

namespace DeadEarth.Story
{
    [CreateAssetMenu(menuName = "Dead Earth/Story/Echo Trace", fileName = "EchoTrace_")]
    public sealed class EchoTraceDefinition : ScriptableObject
    {
        [SerializeField] private string traceId;
        [SerializeField] private string titleKey;
        [SerializeField, TextArea(2, 8)] private string transcriptKey;
        [SerializeField] private string discoverPromptKey = "interaction.echo.discover";
        [SerializeField] private string replayPromptKey = "interaction.echo.replay";
        [SerializeField] private AudioClip audioFragment;

        public string TraceId => traceId;
        public string TitleKey => titleKey;
        public string TranscriptKey => transcriptKey;
        public string DiscoverPromptKey => discoverPromptKey;
        public string ReplayPromptKey => replayPromptKey;
        public AudioClip AudioFragment => audioFragment;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(traceId))
                traceId = name.Trim().ToLowerInvariant().Replace(" ", "-");
        }
    }
}