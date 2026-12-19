using System.Collections;
using UnityEngine;
using DeadEarth.Settings;

namespace DeadEarth.World
{
    /// <summary>
    /// Plays the Chapter 01 ambience beds once at authored world-time windows.
    /// Each bed is non-looping and receives a real-time tail fade so the encoded
    /// end of a source file is never heard as a hard cut.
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
        [SerializeField, Min(0.1f)] private float fadeOutSeconds = 7f;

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
                // A new in-game day began.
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

            float fadeOutDuration = Mathf.Min(fadeOutSeconds, clip.length * 0.5f);
            float fadeInDuration = Mathf.Min(fadeInSeconds, clip.length - fadeOutDuration);
            float elapsed = 0f;

            while (elapsed < fadeInDuration && source.isPlaying)
            {
                elapsed += Time.deltaTime;
                source.volume = CurrentAmbienceVolume() *
                    (fadeInDuration <= 0f ? 1f : Mathf.Clamp01(elapsed / fadeInDuration));
                yield return null;
            }

            float holdDuration = Mathf.Max(0f, clip.length - fadeInDuration - fadeOutDuration);
            elapsed = 0f;
            while (elapsed < holdDuration && source.isPlaying)
            {
                elapsed += Time.deltaTime;
                source.volume = CurrentAmbienceVolume();
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < fadeOutDuration && source.isPlaying)
            {
                elapsed += Time.deltaTime;
                float fade = fadeOutDuration <= 0f ? 0f : 1f - Mathf.Clamp01(elapsed / fadeOutDuration);
                source.volume = CurrentAmbienceVolume() * fade;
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
