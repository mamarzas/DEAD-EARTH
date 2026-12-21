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

    [Serializable]
    public sealed class AudioManifestItem
    {
        public string id;
        public string resourcesPath;
        public string bus;
        public bool loop;
        public float minDistance = 1f;
        public float maxDistance = 40f;
        public bool spatialWorld;
    }

    [Serializable]
    public sealed class AudioManifestBook
    {
        public int version = 1;
        public int sampleRate = 48000;
        public AudioManifestItem[] entries = Array.Empty<AudioManifestItem>();
    }

    /// <summary>
    /// Runtime playback for the AudioForge library. All paths are Resources-relative;
    /// missing optional clips fall back to the existing DEAD-EARTH legacy library.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DeadEarthAudioDirector : MonoBehaviour
    {
        public static DeadEarthAudioDirector Instance { get; private set; }

        [SerializeField] private string manifestPath = "Audio/DEAD-EARTH_AUDIO/audio_manifest";
        [SerializeField] private LayerMask occlusionMask = Physics.DefaultRaycastLayers;
        [SerializeField, Range(100f, 12000f)] private float occludedCutoffHz = 850f;
        [SerializeField, Range(4000f, 22000f)] private float openCutoffHz = 20000f;
        [SerializeField, Min(0.05f)] private float occlusionInterval = 0.12f;

        private readonly float[] busGains = new float[17];
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(StringComparer.Ordinal);
        private readonly Dictionary<string, AudioManifestItem> entries = new Dictionary<string, AudioManifestItem>(StringComparer.Ordinal);
        private readonly Dictionary<AudioSource, float> nextOcclusionCheck = new Dictionary<AudioSource, float>();
        private AudioSource radio2D, dialogue2D;
        private AudioSource[] worldPool, footstepPool;
        private float[] worldAge, footAge;
        private int worldCursor, footCursor;
        private AudioSource activeMusic, secondaryMusic;
        private AudioSource activeAmbience, secondaryAmbience;
        private AudioBusId activeAmbienceBus = AudioBusId.WEATHER;
        private Coroutine musicFade, ambienceFade;
        private float musicBusGain = 0.8f;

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
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            for (int i = 0; i < busGains.Length; i++) busGains[i] = 1f;

            Transform root = new GameObject("AudioSources").transform;
            root.SetParent(transform, false);
            radio2D = CreateSource("Radio_2D", root, false);
            AddRadioFilters(radio2D);
            dialogue2D = CreateSource("Dialogue_UI_2D", root, false);

            worldPool = CreatePool("World3D", 32, root, out worldAge);
            footstepPool = CreatePool("Footsteps3D", 12, root, out footAge);
            foreach (var source in footstepPool) source.minDistance = 0.3f;
            LoadManifest();
            SyncSettings();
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
            SetBusVolume(AudioBusId.FOOTSTEPS, cfg.sfxVolume);
            SetBusVolume(AudioBusId.WEAPONS, cfg.sfxVolume);
            SetBusVolume(AudioBusId.IMPACTS, cfg.sfxVolume);
            SetBusVolume(AudioBusId.INTERACTION, cfg.sfxVolume);
            SetBusVolume(AudioBusId.MACHINERY, cfg.sfxVolume);
            SetBusVolume(AudioBusId.WATER, cfg.ambienceVolume);
            SetBusVolume(AudioBusId.WEATHER, cfg.ambienceVolume);
            SetBusVolume(AudioBusId.NATURE, cfg.ambienceVolume);
            SetBusVolume(AudioBusId.ENEMY, cfg.dialogueVolume);
            SetBusVolume(AudioBusId.ECHO_TRACE, cfg.sfxVolume);
            SetBusVolume(AudioBusId.UI, cfg.sfxVolume);
            musicBusGain = Mathf.Clamp01(cfg.musicVolume * 0.75f);
            SetBusVolume(AudioBusId.MUSIC, musicBusGain);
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
            if (spatial)
            {
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.minDistance = 1f;
                src.maxDistance = 35f;
                var lowPass = go.AddComponent<AudioLowPassFilter>();
                lowPass.cutoffFrequency = 22000f;
            }
            return src;
        }

        private static AudioSource[] CreatePool(string prefix, int count, Transform parent, out float[] ages)
        {
            var pool = new AudioSource[count];
            ages = new float[count];
            for (int i = 0; i < count; i++) pool[i] = CreateSource(prefix + "_" + i, parent, true);
            return pool;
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
            if (!json) { Debug.LogWarning("DEAD-EARTH AudioForge manifest is missing: " + manifestPath, this); return; }
            AudioManifestBook book = JsonUtility.FromJson<AudioManifestBook>(json.text);
            if (book == null || book.entries == null) return;
            foreach (var entry in book.entries)
                if (entry != null && !string.IsNullOrEmpty(entry.id) && !string.IsNullOrEmpty(entry.resourcesPath))
                    entries[entry.id] = entry;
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

        private float Gain(AudioBusId bus) => busGains[Mathf.Clamp((int)bus, 0, busGains.Length - 1)];
        public float GetBusVolume(AudioBusId bus) => Gain(bus);

        public AudioClip LoadClip(string folder, string fileBaseName)
        {
            string key = (folder + "/" + fileBaseName).Trim('/');
            if (clips.TryGetValue(key, out var cached) && cached) return cached;
            AudioClip clip = Resources.Load<AudioClip>("Audio/DEAD-EARTH_AUDIO/" + key);
            if (clip) clips[key] = clip;
            return clip;
        }

        private AudioClip LoadById(string id)
        {
            if (!entries.TryGetValue(id, out var item)) return null;
            if (clips.TryGetValue(item.resourcesPath, out var cached) && cached) return cached;
            AudioClip clip = Resources.Load<AudioClip>("Audio/" + item.resourcesPath);
            if (clip) clips[item.resourcesPath] = clip;
            return clip;
        }

        private AudioSource Borrow(AudioSource[] pool, float[] ages, ref int cursor, Vector3 position)
        {
            int chosen = -1;
            for (int i = 0; i < pool.Length; i++)
            {
                int index = (cursor + i) % pool.Length;
                if (!pool[index].isPlaying) { chosen = index; break; }
            }
            if (chosen < 0)
            {
                chosen = 0;
                for (int i = 1; i < ages.Length; i++) if (ages[i] < ages[chosen]) chosen = i;
            }
            cursor = (chosen + 1) % pool.Length;
            ages[chosen] = Time.unscaledTime;
            AudioSource source = pool[chosen];
            source.Stop();
            source.transform.position = position;
            source.loop = false;
            return source;
        }

        private void ApplyOcclusion(AudioSource source, Vector3 position)
        {
            Camera camera = Camera.main;
            AudioLowPassFilter filter = source ? source.GetComponent<AudioLowPassFilter>() : null;
            if (!filter) return;
            if (!camera) { filter.cutoffFrequency = openCutoffHz; return; }
            Vector3 delta = position - camera.transform.position;
            float distance = delta.magnitude;
            bool blocked = distance > 1f && Physics.Raycast(camera.transform.position, delta.normalized,
                Mathf.Max(0f, distance - 0.35f), occlusionMask, QueryTriggerInteraction.Ignore);
            float target = blocked ? occludedCutoffHz :
                distance < 5f ? openCutoffHz :
                distance < 15f ? 16000f :
                distance < 30f ? 8000f : Mathf.Clamp(9000f * (20f / distance), 700f, 12000f);
            filter.cutoffFrequency = Mathf.Lerp(filter.cutoffFrequency, target, 0.7f);
            nextOcclusionCheck[source] = Time.unscaledTime + occlusionInterval;
        }

        private void Update()
        {
            RefreshOcclusion(worldPool);
            RefreshOcclusion(footstepPool);
        }

        private void RefreshOcclusion(AudioSource[] pool)
        {
            if (pool == null) return;
            for (int i = 0; i < pool.Length; i++)
            {
                AudioSource source = pool[i];
                if (!source || !source.isPlaying) continue;
                if (nextOcclusionCheck.TryGetValue(source, out float next) && Time.unscaledTime < next) continue;
                ApplyOcclusion(source, source.transform.position);
            }
        }

        public bool PlayManifest2D(string id, AudioBusId bus = AudioBusId.UI, float volume = 1f)
        {
            AudioClip clip = LoadById(id);
            if (!clip || !dialogue2D) return false;
            dialogue2D.PlayOneShot(clip, Gain(bus) * Mathf.Clamp01(volume));
            return true;
        }

        public bool PlayManifest3D(string id, Vector3 position, AudioBusId bus, float volume = 1f,
            float minDistance = 1f, float maxDistance = 35f)
        {
            AudioClip clip = LoadById(id);
            if (!clip) return false;
            AudioSource source = Borrow(worldPool, worldAge, ref worldCursor, position);
            source.minDistance = Mathf.Max(0.2f, minDistance);
            source.maxDistance = Mathf.Max(source.minDistance + 1f, maxDistance);
            source.volume = Gain(bus) * Mathf.Clamp01(volume);
            source.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
            source.clip = clip;
            ApplyOcclusion(source, position);
            source.Play();
            return true;
        }

        public void PlayVoice(string commsId, Vector3 mouthPosition, bool radio)
        {
            AudioClip clip = LoadById(commsId);
            if (!clip) clip = Resources.Load<AudioClip>("Audio/Voice/" + commsId);
            if (!clip) return;
            if (radio)
            {
                radio2D.Stop();
                radio2D.clip = clip;
                radio2D.volume = Gain(AudioBusId.RADIO);
                radio2D.Play();
            }
            else
            {
                AudioSource source = Borrow(worldPool, worldAge, ref worldCursor, mouthPosition);
                source.clip = clip;
                source.volume = Gain(AudioBusId.DIALOGUE);
                source.minDistance = 1f;
                source.maxDistance = 40f;
                ApplyOcclusion(source, mouthPosition);
                source.Play();
            }
        }

        public void PlayEnemyCallout3D(EnemyCallout callout)
        {
            // Callout subtitles remain authoritative. Do not substitute an unrelated grunt
            // when no actor-specific, recorded callout exists.
            string id = "enemy_profile_" + callout.ProfileId + "_" + callout.Kind.ToString().ToLowerInvariant();
            PlayManifest3D(id, callout.Position + Vector3.up * 1.55f, AudioBusId.ENEMY, 1f, 4f,
                Mathf.Clamp(callout.AudibleRange, 5f, 40f));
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

        public void PlayFootstep(Vector3 position, string surfaceId, FootMotionState motion, bool isPlayer, Transform actor)
        {
            string surface = NormalizeSurface(surfaceId);
            string movement = motion switch
            {
                FootMotionState.CrouchWalk or FootMotionState.CrouchRun => "crouch_walk",
                FootMotionState.Run or FootMotionState.Climb or FootMotionState.JumpTakeoff or FootMotionState.Landing => "run",
                FootMotionState.Sprint or FootMotionState.HardLanding or FootMotionState.Fall or FootMotionState.DropDown or FootMotionState.Slip => "sprint",
                _ => "walk"
            };

            AudioClip clip = LoadById("foley_" + surface + "_" + movement);
            if (!clip && movement != "run") clip = LoadById("foley_" + surface + "_run");
            if (!clip) clip = LoadById("foley_" + surface + "_walk");
            if (!clip) clip = Resources.Load<AudioClip>("Audio/SFX/" + (surface == "leaves_dry" ? "Leaves" : surface == "stone" ? "Stone" : "Sand"));
            if (!clip) return;

            AudioSource source = Borrow(footstepPool, footAge, ref footCursor, position);
            source.minDistance = 0.3f;
            source.maxDistance = isPlayer ? 15f : 38f;
            float gain = movement == "crouch_walk" ? 0.34f : movement == "sprint" ? 1.05f : movement == "run" ? 0.82f : 0.64f;
            source.volume = Gain(AudioBusId.FOOTSTEPS) * gain * UnityEngine.Random.Range(0.9f, 1f);
            source.pitch = UnityEngine.Random.Range(0.94f, 1.06f);
            source.clip = clip;
            ApplyOcclusion(source, position);
            source.Play();
        }

        public void CrossFadeMusic(AudioSource primary, string clipName, float seconds = 2.5f)
        {
            if (!primary || string.IsNullOrWhiteSpace(clipName)) return;
            if (!activeMusic) activeMusic = primary;
            if (!secondaryMusic)
            {
                secondaryMusic = primary.gameObject.AddComponent<AudioSource>();
                secondaryMusic.playOnAwake = false;
                secondaryMusic.spatialBlend = 0f;
                secondaryMusic.loop = true;
            }

            string token = clipName.Trim().ToLowerInvariant().Replace(" ", "_").Replace("-", "_");
            if (!token.StartsWith("mus_")) token = "mus_" + token;
            AudioClip next = LoadById(token);
            if (!next) next = Resources.Load<AudioClip>("Audio/Music/" + clipName);
            if (!next) return;
            if (activeMusic.clip == next && activeMusic.isPlaying) return;

            AudioSource incoming = activeMusic == primary ? secondaryMusic : primary;
            if (musicFade != null) StopCoroutine(musicFade);
            musicFade = StartCoroutine(FadeMusic(activeMusic, incoming, next, Mathf.Max(0.1f, seconds)));
        }

        private IEnumerator FadeMusic(AudioSource outgoing, AudioSource incoming, AudioClip next, float seconds)
        {
            incoming.Stop();
            incoming.clip = next;
            incoming.loop = true;
            incoming.volume = 0f;
            incoming.Play();
            float startOut = outgoing ? outgoing.volume : 0f;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / seconds);
                if (outgoing) outgoing.volume = startOut * (1f - k);
                incoming.volume = Gain(AudioBusId.MUSIC) * k;
                yield return null;
            }
            if (outgoing) outgoing.Stop();
            incoming.volume = Gain(AudioBusId.MUSIC);
            activeMusic = incoming;
            musicFade = null;
        }

        public bool CrossFadeLoop(AudioSource primary, string assetId, AudioBusId bus, float seconds = 2.5f)
        {
            if (string.IsNullOrWhiteSpace(assetId)) return false;
            return CrossFadeLoopClip(primary, LoadById(assetId), bus, seconds);
        }

        public bool CrossFadeLoopClip(AudioSource primary, AudioClip next, AudioBusId bus, float seconds = 2.5f)
        {
            if (!primary || !next) return false;
            if (!activeAmbience) activeAmbience = primary;
            if (!secondaryAmbience)
            {
                secondaryAmbience = primary.gameObject.AddComponent<AudioSource>();
                secondaryAmbience.playOnAwake = false;
                secondaryAmbience.spatialBlend = 0f;
                secondaryAmbience.loop = true;
            }
            if (activeAmbience.clip == next && activeAmbience.isPlaying) return true;
            AudioSource incoming = activeAmbience == primary ? secondaryAmbience : primary;
            if (ambienceFade != null) StopCoroutine(ambienceFade);
            ambienceFade = StartCoroutine(FadeLoop(activeAmbience, incoming, next, bus, Mathf.Max(0.1f, seconds)));
            return true;
        }

        private IEnumerator FadeLoop(AudioSource outgoing, AudioSource incoming, AudioClip next,
            AudioBusId bus, float seconds)
        {
            incoming.Stop();
            incoming.clip = next;
            incoming.loop = true;
            incoming.volume = 0f;
            incoming.Play();
            float startOut = outgoing ? outgoing.volume : 0f;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / seconds);
                if (outgoing) outgoing.volume = startOut * (1f - k);
                incoming.volume = Gain(bus) * k;
                yield return null;
            }
            if (outgoing) outgoing.Stop();
            incoming.volume = Gain(bus);
            activeAmbience = incoming;
            activeAmbienceBus = bus;
            ambienceFade = null;
        }

        public bool PlayLegacySfx3D(string name, Vector3 position, float maxDistance = 48f)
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
            if (string.IsNullOrEmpty(id)) return false;
            AudioBusId bus = id.StartsWith("w_") ? AudioBusId.WEAPONS :
                id.StartsWith("imp_") ? AudioBusId.IMPACTS : AudioBusId.INTERACTION;
            return PlayManifest3D(id, position, bus, 1f, 2f, maxDistance);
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
                _ => string.Empty
            };
            if (!string.IsNullOrEmpty(id) && PlayManifest2D(id,
                id.StartsWith("w_") ? AudioBusId.WEAPONS : id.StartsWith("imp_") ? AudioBusId.IMPACTS :
                id.StartsWith("int_") ? AudioBusId.INTERACTION : id.StartsWith("et_") ? AudioBusId.ECHO_TRACE : AudioBusId.UI))
                return;
            if (fallback)
            {
                AudioClip legacy = Resources.Load<AudioClip>("Audio/SFX/" + name);
                if (legacy) fallback.PlayOneShot(legacy);
            }
        }
    }
}