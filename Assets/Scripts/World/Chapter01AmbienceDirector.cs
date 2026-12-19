using System.Collections;
using UnityEngine;
using DeadEarth.Settings;

namespace DeadEarth.World
{
    /// <summary>
    /// Plays the Chapter 01 ambience beds once at authored world-time windows.
    /// Each bed is faded to silence one second before its encoded end, preventing
    /// the source file's final sample from ever becoming an audible hard cut.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class Chapter01AmbienceDirector : MonoBehaviour
    {
        [Header("World clock")]
        [SerializeField] private DayNightCycle dayNightCycle;
        [SerializeField, Range(0f, 1f)] private float morningStart = 0.28f;
        [SerializeField, Range(0f, 1f)] private float morningEnd = 0.48f;
        [SerializeField, Range(0f, 1f)] private float laterStart = 0.62f;
        [SerializeField, Range(0f, 1f)] private float laterEnd = 0.82f;

        [Header("Ambience beds")]
        [SerializeField] private AudioClip morningCoast;
        [SerializeField] private AudioClip laterCoast;
        [SerializeField, Min(0f)] private float fadeInSeconds = 2f;
        [SerializeField, Min(0.1f)] private float fadeOutLeadSeconds = 7f;
        [SerializeField, Min(0f)] private float silenceBeforeClipEndSeconds = 1f;

        private AudioSource source;
        private Coroutine playback;
        private bool morningPlayed;
        private bool laterPlayed;
        private float previousTimeOfDay;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            if (!dayNightCycle)
                dayNightCycle = FindObjectOfType<DayNightCycle>();
        }

        private void Start()
        {
            if (!dayNightCycle)
            {
                Debug.LogWarning("Chapter01AmbienceDirector requires a DayNightCycle.", this);
                enabled = false;
                return;
            }

            previousTimeOfDay = dayNightCycle.TimeOfDay;
            EvaluateSchedule(previousTimeOfDay);
        }

        private void Update()
        {
            if (!dayNightCycle) return;

            float time = dayNightCycle.TimeOfDay;
            if (time < previousTimeOfDay)
            {
                morningPlayed = false;
                laterPlayed = false;
            }

            EvaluateSchedule(time);
            previousTimeOfDay = time;
        }

        private void EvaluateSchedule(float time)
        {
            if (!morningPlayed && IsInWindow(time, morningStart, morningEnd))
            {
                morningPlayed = true;
                PlayBed(morningCoast);
            }

            if (!laterPlayed && IsInWindow(time, laterStart, laterEnd))
            {
                laterPlayed = true;
                PlayBed(laterCoast);
            }
        }

        private static bool IsInWindow(float time, float start, float end)
        {
            return start <= end ? time >= start && time < end : time >= start || time < end;
        }

        private void PlayBed(AudioClip clip)
        {
            if (!clip) return;
            if (playback != null) StopCoroutine(playback);
            playback = StartCoroutine(PlayWithTailFade(clip));
        }

        private IEnumerator PlayWithTailFade(AudioClip clip)
        {
            source.Stop();
            source.clip = clip;
            source.volume = 0f;
            source.Play();

            // Use the audio DSP clock rather than frame delta so the envelope tracks
            // actual playback time and does not drift with frame rate or timeScale.
            double startedAt = AudioSettings.dspTime;
            float clipDuration = clip.length;
            float silenceLead = Mathf.Clamp(silenceBeforeClipEndSeconds, 0f, clipDuration);
            float fadeStartAt = Mathf.Max(0f, clipDuration - fadeOutLeadSeconds);
            float fadeEndAt = Mathf.Max(fadeStartAt, clipDuration - silenceLead);
            float fadeDuration = fadeEndAt - fadeStartAt;
            float actualFadeIn = Mathf.Min(fadeInSeconds, fadeStartAt);

            // Schedule a hard stop only after the fade has reached digital silence.
            source.SetScheduledEndTime(startedAt + fadeEndAt);

            while (source.isPlaying)
            {
                float elapsed = (float)(AudioSettings.dspTime - startedAt);
                float fadeIn = actualFadeIn <= 0f ? 1f : Mathf.Clamp01(elapsed / actualFadeIn);
                float tail = 1f;

                if (elapsed >= fadeStartAt)
                    tail = fadeDuration <= 0f ? 0f : 1f - Mathf.Clamp01((elapsed - fadeStartAt) / fadeDuration);

                source.volume = CurrentAmbienceVolume() * fadeIn * tail;

                if (elapsed >= fadeEndAt)
                    break;

                yield return null;
            }

            source.volume = 0f;
            source.Stop();
            playback = null;
        }

        private static float CurrentAmbienceVolume()
        {
            GameSettingsService settings = GameSettingsService.Instance;
            return settings ? Mathf.Clamp01(settings.Current.ambienceVolume) : 0.8f;
        }

        private void OnDisable()
        {
            if (playback != null)
            {
                StopCoroutine(playback);
                playback = null;
            }
            if (source)
            {
                source.Stop();
                source.volume = 0f;
            }
        }
    }
}