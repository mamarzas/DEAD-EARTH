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

        /// <summary>Configures an in-memory trace when its authored ScriptableObject is unavailable.</summary>
        public void ConfigureRuntimeFallback(string id, string title, string transcriptKey)
        {
            traceId = string.IsNullOrWhiteSpace(id) ? "echo-runtime-fallback" : id;
            titleKey = string.IsNullOrWhiteSpace(title) ? "Echo Trace" : title;
            transcriptKey = string.IsNullOrWhiteSpace(transcriptKey) ? string.Empty : transcriptKey;
            discoverPromptKey = "interaction.echo.discover";
            replayPromptKey = "interaction.echo.replay";
            audioFragment = null;
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(traceId))
                traceId = name.Trim().ToLowerInvariant().Replace(" ", "-");
        }
    }
}