using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DeadEarth.Characters;

namespace DeadEarth.Audio
{
    public enum AudioBusId
    {
        MASTER, DIALOGUE, RADIO, PLAYER_BODY, PLAYER_FOLEY, FOOTSTEPS, WATER, WEATHER,
        NATURE, ENEMY, WEAPONS, IMPACTS, INTERACTION, MACHINERY, ECHO_TRACE, MUSIC, UI
    }

    /// <summary>Defines how distance and the final audible tail should shape a sound.</summary>
    public enum AudioSoundProfile
    {
        Automatic, Generic, Footstep, Weapon, Impact, Interaction, Machinery,
        Environment, Music, Dialogue
    }

    [Serializable]
    public sealed class AudioManifestItem
    {
        public string id;
        public string resourcesPath;
        // Optional one-hop fallback used only while a production asset is not installed.
        public string fallbackId;
        public string bus;
        public bool loop;
        public float minDistance = 1f;
        public float maxDistance = 40f;
        public bool spatialWorld;
        public float startDelaySeconds = 0.85f;
        public float transitionSeconds = 9f;
    }

    [Serializable]
    public sealed class AudioManifestBook
    {
        public int version = 1;
        public int sampleRate = 48000;
        public AudioManifestItem[] entries = Array.Empty<AudioManifestItem>();
    }

    /// <summary>
    /// Persistent, character-agnostic audio runtime. World sounds are emitted from their
    /// actual source positions, attenuated relative to the AudioListener, filtered by
    /// shared acoustic geometry, and routed through semantic sound profiles.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DeadEarthAudioDirector : MonoBehaviour
    {
        public static DeadEarthAudioDirector Instance { get; private set; }

        private const float OpenCutoffHz = 20000f;
        private const float MinimumAudibleGain = 0.0012f;
        private const float FinalDistanceTailStart = 0.94f;

        [SerializeField] private string manifestPath = "Audio/DEAD-EARTH_AUDIO/audio_manifest";
        [SerializeField] private LayerMask occlusionMask = Physics.DefaultRaycastLayers;
        [SerializeField, Min(0.05f)] private float acousticRefreshInterval = 0.14f;
        [SerializeField, Range(0.01f, 0.3f)] private float acousticSmoothing = 0.22f;

        private struct SpatialVoiceState
        {
            public AudioSource Source;
            public AudioLowPassFilter Filter;
            public float BaseVolume;
            public float MinDistance;
            public float MaxDistance;
            public float NextAcousticCheck;
            public float OcclusionGain;
            public float OcclusionCutoffHz;
            public AudioBusId Bus;
            public AudioSoundProfile Profile;
            public Transform SourceRoot;
            public Vector3 SourceLocalPosition;
            public bool FollowSource;
            public bool Is2D;
            public bool TimedEnvelope;
            public bool IsDspScheduled;
            public double ScheduledDspTime;
            public double DspStartedAt;
            public float FadeInSeconds;
            public float FadeOutLeadSeconds;
            public float MinimumEndGain;
        }

        private static readonly AnimationCurve FlatRolloff =
            AnimationCurve.Linear(0f, 1f, 1f, 1f);

        private readonly float[] busGains = new float[17];
        private readonly Dictionary<string, AudioClip> clips =
            new Dictionary<string, AudioClip>(StringComparer.Ordinal);
        private readonly Dictionary<string, AudioManifestItem> entries =
            new Dictionary<string, AudioManifestItem>(StringComparer.Ordinal);
        private readonly HashSet<string> missingVoiceWarnings =
            new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> missingClipWarnings =
            new HashSet<string>(StringComparer.Ordinal);
        // Legacy caption-only IDs remain supported; the active Comms catalog adds
        // new caption-only lines through RegisterCaptionOnlyVoiceId at runtime.
        private static readonly HashSet<string> CaptionOnlyVoiceIds =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "dlg.ajax.memory.01",
                "dlg.cypher.doubt.01",
                "dlg.shadow.warning.01"
            };

        public static void RegisterCaptionOnlyVoiceId(string commsId)
        {
            if (!string.IsNullOrWhiteSpace(commsId))
                CaptionOnlyVoiceIds.Add(commsId);
        }

        private AudioSource radio2D, dialogue2D;
        private AudioSource[] worldPool, footstepPool, twoDPool;
        private SpatialVoiceState[] worldStates, footstepStates, twoDStates;
        private float[] worldAge, footAge, twoDAge;
        private int worldCursor, footCursor, twoDCursor;
        private AudioListener listener;
        private Transform listenerOcclusionRoot;
        private float nextListenerRootRefresh;

        private AudioSource activeMusic, secondaryMusic;
        private AudioSource activeAmbience, secondaryAmbience;
        private AudioBusId activeAmbienceBus = AudioBusId.WEATHER;
        private Coroutine musicFade, ambienceFade;
        private string activeMusicRequestKey;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            EnsureInstance();
        }

        public static DeadEarthAudioDirector EnsureInstance()
        {
            if (Instance) return Instance;
            var go = new GameObject("DEAD-EARTH_AudioDirector");
            DontDestroyOnLoad(go);
            return go.AddComponent<DeadEarthAudioDirector>();
        }

        private void Awake()
        {
            if (Instance && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            for (int i = 0; i < busGains.Length; i++)
                busGains[i] = 1f;

            Transform root = new GameObject("AudioSources").transform;
            root.SetParent(transform, false);

            radio2D = CreateSource("Radio_2D", root, false);
            AddRadioFilters(radio2D);
            dialogue2D = CreateSource("Dialogue_UI_2D", root, false);

            worldPool = CreatePool("World3D", 32, root, out worldAge);
            footstepPool = CreatePool("Footsteps3D", 16, root, out footAge);
            twoDPool = CreatePool("UI2D", 12, root, out twoDAge);
            worldStates = CreateStates(worldPool);
            footstepStates = CreateStates(footstepPool);
            twoDStates = CreateStates(twoDPool);
            foreach (AudioSource source in twoDPool)
                if (source && !source.GetComponent<AudioLowPassFilter>())
                    source.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = OpenCutoffHz;
            for (int i = 0; i < twoDStates.Length; i++)
                twoDStates[i].Filter = twoDPool[i] ? twoDPool[i].GetComponent<AudioLowPassFilter>() : null;

            LoadManifest();
            SyncSettings();
            RefreshListener();
        }

        private void OnEnable()
        {
            if (DeadEarth.Settings.GameSettingsService.Instance)
                DeadEarth.Settings.GameSettingsService.Instance.Changed += OnSettingsChanged;
        }

        private void OnDisable()
        {
            if (DeadEarth.Settings.GameSettingsService.Instance)
                DeadEarth.Settings.GameSettingsService.Instance.Changed -= OnSettingsChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnSettingsChanged(DeadEarth.Settings.GameSettingsData _) => SyncSettings();

        public void SyncSettings()
        {
            var cfg = DeadEarth.Settings.GameSettings.Current;
            SetBusVolume(AudioBusId.DIALOGUE, cfg.dialogueVolume);
            SetBusVolume(AudioBusId.RADIO, cfg.dialogueVolume);
            SetBusVolume(AudioBusId.PLAYER_BODY, cfg.sfxVolume * 0.42f);
            SetBusVolume(AudioBusId.PLAYER_FOLEY, cfg.sfxVolume);
            SetBusVolume(AudioBusId.FOOTSTEPS, cfg.sfxVolume);
            SetBusVolume(AudioBusId.WEAPONS, cfg.sfxVolume);
            SetBusVolume(AudioBusId.IMPACTS, cfg.sfxVolume);
            SetBusVolume(AudioBusId.INTERACTION, cfg.sfxVolume);
            SetBusVolume(AudioBusId.MACHINERY, cfg.sfxVolume);
            SetBusVolume(AudioBusId.WATER, cfg.ambienceVolume);
            SetBusVolume(AudioBusId.WEATHER, cfg.ambienceVolume);
            SetBusVolume(AudioBusId.NATURE, cfg.ambienceVolume);
            SetBusVolume(AudioBusId.ENEMY, cfg.sfxVolume);
            SetBusVolume(AudioBusId.ECHO_TRACE, cfg.sfxVolume);
            SetBusVolume(AudioBusId.UI, cfg.sfxVolume);
            SetBusVolume(AudioBusId.MUSIC, cfg.musicVolume);
            AudioListener.volume = Mathf.Clamp01(cfg.masterVolume);
        }

        private static AudioSource CreateSource(string name, Transform parent, bool spatial)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = spatial ? 1f : 0f;
            src.reverbZoneMix = spatial ? 1f : 0f;
            src.dopplerLevel = 0f;
            src.spread = 0f;
            src.panStereo = 0f;

            if (spatial)
            {
                src.rolloffMode = AudioRolloffMode.Custom;
                src.SetCustomCurve(AudioSourceCurveType.CustomRolloff, FlatRolloff);
                // Unity's spatializer plugin (when enabled by the project) adds HRTF cues.
                // Built-in 3D panning remains active when no spatializer plugin is installed.
                src.spatialize = !string.IsNullOrEmpty(AudioSettings.GetSpatializerPluginName());
                src.minDistance = 1f;
                src.maxDistance = 40f;
                var lowPass = go.AddComponent<AudioLowPassFilter>();
                lowPass.cutoffFrequency = OpenCutoffHz;
            }
            return src;
        }

        private static AudioSource[] CreatePool(string prefix, int count, Transform parent, out float[] ages)
        {
            var pool = new AudioSource[count];
            ages = new float[count];
            for (int i = 0; i < count; i++)
                pool[i] = CreateSource(prefix + "_" + i, parent, true);
            return pool;
        }

        private static SpatialVoiceState[] CreateStates(AudioSource[] sources)
        {
            var states = new SpatialVoiceState[sources.Length];
            for (int i = 0; i < sources.Length; i++)
            {
                states[i].Source = sources[i];
                states[i].Filter = sources[i] ? sources[i].GetComponent<AudioLowPassFilter>() : null;
                states[i].OcclusionGain = 1f;
                states[i].OcclusionCutoffHz = OpenCutoffHz;
            }
            return states;
        }

        private static void AddRadioFilters(AudioSource source)
        {
            var high = source.gameObject.AddComponent<AudioHighPassFilter>();
            high.cutoffFrequency = 320f;
            var low = source.gameObject.AddComponent<AudioLowPassFilter>();
            low.cutoffFrequency = 3300f;
        }

        private void LoadManifest()
        {
            entries.Clear();
            TextAsset json = Resources.Load<TextAsset>(manifestPath);
            if (!json)
            {
                Debug.LogWarning("DEAD-EARTH AudioForge manifest is missing: " + manifestPath, this);
                return;
            }

            AudioManifestBook book = JsonUtility.FromJson<AudioManifestBook>(json.text);
            if (book == null || book.entries == null) return;

            foreach (var entry in book.entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.id) ||
                    string.IsNullOrEmpty(entry.resourcesPath))
                    continue;
                entries[entry.id] = entry;
            }
        }

        public void SetBusVolume(AudioBusId bus, float value)
        {
            int index = (int)bus;
            if (index < 0 || index >= busGains.Length) return;
            busGains[index] = Mathf.Clamp01(value);

            if (bus == AudioBusId.MUSIC && activeMusic && musicFade == null)
                activeMusic.volume = busGains[index];
            if (bus == activeAmbienceBus && activeAmbience && ambienceFade == null)
                activeAmbience.volume = busGains[index];
        }

        private float Gain(AudioBusId bus) =>
            busGains[Mathf.Clamp((int)bus, 0, busGains.Length - 1)];

        public float GetBusVolume(AudioBusId bus) => Gain(bus);

        public AudioClip LoadClip(string folder, string fileBaseName)
        {
            string key = (folder + "/" + fileBaseName).Trim('/');
            if (clips.TryGetValue(key, out var cached) && cached) return cached;
            AudioClip clip = Resources.Load<AudioClip>("Audio/DEAD-EARTH_AUDIO/" + key);
            if (clip) clips[key] = clip;
            return clip;
        }

        public AudioClip LoadManifestClip(string id) => LoadById(id);

        private AudioClip LoadById(string id)
        {
            if (!entries.TryGetValue(id, out AudioManifestItem item)) return null;
            if (clips.TryGetValue(item.resourcesPath, out AudioClip cached) && cached)
                return cached;

            AudioClip clip = Resources.Load<AudioClip>("Audio/" + item.resourcesPath);
            if (!clip && !string.IsNullOrWhiteSpace(item.fallbackId) &&
                entries.TryGetValue(item.fallbackId, out AudioManifestItem fallback))
            {
                if (!clips.TryGetValue(fallback.resourcesPath, out clip) || !clip)
                {
                    clip = Resources.Load<AudioClip>("Audio/" + fallback.resourcesPath);
                    if (clip) clips[fallback.resourcesPath] = clip;
                }

                if (clip && missingClipWarnings.Add(id))
                {
                    Debug.LogWarning(
                        "[DEAD-EARTH Audio] Production resource '" + item.resourcesPath +
                        "' for '" + id + "' is not installed. Using explicit temporary fallback '" +
                        item.fallbackId + "'. Install and validate the Chapter 01 audio pack before audio sign-off.",
                        this);
                }
            }

            if (!clip && missingClipWarnings.Add(id))
            {
                Debug.LogWarning(
                    "[DEAD-EARTH Audio] Resource '" + item.resourcesPath +
                    "' for '" + id + "' is missing and no valid fallback could be loaded.",
                    this);
            }

            // Cache the resolved fallback under the requested key as well. This prevents
            // repeated Resources.Load calls when a one-shot event is queried more than once.
            if (clip) clips[item.resourcesPath] = clip;
            return clip;
        }

        private static AudioSoundProfile ResolveProfile(AudioBusId bus, AudioSoundProfile requested)
        {
            if (requested != AudioSoundProfile.Automatic) return requested;
            switch (bus)
            {
                case AudioBusId.DIALOGUE:
                case AudioBusId.RADIO:
                    return AudioSoundProfile.Dialogue;
                case AudioBusId.FOOTSTEPS:
                case AudioBusId.PLAYER_FOLEY:
                    return AudioSoundProfile.Footstep;
                case AudioBusId.WEAPONS:
                    return AudioSoundProfile.Weapon;
                case AudioBusId.IMPACTS:
                    return AudioSoundProfile.Impact;
                case AudioBusId.INTERACTION:
                case AudioBusId.ECHO_TRACE:
                    return AudioSoundProfile.Interaction;
                case AudioBusId.MACHINERY:
                    return AudioSoundProfile.Machinery;
                case AudioBusId.WEATHER:
                case AudioBusId.WATER:
                case AudioBusId.NATURE:
                    return AudioSoundProfile.Environment;
                case AudioBusId.MUSIC:
                    return AudioSoundProfile.Music;
                default:
                    return AudioSoundProfile.Generic;
            }
        }

        private static void ProfileSettings(
            AudioSoundProfile profile,
            out float distanceExponent,
            out float filterStart,
            out float filterExponent,
            out float farCutoffHz,
            out float tailSeconds)
        {
            switch (profile)
            {
                case AudioSoundProfile.Weapon:
                    distanceExponent = 2.15f;
                    filterStart = 0.10f;
                    filterExponent = 1.8f;
                    farCutoffHz = 1150f;
                    tailSeconds = 0.12f;
                    break;
                case AudioSoundProfile.Impact:
                    distanceExponent = 1.9f;
                    filterStart = 0.16f;
                    filterExponent = 1.75f;
                    farCutoffHz = 950f;
                    tailSeconds = 0.10f;
                    break;
                case AudioSoundProfile.Footstep:
                    distanceExponent = 1.55f;
                    filterStart = 0.30f;
                    filterExponent = 1.35f;
                    farCutoffHz = 1650f;
                    tailSeconds = 0.065f;
                    break;
                case AudioSoundProfile.Interaction:
                    distanceExponent = 1.3f;
                    filterStart = 0.26f;
                    filterExponent = 1.25f;
                    farCutoffHz = 1450f;
                    tailSeconds = 0.10f;
                    break;
                case AudioSoundProfile.Machinery:
                    distanceExponent = 1.08f;
                    filterStart = 0.44f;
                    filterExponent = 1.15f;
                    farCutoffHz = 720f;
                    tailSeconds = 0.22f;
                    break;
                case AudioSoundProfile.Environment:
                    distanceExponent = 0.98f;
                    filterStart = 0.52f;
                    filterExponent = 1.0f;
                    farCutoffHz = 900f;
                    tailSeconds = 0.26f;
                    break;
                case AudioSoundProfile.Music:
                    distanceExponent = 0.82f;
                    filterStart = 0.70f;
                    filterExponent = 0.9f;
                    farCutoffHz = 3600f;
                    tailSeconds = 0.75f;
                    break;
                default:
                    distanceExponent = 1.3f;
                    filterStart = 0.34f;
                    filterExponent = 1.2f;
                    farCutoffHz = 1250f;
                    tailSeconds = 0.14f;
                    break;
            }
        }

        private static float DistanceGain(float normalizedDistance, float exponent)
        {
            float t = Mathf.Clamp01(normalizedDistance);
            float core = Mathf.Clamp01(t / FinalDistanceTailStart);
            float gain = Mathf.Lerp(1f, MinimumAudibleGain, Mathf.Pow(core, exponent));
            if (t <= FinalDistanceTailStart) return gain;

            float finalTail = Mathf.InverseLerp(FinalDistanceTailStart, 1f, t);
            return MinimumAudibleGain * (1f - Mathf.SmoothStep(0f, 1f, finalTail));
        }

        private static float DistanceCutoff(
            float normalizedDistance,
            float filterStart,
            float exponent,
            float farCutoffHz)
        {
            float t = Mathf.InverseLerp(filterStart, 0.985f, Mathf.Clamp01(normalizedDistance));
            float shaped = Mathf.Pow(Mathf.SmoothStep(0f, 1f, t), exponent);
            return Mathf.Lerp(OpenCutoffHz, farCutoffHz, shaped);
        }

        private static float TailCutoffForProfile(AudioSoundProfile profile)
        {
            switch (profile)
            {
                case AudioSoundProfile.Weapon: return 520f;
                case AudioSoundProfile.Impact: return 680f;
                case AudioSoundProfile.Footstep: return 1400f;
                case AudioSoundProfile.Interaction: return 1800f;
                case AudioSoundProfile.Machinery: return 2400f;
                case AudioSoundProfile.Environment: return 3200f;
                case AudioSoundProfile.Music: return 5200f;
                default: return 1050f;
            }
        }

        private static float ClipTailGain(AudioSource source, AudioSoundProfile profile, float tailSeconds,
            out float tailCutoffHz)
        {
            tailCutoffHz = OpenCutoffHz;
            if (!source || !source.clip || source.loop || tailSeconds <= 0f)
                return 1f;

            float pitch = Mathf.Max(0.1f, Mathf.Abs(source.pitch));
            float remaining = (source.clip.length - source.time) / pitch;
            if (remaining >= tailSeconds) return 1f;

            float t = 1f - Mathf.Clamp01(remaining / tailSeconds);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            // A tiny last trace remains throughout the designed tail; the voice then
            // reaches a true zero only at its natural end, without a hard audible edge.
            tailCutoffHz = Mathf.Lerp(OpenCutoffHz, TailCutoffForProfile(profile), eased);
            return Mathf.Lerp(1f, 0.001f, eased);
        }

        private bool IsDspReserved(AudioSource source)
        {
            if (!source) return false;
            return IsDspReserved(worldStates, source) ||
                   IsDspReserved(footstepStates, source) ||
                   IsDspReserved(twoDStates, source);
        }

        private static bool IsDspReserved(SpatialVoiceState[] states, AudioSource source)
        {
            if (states == null) return false;
            double now = AudioSettings.dspTime;
            for (int i = 0; i < states.Length; i++)
            {
                SpatialVoiceState state = states[i];
                if (state.Source == source && state.IsDspScheduled &&
                    now <= state.ScheduledDspTime + 0.25d) return true;
            }
            return false;
        }

        private int BorrowIndex(AudioSource[] pool, float[] ages, ref int cursor, Vector3 position)
        {
            int chosen = -1;
            for (int i = 0; i < pool.Length; i++)
            {
                int index = (cursor + i) % pool.Length;
                if (!pool[index].isPlaying && !IsDspReserved(pool[index]))
                {
                    chosen = index;
                    break;
                }
            }
            if (chosen < 0)
            {
                for (int i = 0; i < ages.Length; i++)
                {
                    int index = (cursor + i) % ages.Length;
                    if (IsDspReserved(pool[index])) continue;
                    if (chosen < 0 || ages[index] < ages[chosen]) chosen = index;
                }
            }
            if (chosen < 0) return -1;
            cursor = (chosen + 1) % pool.Length;
            ages[chosen] = Time.unscaledTime;
            AudioSource source = pool[chosen];
            source.Stop();
            source.transform.position = position;
            source.loop = false;
            return chosen;
        }

        private static void ConfigureSpatialSource(
            AudioSource source,
            float minDistance,
            float maxDistance,
            AudioSoundProfile profile)
        {
            source.spatialBlend = 1f;
            source.panStereo = 0f;
            source.spread = profile == AudioSoundProfile.Environment || profile == AudioSoundProfile.Music ? 45f : 0f;
            source.minDistance = Mathf.Max(0.2f, minDistance);
            source.maxDistance = Mathf.Max(source.minDistance + 0.5f, maxDistance);
            if (profile == AudioSoundProfile.Dialogue)
            {
                // Dialogue remains naturally positional but is deliberately exempt from
                // the non-dialogue spectral distance fade and occlusion DSP.
                source.rolloffMode = AudioRolloffMode.Logarithmic;
            }
            else
            {
                source.rolloffMode = AudioRolloffMode.Custom;
                source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, FlatRolloff);
            }
        }

        private AudioSource PlayOnWorldPool(
            AudioClip clip,
            Vector3 position,
            AudioBusId bus,
            float volume,
            float minDistance,
            float maxDistance,
            AudioSoundProfile profile,
            Transform sourceRoot,
            float pitch,
            bool loop,
            double scheduledDspTime = double.NaN)
        {
            if (!clip || worldPool == null || worldPool.Length == 0) return null;
            int index = BorrowIndex(worldPool, worldAge, ref worldCursor, position);
            if (index < 0)
            {
                NaisAudioTelemetry.RecordPoolRejected();
                return null;
            }
            AudioSource source = worldPool[index];
            SpatialVoiceState state = worldStates[index];

            ConfigureSpatialSource(source, minDistance, maxDistance, profile);
            source.clip = clip;
            source.loop = loop;
            source.pitch = Mathf.Clamp(pitch, 0.1f, 3f);
            source.volume = Mathf.Clamp01(volume) * Gain(bus);
            bool scheduleOnDsp = !double.IsNaN(scheduledDspTime) &&
                                 !double.IsInfinity(scheduledDspTime) &&
                                 scheduledDspTime > AudioSettings.dspTime;
            if (scheduleOnDsp)
            {
                source.PlayScheduled(scheduledDspTime);
                NaisAudioTelemetry.RecordDspScheduled();
            }
            else source.Play();

            state.Source = source;
            state.Filter = source.GetComponent<AudioLowPassFilter>();
            state.BaseVolume = Mathf.Clamp01(volume);
            state.MinDistance = Mathf.Max(0.2f, minDistance);
            state.MaxDistance = Mathf.Max(state.MinDistance + 0.5f, maxDistance);
            state.NextAcousticCheck = 0f;
            state.OcclusionGain = 1f;
            state.OcclusionCutoffHz = OpenCutoffHz;
            state.Bus = bus;
            state.Profile = profile;
            state.SourceRoot = sourceRoot;
            state.FollowSource = loop && sourceRoot;
            state.SourceLocalPosition = sourceRoot
                ? sourceRoot.InverseTransformPoint(position)
                : Vector3.zero;
            state.Is2D = false;
            state.TimedEnvelope = false;
            state.IsDspScheduled = scheduleOnDsp;
            state.ScheduledDspTime = scheduleOnDsp ? scheduledDspTime : 0d;
            worldStates[index] = state;
            return source;
        }

        public AudioSource PlayScheduledClip3D(
            AudioClip clip,
            double targetDspTime,
            Vector3 position,
            AudioBusId bus,
            float volume = 1f,
            float minDistance = 1f,
            float maxDistance = 40f,
            AudioSoundProfile profile = AudioSoundProfile.Automatic,
            Transform sourceRoot = null,
            float pitch = 1f)
        {
            if (!clip || double.IsNaN(targetDspTime) || double.IsInfinity(targetDspTime) ||
                targetDspTime <= AudioSettings.dspTime) return null;
            profile = ResolveProfile(bus, profile);
            return PlayOnWorldPool(clip, position, bus, volume, minDistance, maxDistance,
                profile, sourceRoot, pitch, false, targetDspTime);
        }

        public AudioSource PlayClip3D(
            AudioClip clip,
            Vector3 position,
            AudioBusId bus,
            float volume = 1f,
            float minDistance = 1f,
            float maxDistance = 40f,
            AudioSoundProfile profile = AudioSoundProfile.Automatic,
            Transform sourceRoot = null,
            float pitch = 1f,
            bool loop = false)
        {
            profile = ResolveProfile(bus, profile);
            return PlayOnWorldPool(
                clip, position, bus, volume, minDistance, maxDistance,
                profile, sourceRoot, pitch, loop);
        }

        public bool PlayManifest2D(string id, AudioBusId bus = AudioBusId.UI, float volume = 1f)
        {
            AudioClip clip = LoadById(id);
            if (!clip) return false;
            AudioSoundProfile profile = ResolveProfile(bus, AudioSoundProfile.Automatic);
            if (profile == AudioSoundProfile.Dialogue)
            {
                if (!dialogue2D) return false;
                dialogue2D.PlayOneShot(clip, Gain(bus) * Mathf.Clamp01(volume));
                return true;
            }
            return PlayClip2D(clip, bus, volume, profile) != null;
        }

        public AudioSource PlayClip2D(
            AudioClip clip,
            AudioBusId bus,
            float volume = 1f,
            AudioSoundProfile profile = AudioSoundProfile.Automatic)
        {
            if (!clip || twoDPool == null || twoDPool.Length == 0) return null;
            profile = ResolveProfile(bus, profile);
            if (profile == AudioSoundProfile.Dialogue)
            {
                if (!dialogue2D) return null;
                dialogue2D.PlayOneShot(clip, Gain(bus) * Mathf.Clamp01(volume));
                return dialogue2D;
            }

            int index = BorrowIndex(twoDPool, twoDAge, ref twoDCursor, Vector3.zero);
            if (index < 0)
            {
                NaisAudioTelemetry.RecordPoolRejected();
                return null;
            }
            AudioSource source = twoDPool[index];
            source.spatialBlend = 0f;
            source.panStereo = 0f;
            source.loop = false;
            source.clip = clip;
            source.pitch = 1f;
            source.volume = Mathf.Clamp01(volume) * Gain(bus);
            source.Play();

            SpatialVoiceState state = twoDStates[index];
            state.Source = source;
            state.Filter = source.GetComponent<AudioLowPassFilter>();
            state.BaseVolume = Mathf.Clamp01(volume);
            state.MinDistance = 0f;
            state.MaxDistance = 0f;
            state.NextAcousticCheck = 0f;
            state.OcclusionGain = 1f;
            state.OcclusionCutoffHz = OpenCutoffHz;
            state.Bus = bus;
            state.Profile = profile;
            state.SourceRoot = null;
            state.SourceLocalPosition = Vector3.zero;
            state.FollowSource = false;
            state.Is2D = true;
            state.TimedEnvelope = false;
            state.DspStartedAt = 0d;
            state.FadeInSeconds = 0f;
            state.FadeOutLeadSeconds = 0f;
            state.MinimumEndGain = 0.001f;
            twoDStates[index] = state;
            return source;
        }

        public AudioSource PlayTimedClip2D(
            AudioClip clip,
            AudioBusId bus,
            float volume = 1f,
            AudioSoundProfile profile = AudioSoundProfile.Environment,
            float fadeInSeconds = 2f,
            float fadeOutLeadSeconds = 7f,
            float minimumEndGain = 0.001f,
            Transform sourceRoot = null)
        {
            AudioSource source = PlayClip2D(clip, bus, volume, profile);
            if (!source) return null;

            for (int i = 0; i < twoDPool.Length; i++)
            {
                if (twoDPool[i] != source) continue;
                SpatialVoiceState state = twoDStates[i];
                state.TimedEnvelope = true;
                state.DspStartedAt = AudioSettings.dspTime;
                state.FadeInSeconds = Mathf.Max(0f, fadeInSeconds);
                state.FadeOutLeadSeconds = Mathf.Max(0f, fadeOutLeadSeconds);
                state.MinimumEndGain = Mathf.Clamp(minimumEndGain, 0.0001f, 0.01f);
                state.SourceRoot = sourceRoot;
                twoDStates[i] = state;
                source.volume = 0f;
                return source;
            }
            return source;
        }

        /// <summary>
        /// Stops a pooled voice only if it still represents the caller's original clip
        /// and owner. Prevents stale AudioSource references from cutting off another
        /// actor's sound after the pool recycles that source.
        /// </summary>
        public bool StopSource(AudioSource source, AudioClip expectedClip, Transform expectedOwner)
        {
            if (!source || !expectedClip || source.clip != expectedClip ||
                (!source.isPlaying && !IsDspReserved(source))) return false;

            if (StopSourceInPool(worldStates, source, expectedOwner)) return true;
            if (StopSourceInPool(footstepStates, source, expectedOwner)) return true;
            if (StopSourceInPool(twoDStates, source, expectedOwner)) return true;
            return false;
        }

        private static bool StopSourceInPool(
            SpatialVoiceState[] states,
            AudioSource source,
            Transform expectedOwner)
        {
            if (states == null) return false;
            for (int i = 0; i < states.Length; i++)
            {
                SpatialVoiceState state = states[i];
                if (state.Source != source || state.SourceRoot != expectedOwner)
                    continue;
                source.Stop();
                state.SourceRoot = null;
                state.SourceLocalPosition = Vector3.zero;
                state.FollowSource = false;
                state.TimedEnvelope = false;
                if (state.IsDspScheduled) NaisAudioTelemetry.RecordDspCancelled();
                state.IsDspScheduled = false;
                state.ScheduledDspTime = 0d;
                states[i] = state;
                return true;
            }
            return false;
        }

        public bool PlayManifest3D(
            string id,
            Vector3 position,
            AudioBusId bus,
            float volume = 1f,
            float minDistance = 1f,
            float maxDistance = 35f,
            Transform sourceRoot = null,
            AudioSoundProfile profile = AudioSoundProfile.Automatic)
        {
            AudioClip clip = LoadById(id);
            if (!clip) return false;

            if (entries.TryGetValue(id, out AudioManifestItem item) &&
                Mathf.Approximately(minDistance, 1f) && Mathf.Approximately(maxDistance, 35f))
            {
                if (item.minDistance > 0f) minDistance = item.minDistance;
                if (item.maxDistance > minDistance) maxDistance = item.maxDistance;
            }

            profile = ResolveProfile(bus, profile);
            return PlayClip3D(
                clip, position, bus, volume, minDistance, maxDistance,
                profile, sourceRoot) != null;
        }

        private void RefreshListener()
        {
            if (!listener || !listener.isActiveAndEnabled)
            {
                listener = FindObjectOfType<AudioListener>();
                listenerOcclusionRoot = null;
                nextListenerRootRefresh = 0f;
            }

            // The Director bootstraps before the player prefab is spawned. Refresh the
            // hierarchy exclusion after spawn/respawn, without doing a tag lookup per frame.
            if (listener && Time.unscaledTime >= nextListenerRootRefresh)
            {
                GameObject player = GameObject.FindWithTag("Player");
                listenerOcclusionRoot = player ? player.transform : listener.transform.root;
                nextListenerRootRefresh = Time.unscaledTime + 1f;
            }
        }

        private void Update()
        {
            RefreshListener();
            RefreshPool(worldStates);
            RefreshPool(footstepStates);
            RefreshPool(twoDStates);
        }

        private void RefreshPool(SpatialVoiceState[] states)
        {
            if (states == null || states.Length == 0) return;
            for (int i = 0; i < states.Length; i++)
            {
                SpatialVoiceState state = states[i];
                AudioSource source = state.Source;
                if (!source) continue;
                if (state.IsDspScheduled)
                {
                    double now = AudioSettings.dspTime;
                    if (now < state.ScheduledDspTime)
                    {
                        states[i] = state;
                        continue;
                    }

                    if (source.isPlaying)
                        NaisAudioTelemetry.RecordDspStartObserved(now - state.ScheduledDspTime);
                    else if (now <= state.ScheduledDspTime + NaisAudioTelemetry.StartObservationGraceSeconds)
                    {
                        states[i] = state;
                        continue;
                    }
                    else
                        NaisAudioTelemetry.RecordDspStartUnobserved();

                    state.IsDspScheduled = false;
                    state.ScheduledDspTime = 0d;
                }
                if (!source.isPlaying)
                {
                    states[i] = state;
                    continue;
                }
                AudioSoundProfile profile = state.Profile;
                if (state.Is2D)
                {
                    ProfileSettings(profile, out _, out _, out _, out _, out float tailSeconds);
                    float tailCutoff;
                    float tailGain = state.TimedEnvelope
                        ? TimedEnvelopeGain(source, state, out tailCutoff)
                        : ClipTailGain(source, profile, tailSeconds, out tailCutoff);
                    source.volume = state.BaseVolume * Gain(state.Bus) * tailGain;
                    if (state.Filter)
                        state.Filter.cutoffFrequency = Mathf.Clamp(tailCutoff, 250f, OpenCutoffHz);
                    continue;
                }

                if (profile == AudioSoundProfile.Dialogue)
                {
                    source.volume = state.BaseVolume * Gain(state.Bus);
                    if (state.Filter) state.Filter.cutoffFrequency = OpenCutoffHz;
                    continue;
                }

                RefreshSpatialState(ref state);
                states[i] = state;
            }
        }

        private static float TimedEnvelopeGain(
            AudioSource source,
            SpatialVoiceState state,
            out float cutoffHz)
        {
            cutoffHz = OpenCutoffHz;
            if (!source || !source.clip || source.loop) return 1f;

            float elapsed = Mathf.Max(0f, (float)(AudioSettings.dspTime - state.DspStartedAt));
            float fadeIn = state.FadeInSeconds <= 0f
                ? 1f
                : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / state.FadeInSeconds));

            float fadeOut = 1f;
            if (state.FadeOutLeadSeconds > 0f)
            {
                float fadeStart = Mathf.Max(0f, source.clip.length - state.FadeOutLeadSeconds);
                if (elapsed >= fadeStart)
                {
                    float duration = Mathf.Max(0.001f, source.clip.length - fadeStart);
                    float progress = Mathf.Clamp01((elapsed - fadeStart) / duration);
                    float eased = Mathf.SmoothStep(0f, 1f, progress);
                    fadeOut = Mathf.Lerp(1f, Mathf.Clamp(state.MinimumEndGain, 0.0001f, 0.01f), eased);
                    cutoffHz = Mathf.Lerp(
                        OpenCutoffHz,
                        TailCutoffForProfile(state.Profile),
                        eased);
                }
            }

            return fadeIn * fadeOut;
        }

        private void RefreshSpatialState(ref SpatialVoiceState state)
        {
            AudioSource source = state.Source;
            if (!source || !source.isPlaying) return;

            // Looped character/world voices are anchored to their owner in local space.
            // One-shots remain fixed at the point where the sound was emitted.
            if (state.FollowSource)
            {
                if (!state.SourceRoot || !state.SourceRoot.gameObject.activeInHierarchy)
                {
                    source.Stop();
                    state.FollowSource = false;
                    return;
                }
                source.transform.position = state.SourceRoot.TransformPoint(state.SourceLocalPosition);
            }

            if (!listener)
            {
                source.volume = state.BaseVolume * Gain(state.Bus);
                if (state.Filter) state.Filter.cutoffFrequency = OpenCutoffHz;
                return;
            }

            float distance = Vector3.Distance(listener.transform.position, source.transform.position);
            float maxDistance = Mathf.Max(state.MinDistance + 0.5f, state.MaxDistance);
            if (distance > maxDistance)
            {
                if (!source.loop) source.Stop();
                else source.volume = 0f;
                return;
            }

            float normalized = Mathf.InverseLerp(state.MinDistance, maxDistance, distance);
            ProfileSettings(state.Profile, out float exponent, out float filterStart,
                out float filterExponent, out float farCutoffHz, out float tailSeconds);

            if (Time.unscaledTime >= state.NextAcousticCheck)
            {
                AudioAcousticSample sample = AudioAcousticPropagation.Evaluate(
                    listener.transform.position,
                    source.transform.position,
                    listener.transform,
                    listenerOcclusionRoot,
                    state.SourceRoot,
                    occlusionMask);

                state.OcclusionGain = Mathf.Lerp(state.OcclusionGain, sample.Transmission, acousticSmoothing);
                state.OcclusionCutoffHz = Mathf.Lerp(
                    state.OcclusionCutoffHz <= 0f ? OpenCutoffHz : state.OcclusionCutoffHz,
                    sample.LowPassHz,
                    acousticSmoothing);
                state.NextAcousticCheck = Time.unscaledTime + acousticRefreshInterval;
            }

            float distanceGain = DistanceGain(normalized, exponent);
            float tailGain = ClipTailGain(source, state.Profile, tailSeconds, out float tailCutoff);
            float outputGain = state.BaseVolume * Gain(state.Bus) *
                distanceGain * Mathf.Clamp01(state.OcclusionGain) * tailGain;

            float frequencyCutoff = DistanceCutoff(normalized, filterStart, filterExponent, farCutoffHz);
            frequencyCutoff = Mathf.Min(frequencyCutoff, state.OcclusionCutoffHz, tailCutoff);
            source.volume = Mathf.Clamp01(outputGain);
            if (state.Filter)
                state.Filter.cutoffFrequency = Mathf.Clamp(frequencyCutoff, 250f, OpenCutoffHz);
        }

        public void PlayVoice(string commsId, Vector3 mouthPosition, bool radio)
        {
            AudioClip clip = LoadById(commsId);
            if (!clip) clip = Resources.Load<AudioClip>("Audio/Voice/" + commsId);
            if (!clip)
            {
                if (!CaptionOnlyVoiceIds.Contains(commsId ?? string.Empty) &&
                    missingVoiceWarnings.Add(commsId ?? string.Empty))
                    Debug.LogWarning(
                        "DEAD-EARTH voice asset is missing for '" + commsId +
                        "'. Its caption can still be displayed, but no spoken audio will play.", this);
                return;
            }

            if (radio)
            {
                radio2D.Stop();
                radio2D.clip = clip;
                radio2D.loop = false;
                radio2D.volume = Gain(AudioBusId.RADIO);
                radio2D.Play();
            }
            else if (mouthPosition.sqrMagnitude <= 0.0001f)
            {
                // Scripted/local dialogue has no authored mouth transform in the
                // current campaign UI. Keep it centered and clean, not radio-filtered.
                dialogue2D.PlayOneShot(clip, Gain(AudioBusId.DIALOGUE));
            }
            else
            {
                PlayClip3D(
                    clip, mouthPosition, AudioBusId.DIALOGUE, 1f, 1f, 40f,
                    AudioSoundProfile.Dialogue);
            }
        }

        public void PlayEnemyCallout3D(EnemyCallout callout)
        {
            // Voice/callout dialogue remains spatial, but bypasses the non-dialogue
            // spectral rolloff and near-silence tail by explicit profile policy.
            string id = "enemy_profile_" + callout.ProfileId + "_" +
                callout.Kind.ToString().ToLowerInvariant();
            PlayManifest3D(
                id,
                callout.Position + Vector3.up * 1.55f,
                AudioBusId.DIALOGUE,
                1f,
                4f,
                Mathf.Clamp(callout.AudibleRange, 5f, 40f),
                null,
                AudioSoundProfile.Dialogue);
        }

        public enum FootMotionState
        {
            Walk, Run, Sprint, CrouchWalk, CrouchRun, Stop, TurnLeft, TurnRight,
            JumpTakeoff, Landing, HardLanding, Slip, Fall, Climb, DropDown
        }

        private static string NormalizeSurface(string surface)
        {
            switch ((surface ?? "sand").ToLowerInvariant())
            {
                case "dirt": return "forest_soil";
                case "leaves": return "leaves_dry";
                case "water": return "shallow_water";
                case "rock": return "stone";
                default: return surface.ToLowerInvariant();
            }
        }

        public static string ResolveLegacyFootstepClipName(string surface, int variation)
        {
            string bank = (surface ?? string.Empty).ToLowerInvariant() switch
            {
                "sand" or "dune" or "snow" => "Dune",
                "grass" or "leaves" or "leaves_dry" or "leaves_wet" or
                    "mud" or "forest_soil" or "foliage" => "Brush",
                "stone" or "rock" or "shale" or "concrete" or "cave" => "Shale",
                "wood" or "timber" or "plank" => "Plank",
                "water" or "shallow_water" or "wash" => "Wash",
                // No metal-specific shoe bank exists yet; shale is the closest
                // hard-surface transient. Do not misuse brass casing-bounce audio.
                "metal" or "steel" or "iron" or "industrial" => "Shale",
                _ => "Brush"
            };
            return bank + Mathf.Clamp(variation, 1, 4);
        }

        public void PlayFootstep(
            Vector3 position,
            string surfaceId,
            FootMotionState motion,
            bool isPlayer,
            Transform actor,
            float surfaceLoudnessScale = 1f)
        {
            string surface = NormalizeSurface(surfaceId);
            string movement = motion switch
            {
                FootMotionState.CrouchWalk or FootMotionState.CrouchRun => "crouch_walk",
                FootMotionState.Run or FootMotionState.Climb or
                    FootMotionState.JumpTakeoff or FootMotionState.Landing => "run",
                FootMotionState.Sprint or FootMotionState.HardLanding or
                    FootMotionState.Fall or FootMotionState.DropDown or FootMotionState.Slip => "sprint",
                _ => "walk"
            };

            AudioClip clip = LoadById("foley_" + surface + "_" + movement);
            if (!clip && movement != "run")
                clip = LoadById("foley_" + surface + "_run");
            if (!clip)
                clip = LoadById("foley_" + surface + "_walk");
            if (!clip)
            {
                int variation = UnityEngine.Random.Range(1, 5);
                string legacyVariant = ResolveLegacyFootstepClipName(surface, variation);
                string manifestId = "sfx_" + legacyVariant.ToLowerInvariant();
                clip = LoadById(manifestId);
                if (!clip)
                    clip = Resources.Load<AudioClip>("Audio/SFX/" + legacyVariant);

                // Last-resort compatibility for older scene bundles that only shipped
                // the original generic footsteps rather than the four-take surface banks.
                if (!clip)
                {
                    string legacySurface = surface == "leaves_dry" ? "Leaves" :
                        surface == "stone" || surface == "concrete" || surface == "metal" ||
                        surface == "industrial" || surface == "cave" ? "Stone" : "Sand";
                    clip = Resources.Load<AudioClip>("Audio/SFX/" + legacySurface);
                }
            }
            if (!clip) return;

            float gain = movement == "crouch_walk" ? 0.34f :
                movement == "sprint" ? 1.05f :
                movement == "run" ? 0.82f : 0.64f;
            gain *= UnityEngine.Random.Range(0.9f, 1f);
            gain *= Mathf.Clamp(surfaceLoudnessScale, 0.25f, 2f);

            int index = BorrowIndex(footstepPool, footAge, ref footCursor, position);
            if (index < 0)
            {
                NaisAudioTelemetry.RecordPoolRejected();
                return;
            }
            AudioSource source = footstepPool[index];
            ConfigureSpatialSource(
                source,
                0.3f,
                isPlayer ? 18f : 42f,
                AudioSoundProfile.Footstep);
            source.clip = clip;
            source.loop = false;
            source.volume = Gain(AudioBusId.FOOTSTEPS) * gain;
            source.pitch = UnityEngine.Random.Range(0.94f, 1.06f);
            double footstepDspTime = NaisTemporalAudioScheduler.SafeDspTime(AudioSettings.dspTime);
            source.PlayScheduled(footstepDspTime);
            NaisAudioTelemetry.RecordDspScheduled();

            SpatialVoiceState state = footstepStates[index];
            state.Source = source;
            state.Filter = source.GetComponent<AudioLowPassFilter>();
            state.BaseVolume = gain;
            state.MinDistance = 0.3f;
            state.MaxDistance = isPlayer ? 18f : 42f;
            state.NextAcousticCheck = 0f;
            state.OcclusionGain = 1f;
            state.OcclusionCutoffHz = OpenCutoffHz;
            state.Bus = AudioBusId.FOOTSTEPS;
            state.Profile = AudioSoundProfile.Footstep;
            state.SourceRoot = actor;
            state.SourceLocalPosition = Vector3.zero;
            state.FollowSource = false;
            state.Is2D = false;
            state.IsDspScheduled = true;
            state.ScheduledDspTime = footstepDspTime;
            footstepStates[index] = state;
        }

        public void CrossFadeMusic(AudioSource primary, string clipName, float seconds = 9f)
        {
            CrossFadeMusic(primary, clipName, seconds, null);
        }

        public void CrossFadeMusic(
            AudioSource primary,
            string clipName,
            float seconds,
            string requestSessionToken)
        {
            if (!primary || string.IsNullOrWhiteSpace(clipName)) return;

            // Music decks belong to the persistent director, not a scene-owned FieldAudio root.
            if (primary.transform.parent != transform)
                primary.transform.SetParent(transform, false);
            primary.playOnAwake = false;
            primary.spatialBlend = 0f;

            string token = clipName.Trim().ToLowerInvariant()
                .Replace(" ", "_").Replace("-", "_");
            if (!token.StartsWith("mus_")) token = "mus_" + token;
            AudioClip next = LoadById(token);
            if (!next) next = Resources.Load<AudioClip>("Audio/Music/" + clipName);
            if (!next) return;

            // FieldAudio supplies one token per scene/session. Repeated Score() calls for
            // the same cue cannot restart a one-shot after it has naturally finished.
            string requestKey = string.IsNullOrEmpty(requestSessionToken)
                ? token + ":legacy"
                : requestSessionToken + ":" + token;
            if (requestKey == activeMusicRequestKey) return;

            bool shouldLoop = true;
            float startDelay = 0.85f;
            float transition = Mathf.Max(0.1f, seconds);
            if (entries.TryGetValue(token, out AudioManifestItem cue))
            {
                shouldLoop = cue.loop;
                if (cue.startDelaySeconds > 0f) startDelay = cue.startDelaySeconds;
                if (cue.transitionSeconds > 0f) transition = cue.transitionSeconds;
            }

            if (!activeMusic) activeMusic = primary;
            if (activeMusic && activeMusic.clip == next && activeMusic.isPlaying &&
                activeMusic.loop == shouldLoop)
            {
                activeMusicRequestKey = requestKey;
                return;
            }

            if (activeMusic == primary && !secondaryMusic)
            {
                var musicNode = new GameObject("Music_Crossfade_Source");
                musicNode.transform.SetParent(transform, false);
                secondaryMusic = musicNode.AddComponent<AudioSource>();
                secondaryMusic.playOnAwake = false;
                secondaryMusic.spatialBlend = 0f;
            }

            AudioSource incoming = activeMusic == primary ? secondaryMusic : primary;
            if (!incoming) return;
            incoming.transform.SetParent(transform, false);
            EnsureLowPass(activeMusic);
            EnsureLowPass(incoming);
            if (musicFade != null) StopCoroutine(musicFade);

            AudioSource outgoing = activeMusic;
            activeMusicRequestKey = requestKey;
            musicFade = StartCoroutine(
                FadeMusic(outgoing, incoming, next, transition, shouldLoop, startDelay));
            // Publish the new deck before yielding so repeated per-frame Score calls are idempotent.
            activeMusic = incoming;
        }

        private static AudioLowPassFilter EnsureLowPass(AudioSource source)
        {
            if (!source) return null;
            AudioLowPassFilter filter = source.GetComponent<AudioLowPassFilter>();
            if (!filter) filter = source.gameObject.AddComponent<AudioLowPassFilter>();
            return filter;
        }

        private IEnumerator FadeMusic(
            AudioSource outgoing,
            AudioSource incoming,
            AudioClip next,
            float seconds,
            bool loop,
            float startDelaySeconds)
        {
            incoming.Stop();
            incoming.clip = next;
            incoming.loop = loop;
            incoming.volume = 0f;
            AudioLowPassFilter incomingFilter = EnsureLowPass(incoming);
            AudioLowPassFilter outgoingFilter = EnsureLowPass(outgoing);
            if (incomingFilter) incomingFilter.cutoffFrequency = 3600f;

            // DSP scheduling prevents frame-order jitter at cue entry. The audio file
            // itself also contains its authored slow intro/outro envelope.
            double scheduledStart = AudioSettings.dspTime + Mathf.Max(0f, startDelaySeconds);
            incoming.PlayScheduled(scheduledStart);
            while (AudioSettings.dspTime < scheduledStart)
                yield return null;

            float startOut = outgoing && outgoing.isPlaying ? outgoing.volume : 0f;
            double fadeStartedAt = AudioSettings.dspTime;
            while (AudioSettings.dspTime - fadeStartedAt < seconds)
            {
                float t = (float)(AudioSettings.dspTime - fadeStartedAt);
                float k = Mathf.Clamp01(t / Mathf.Max(0.001f, seconds));
                float eased = Mathf.SmoothStep(0f, 1f, k);
                // Equal-power curves avoid the audible dip of two linear fades.
                float outGain = Mathf.Cos(eased * Mathf.PI * 0.5f);
                float inGain = Mathf.Sin(eased * Mathf.PI * 0.5f);
                if (outgoing)
                    outgoing.volume = startOut * outGain;
                if (outgoingFilter)
                    outgoingFilter.cutoffFrequency = Mathf.Lerp(OpenCutoffHz, 3600f, eased);
                if (incomingFilter)
                    incomingFilter.cutoffFrequency = Mathf.Lerp(3600f, OpenCutoffHz, eased);
                incoming.volume = Gain(AudioBusId.MUSIC) * inGain;
                yield return null;
            }

            if (outgoing)
            {
                outgoing.Stop();
                outgoing.volume = 0f;
                outgoing.clip = null;
            }
            if (outgoingFilter) outgoingFilter.cutoffFrequency = OpenCutoffHz;
            if (incomingFilter) incomingFilter.cutoffFrequency = OpenCutoffHz;
            incoming.volume = Gain(AudioBusId.MUSIC);
            if (secondaryMusic && secondaryMusic != outgoing && secondaryMusic != incoming)
                Destroy(secondaryMusic.gameObject);
            secondaryMusic = outgoing;
            activeMusic = incoming;
            musicFade = null;
        }

        public bool CrossFadeLoop(
            AudioSource primary,
            string assetId,
            AudioBusId bus,
            float seconds = 2.5f)
        {
            if (string.IsNullOrWhiteSpace(assetId)) return false;
            return CrossFadeLoopClip(primary, LoadById(assetId), bus, seconds);
        }

        public bool CrossFadeLoopClip(
            AudioSource primary,
            AudioClip next,
            AudioBusId bus,
            float seconds = 2.5f)
        {
            if (!primary || !next) return false;
            if (primary.transform.parent != transform)
                primary.transform.SetParent(transform, false);
            primary.playOnAwake = false;
            primary.spatialBlend = 0f;
            primary.loop = true;
            if (!activeAmbience) activeAmbience = primary;

            if (activeAmbience == primary && (!secondaryAmbience || secondaryAmbience == activeAmbience))
            {
                var ambienceNode = new GameObject("Ambience_Crossfade_Source");
                ambienceNode.transform.SetParent(transform, false);
                secondaryAmbience = ambienceNode.AddComponent<AudioSource>();
                secondaryAmbience.playOnAwake = false;
                secondaryAmbience.spatialBlend = 0f;
                secondaryAmbience.loop = true;
            }

            if (activeAmbience.clip == next && activeAmbience.isPlaying)
                return true;

            AudioSource incoming = activeAmbience == primary ? secondaryAmbience : primary;
            if (!incoming) return false;
            incoming.transform.SetParent(transform, false);
            if (ambienceFade != null) StopCoroutine(ambienceFade);
            AudioSource outgoing = activeAmbience;
            ambienceFade = StartCoroutine(
                FadeLoop(outgoing, incoming, next, bus, Mathf.Max(0.1f, seconds)));
            // Same protection for per-frame ambience scoring during a scene transition.
            activeAmbience = incoming;
            activeAmbienceBus = bus;
            return true;
        }

        private IEnumerator FadeLoop(
            AudioSource outgoing,
            AudioSource incoming,
            AudioClip next,
            AudioBusId bus,
            float seconds)
        {
            incoming.Stop();
            incoming.clip = next;
            incoming.loop = true;
            incoming.volume = 0f;
            incoming.Play();

            float startOut = outgoing && outgoing.isPlaying ? outgoing.volume : 0f;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / seconds);
                float eased = Mathf.SmoothStep(0f, 1f, k);
                float outGain = Mathf.Cos(eased * Mathf.PI * 0.5f);
                float inGain = Mathf.Sin(eased * Mathf.PI * 0.5f);
                if (outgoing) outgoing.volume = startOut * outGain;
                incoming.volume = Gain(bus) * inGain;
                yield return null;
            }

            if (outgoing)
            {
                outgoing.Stop();
                outgoing.volume = 0f;
                outgoing.clip = null;
            }
            if (secondaryAmbience && secondaryAmbience != outgoing && secondaryAmbience != incoming)
                Destroy(secondaryAmbience.gameObject);
            secondaryAmbience = outgoing;
            activeAmbience = incoming;
            activeAmbienceBus = bus;
            ambienceFade = null;
        }

        public bool PlayLegacySfx3D(
            string name,
            Vector3 position,
            float maxDistance = 48f,
            Transform sourceRoot = null)
        {
            string id = name switch
            {
                "Rifle" => "w_r_single",
                "Pistol" => "w_p_fire",
                "Reload" => "w_r_rel",
                "Impact" => "imp_conc",
                "Hurt" => "imp_armor",
                "Hostile" => "w_enemy_shot",
                "Equip" => "int_wep_pick",
                _ => string.Empty
            };

            AudioBusId bus = name == "Reload" ? AudioBusId.PLAYER_FOLEY :
                id.StartsWith("w_") ? AudioBusId.WEAPONS :
                id.StartsWith("imp_") ? AudioBusId.IMPACTS :
                id.StartsWith("int_") ? AudioBusId.INTERACTION : AudioBusId.UI;
            AudioSoundProfile profile = name == "Reload" ? AudioSoundProfile.Interaction :
                bus == AudioBusId.WEAPONS ? AudioSoundProfile.Weapon :
                bus == AudioBusId.IMPACTS ? AudioSoundProfile.Impact :
                AudioSoundProfile.Interaction;
            float authoredRange = name switch
            {
                "Rifle" => 300f,
                "Pistol" => 200f,
                "Hostile" => 320f,
                "Impact" => 120f,
                "Hurt" => 110f,
                "Reload" => 30f,
                "Equip" => 30f,
                _ => maxDistance
            };
            maxDistance = Mathf.Max(maxDistance, authoredRange);

            if (!string.IsNullOrEmpty(id) &&
                PlayManifest3D(id, position, bus, 1f, 2f, maxDistance, sourceRoot, profile))
                return true;

            AudioClip legacy = Resources.Load<AudioClip>("Audio/SFX/" + name);
            if (!legacy) return false;
            return PlayClip3D(
                legacy,
                position,
                bus,
                1f,
                0.5f,
                maxDistance,
                profile,
                sourceRoot) != null;
        }

        public void PlayLegacySfx(string name, AudioSource fallback)
        {
            string id = name switch
            {
                "Rifle" => "w_r_single",
                "Pistol" => "w_p_fire",
                "Reload" => "w_r_rel",
                "Alert" => "ui_low_ammo",
                "Confirm" => "ui_confirm",
                "Select" => "ui_select",
                "Checkpoint" => "ui_save",
                "Health" => "ui_health",
                "Found" => "ui_evidence",
                "Radio" => "ui_tab",
                "Interference" => "et_interf",
                "Scanner" => "et_search",
                "Equip" => "int_wep_pick",
                "Impact" => "imp_conc",
                "Hurt" => "ui_damage",
                "Hostile" => "ui_low_ammo",
                "ThreeImpulse" => "et_three_impulse",
                "EchoTracePulse" => "et_echo_trace_pulse",
                "RelayPowerOn" => "m_relay_power_on",
                "EvidenceSeal" => "int_evidence_seal",
                "QuarantineGate" => "m_quarantine_gate",
                "RadioCarrierLost" => "et_radio_carrier_lost",
                _ => string.Empty
            };

            if (!string.IsNullOrEmpty(id) && PlayManifest2D(
                id,
                id.StartsWith("w_") ? AudioBusId.WEAPONS :
                id.StartsWith("imp_") ? AudioBusId.IMPACTS :
                id.StartsWith("int_") ? AudioBusId.INTERACTION :
                id.StartsWith("et_") ? AudioBusId.ECHO_TRACE :
                id.StartsWith("m_") ? AudioBusId.MACHINERY : AudioBusId.UI))
                return;

            if (fallback)
            {
                AudioClip legacy = Resources.Load<AudioClip>("Audio/SFX/" + name);
                if (legacy)
                {
                    AudioBusId fallbackBus = name == "Rifle" || name == "Pistol" || name == "Reload"
                        ? AudioBusId.WEAPONS
                        : name == "Impact" || name == "Hurt" ? AudioBusId.IMPACTS : AudioBusId.UI;
                    PlayClip2D(legacy, fallbackBus);
                }
            }
        }
    }
}