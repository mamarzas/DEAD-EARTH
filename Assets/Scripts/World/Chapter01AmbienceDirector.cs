using System.Collections;
using UnityEngine;
using DeadEarth.Settings;
using DeadEarth.Audio;

namespace DeadEarth.World
{
    /// <summary>
    /// Plays the Chapter 01 ambience beds once at authored world-time windows.
    /// The shared non-dialogue DSP applies an eased fade to a faint residual gain
    /// through the natural clip end, without cutting the final encoded second early.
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
        [SerializeField, Range(0.0001f, 0.01f)] private float minimumTailGain = 0.001f;
        // Kept only to deserialize older scene values. The previous digital-silence lead
        // is intentionally no longer used; the final residual now reaches the natural end.
        [SerializeField, HideInInspector] private float silenceBeforeClipEndSeconds = 1f;

        private AudioSource source;
        private AudioSource routedSource;
        private AudioClip routedClip;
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
            if (playback != null)
            {
                StopCoroutine(playback);
                playback = null;
            }
            if (routedSource && routedClip)
                DeadEarthAudioDirector.Instance?.StopSource(routedSource, routedClip, transform);
            routedSource = null;
            routedClip = null;

            DeadEarthAudioDirector director = DeadEarthAudioDirector.EnsureInstance();
            if (director)
            {
                routedSource = director.PlayTimedClip2D(
                    clip,
                    AudioBusId.WEATHER,
                    1f,
                    AudioSoundProfile.Environment,
                    fadeInSeconds,
                    fadeOutLeadSeconds,
                    minimumTailGain,
                    transform);
                if (routedSource)
                {
                    routedClip = clip;
                    return;
                }
            }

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
            float fadeStartAt = Mathf.Max(0f, clipDuration - fadeOutLeadSeconds);
            float fadeDuration = clipDuration - fadeStartAt;
            float actualFadeIn = Mathf.Min(fadeInSeconds, fadeStartAt);

            while (source.isPlaying)
            {
                float elapsed = (float)(AudioSettings.dspTime - startedAt);
                float fadeIn = actualFadeIn <= 0f ? 1f : Mathf.Clamp01(elapsed / actualFadeIn);
                float tail = 1f;

                if (elapsed >= fadeStartAt)
                {
                    float progress = fadeDuration <= 0f
                        ? 1f
                        : Mathf.Clamp01((elapsed - fadeStartAt) / fadeDuration);
                    tail = Mathf.Lerp(1f, minimumTailGain, Mathf.SmoothStep(0f, 1f, progress));
                }

                source.volume = CurrentAmbienceVolume() * fadeIn * tail;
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
            if (routedSource && routedClip)
                DeadEarthAudioDirector.Instance?.StopSource(routedSource, routedClip, transform);
            routedSource = null;
            routedClip = null;
        }
    }
}