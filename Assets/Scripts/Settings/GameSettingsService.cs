using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Audio;

namespace DeadEarth.Settings
{
    public enum GameDifficulty { Story, Standard, Tactical }
    public enum GraphicsPreset { Performance, Balanced, Quality }

    [Serializable]
    public sealed class GameSettingsData
    {
        public int schemaVersion = 4;
        public float lookSensitivity = 0.16f;
        public float aimSensitivityMultiplier = 0.62f;
        public bool invertLookY;
        public bool leftHandedLayout;
        public float joystickScale = 1f;
        public float joystickDeadZone = 0.12f;
        public GraphicsPreset graphicsPreset = GraphicsPreset.Balanced;
        public int targetFrameRate = 60;
        public float masterVolume = 1f, musicVolume = 0.8f, sfxVolume = 1f, ambienceVolume = 0.8f, dialogueVolume = 1f;
        public bool subtitlesEnabled = true;
        public int subtitleSize = 1;
        public float subtitleBackgroundOpacity = 0.82f;
        public bool subtitleSpeakerNames = true;
        public bool showCallerPortrait = true;
        public float uiScale = 1f;
        public float uiOpacity = 1f;
        public bool highContrastUI;
        public bool touchFeedback = true;
        public bool reducedMotion;
        public float cameraShake = 0.5f;
        public bool tutorialHints = true;
        public bool vibrationEnabled = true;
        public GameDifficulty difficulty = GameDifficulty.Standard;
        public string language = "en";

        // Compatibility properties keep existing UI/gameplay call sites on the single settings owner.
        public float effectsVolume { get => sfxVolume; set => sfxVolume = value; }
        public bool subtitles { get => subtitlesEnabled; set => subtitlesEnabled = value; }
        public bool leftHanded { get => leftHandedLayout; set => leftHandedLayout = value; }
        public int qualityLevel
        {
            get => (int)graphicsPreset;
            set => graphicsPreset = value <= 0 ? GraphicsPreset.Performance :
                value == 1 ? GraphicsPreset.Balanced : GraphicsPreset.Quality;
        }
    }

    /// <summary>Single offline settings owner with versioned JSON persistence and optional AudioMixer routing.</summary>
    [DefaultExecutionOrder(-900)]
    [DisallowMultipleComponent]
    public sealed class GameSettingsService : MonoBehaviour
    {
        private const int CurrentSchemaVersion = 4;
        private const string FileName = "dead-earth-settings.json";
        private const string BackupSuffix = ".bak";

        public static GameSettingsService Instance { get; private set; }
        public GameSettingsData Current { get; private set; } = new GameSettingsData();
        public event Action<GameSettingsData> Changed;

        [Header("Optional audio routing")]
        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private string musicParameter = "MusicVolume";
        [SerializeField] private string sfxParameter = "SfxVolume";
        [SerializeField] private string ambienceParameter = "AmbienceVolume";
        [SerializeField] private string dialogueParameter = "DialogueVolume";

        [Header("Quality level mapping (Project Settings > Quality)")]
        [SerializeField, Min(0)] private int performanceQualityIndex;
        [SerializeField, Min(0)] private int balancedQualityIndex = 1;
        [SerializeField, Min(0)] private int qualityQualityIndex = 2;

        private GraphicsPreset lastAppliedGraphicsPreset;
        private int lastAppliedTargetFrameRate = -1;
        private bool runtimeSettingsInitialized;
        private Coroutine pendingSaveRoutine;
        private bool settingsDirty;

        private string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
        }

        private void Start() { ApplyRuntimeSettings(); }

        public void SetLookSensitivity(float v) => Mutate(() => Current.lookSensitivity = Mathf.Clamp(v, 0.04f, 0.5f));
        public void SetAimSensitivityMultiplier(float v) => Mutate(() => Current.aimSensitivityMultiplier = Mathf.Clamp(v, 0.2f, 1.5f));
        public void SetInvertLookY(bool v) => Mutate(() => Current.invertLookY = v);
        public void SetLeftHandedLayout(bool v) => Mutate(() => Current.leftHandedLayout = v);
        public void SetJoystickScale(float v) => Mutate(() => Current.joystickScale = Mathf.Clamp(v, 0.8f, 1.2f));
        public void SetJoystickDeadZone(float v) => Mutate(() => Current.joystickDeadZone = Mathf.Clamp(v, 0.05f, 0.25f));
        public void SetGraphicsPreset(GraphicsPreset v) => Mutate(() => Current.graphicsPreset = v);
        public void SetTargetFrameRate(int v) => Mutate(() => Current.targetFrameRate = v == 30 || v == 45 ? v : 60);
        public void SetMasterVolume(float v) => Mutate(() => Current.masterVolume = Mathf.Clamp01(v));
        public void SetMusicVolume(float v) => Mutate(() => Current.musicVolume = Mathf.Clamp01(v));
        public void SetSfxVolume(float v) => Mutate(() => Current.sfxVolume = Mathf.Clamp01(v));
        public void SetAmbienceVolume(float v) => Mutate(() => Current.ambienceVolume = Mathf.Clamp01(v));
        public void SetDialogueVolume(float v) => Mutate(() => Current.dialogueVolume = Mathf.Clamp01(v));
        public void SetSubtitlesEnabled(bool v) => Mutate(() => Current.subtitlesEnabled = v);
        public void SetSubtitleSize(int v) => Mutate(() => Current.subtitleSize = Mathf.Clamp(v, 0, 2));
        public void SetUiScale(float v) => Mutate(() => Current.uiScale = Mathf.Clamp(v, 0.9f, 1.25f));
        public void SetUiOpacity(float v) => Mutate(() => Current.uiOpacity = Mathf.Clamp(v, 0.55f, 1f));
        public void SetHighContrastUI(bool v) => Mutate(() => Current.highContrastUI = v);
        public void SetTouchFeedback(bool v) => Mutate(() => Current.touchFeedback = v);
        public void SetSubtitleBackgroundOpacity(float v) =>
            Mutate(() => Current.subtitleBackgroundOpacity = Mathf.Clamp(v, 0.15f, 1f));
        public void SetSubtitleSpeakerNames(bool v) => Mutate(() => Current.subtitleSpeakerNames = v);
        public void SetShowCallerPortrait(bool v) => Mutate(() => Current.showCallerPortrait = v);
        public void SetReducedMotion(bool v) => Mutate(() => Current.reducedMotion = v);
        public void SetCameraShake(float v) => Mutate(() => Current.cameraShake = Mathf.Clamp01(v));
        public void SetTutorialHints(bool v) => Mutate(() => Current.tutorialHints = v);
        public void SetVibrationEnabled(bool v) => Mutate(() => Current.vibrationEnabled = v);
        public void SetDifficulty(GameDifficulty v) => Mutate(() => Current.difficulty = v);

        private void Mutate(Action mutation)
        {
            mutation?.Invoke();
            ApplyRuntimeSettings();
            ScheduleSave();
            Changed?.Invoke(Current);
        }

        public void ResetToDefaults()
        {
            Current = new GameSettingsData();
            ApplyRuntimeSettings();
            ScheduleSave();
            Changed?.Invoke(Current);
        }

        public void ApplyRuntimeSettings()
        {
            if (Current == null) Current = new GameSettingsData();
            Normalize(Current);
            AudioListener.volume = Mathf.Clamp01(Current.masterVolume);
            SetMixerVolume(musicParameter, Current.musicVolume);
            SetMixerVolume(sfxParameter, Current.sfxVolume);
            SetMixerVolume(ambienceParameter, Current.ambienceVolume);
            SetMixerVolume(dialogueParameter, Current.dialogueVolume);

            // Quality changes can rebuild render-pipeline state. Do not reapply them for
            // every sensitivity/audio slider event; only touch graphics when the preset changes.
            if (!runtimeSettingsInitialized || lastAppliedGraphicsPreset != Current.graphicsPreset)
            {
                int index = Current.graphicsPreset == GraphicsPreset.Performance ? performanceQualityIndex :
                    Current.graphicsPreset == GraphicsPreset.Quality ? qualityQualityIndex : balancedQualityIndex;
                if (QualitySettings.names != null && QualitySettings.names.Length > 0)
                    QualitySettings.SetQualityLevel(Mathf.Clamp(index, 0, QualitySettings.names.Length - 1), true);
                ApplyRuntimeGraphicsProfile(Current.graphicsPreset);
                lastAppliedGraphicsPreset = Current.graphicsPreset;
            }

            if (!runtimeSettingsInitialized || lastAppliedTargetFrameRate != Current.targetFrameRate)
            {
                Application.targetFrameRate = Current.targetFrameRate;
                lastAppliedTargetFrameRate = Current.targetFrameRate;
            }

            if (!runtimeSettingsInitialized) QualitySettings.vSyncCount = 0;
            runtimeSettingsInitialized = true;
        }

        /// <summary>
        /// Applies deterministic runtime budgets even when a project has incomplete or
        /// differently named QualitySettings assets. Character mesh variants are selected
        /// separately by FieldActor so this profile also benefits non-character rendering.
        /// </summary>
        private static void ApplyRuntimeGraphicsProfile(GraphicsPreset preset)
        {
            switch (preset)
            {
                case GraphicsPreset.Performance:
                    QualitySettings.shadows = ShadowQuality.Disable;
                    QualitySettings.shadowResolution = ShadowResolution.Low;
                    QualitySettings.shadowDistance = 28f;
                    QualitySettings.shadowCascades = 0;
                    QualitySettings.pixelLightCount = 1;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                    QualitySettings.masterTextureLimit = 1;
                    QualitySettings.lodBias = 0.7f;
                    QualitySettings.maximumLODLevel = 1;
                    QualitySettings.particleRaycastBudget = 16;
                    QualitySettings.realtimeReflectionProbes = false;
                    break;

                case GraphicsPreset.Quality:
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.shadowResolution = ShadowResolution.High;
                    QualitySettings.shadowDistance = 110f;
                    QualitySettings.shadowCascades = 4;
                    QualitySettings.pixelLightCount = 4;
                    QualitySettings.antiAliasing = 4;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    QualitySettings.masterTextureLimit = 0;
                    QualitySettings.lodBias = 1.5f;
                    QualitySettings.maximumLODLevel = 0;
                    QualitySettings.particleRaycastBudget = 256;
                    QualitySettings.realtimeReflectionProbes = true;
                    break;

                default:
                    QualitySettings.shadows = ShadowQuality.HardOnly;
                    QualitySettings.shadowResolution = ShadowResolution.Medium;
                    QualitySettings.shadowDistance = 65f;
                    QualitySettings.shadowCascades = 2;
                    QualitySettings.pixelLightCount = 2;
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                    QualitySettings.masterTextureLimit = 0;
                    QualitySettings.lodBias = 1f;
                    QualitySettings.maximumLODLevel = 0;
                    QualitySettings.particleRaycastBudget = 64;
                    QualitySettings.realtimeReflectionProbes = false;
                    break;
            }
        }

        private void SetMixerVolume(string parameter, float linear)
        {
            if (!audioMixer || string.IsNullOrWhiteSpace(parameter)) return;
            float db = linear <= 0.0001f ? -80f : Mathf.Clamp(20f * Mathf.Log10(linear), -80f, 0f);
            audioMixer.SetFloat(parameter, db);
        }

        private IEnumerator SaveAfterRealtimeDelay()
        {
            yield return new WaitForSecondsRealtime(0.35f);
            pendingSaveRoutine = null;
            Save();
        }

        private void ScheduleSave()
        {
            settingsDirty = true;
            if (!Application.isPlaying || !isActiveAndEnabled)
            {
                Save();
                return;
            }

            if (pendingSaveRoutine != null)
                StopCoroutine(pendingSaveRoutine);
            pendingSaveRoutine = StartCoroutine(SaveAfterRealtimeDelay());
        }

        public void SaveAndApply()
        {
            ApplyRuntimeSettings();
            Save();
            Changed?.Invoke(Current);
        }

        public void Save()
        {
            if (pendingSaveRoutine != null)
            {
                StopCoroutine(pendingSaveRoutine);
                pendingSaveRoutine = null;
            }

            string savePath = SavePath;
            string temp = savePath + ".tmp";
            string backup = savePath + BackupSuffix;
            try
            {
                Current.schemaVersion = CurrentSchemaVersion;
                byte[] payload = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(Current, false));
                using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(payload, 0, payload.Length);
                    stream.Flush(true);
                }

                if (!File.Exists(savePath))
                {
                    File.Move(temp, savePath);
                    settingsDirty = false;
                    DeadEarthWebStorageBridge.SyncPersistentData();
                    return;
                }

                try
                {
                    if (File.Exists(backup)) File.Delete(backup);
                    File.Replace(temp, savePath, backup);
                }
                catch (PlatformNotSupportedException) { ReplaceWithRollback(temp, backup); }
                catch (NotSupportedException) { ReplaceWithRollback(temp, backup); }
                catch (IOException) { ReplaceWithRollback(temp, backup); }

                settingsDirty = false;
                DeadEarthWebStorageBridge.SyncPersistentData();
            }
            catch (Exception e)
            {
                settingsDirty = true;
                Debug.LogError("Settings save failed; existing settings were preserved where possible. " + e.Message);
                try { if (File.Exists(temp)) File.Delete(temp); } catch { }
            }
        }

        private void ReplaceWithRollback(string temp, string backup)
        {
            if (File.Exists(backup)) File.Delete(backup);
            File.Copy(SavePath, backup);
            File.Delete(SavePath);
            try { File.Move(temp, SavePath); }
            catch
            {
                if (!File.Exists(SavePath) && File.Exists(backup)) File.Copy(backup, SavePath);
                throw;
            }
        }

        public void Load()
        {
            if (TryLoad(SavePath)) return;
            if (TryLoad(SavePath + BackupSuffix))
            {
                Debug.LogWarning("Primary settings file was invalid; recovered the backup.");
                return;
            }
            Current = new GameSettingsData();
            MigrateLegacyPlayerPrefs();
            Normalize(Current);
            Save();
        }

        private void MigrateLegacyPlayerPrefs()
        {
            const string legacyKey = "dead_earth_settings_v1";
            string json = PlayerPrefs.GetString(legacyKey, string.Empty);
            if (string.IsNullOrWhiteSpace(json)) return;

            try
            {
                LegacyGameSettingsData legacy = JsonUtility.FromJson<LegacyGameSettingsData>(json);
                if (legacy == null) return;
                Current.masterVolume = Mathf.Clamp01(legacy.masterVolume);
                Current.musicVolume = Mathf.Clamp01(legacy.musicVolume);
                Current.sfxVolume = Mathf.Clamp01(legacy.effectsVolume);
                Current.lookSensitivity = Mathf.Clamp(legacy.lookSensitivity * 0.16f, 0.04f, 0.5f);
                Current.invertLookY = legacy.invertLookY;
                Current.leftHandedLayout = legacy.leftHanded;
                Current.subtitlesEnabled = legacy.subtitles;
                Current.reducedMotion = legacy.reducedMotion;
                Current.graphicsPreset = legacy.qualityLevel <= 0 ? GraphicsPreset.Performance :
                    legacy.qualityLevel == 1 ? GraphicsPreset.Balanced : GraphicsPreset.Quality;
                Current.targetFrameRate = legacy.targetFrameRate == 30 ? 30 : 60;
                Current.language = string.IsNullOrWhiteSpace(legacy.language) ? "en" : legacy.language.Trim();
                Debug.Log("Migrated legacy DEAD-EARTH PlayerPrefs into versioned settings storage.");
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Legacy settings migration failed; defaults were kept. " + exception.Message);
            }
        }

        private bool TryLoad(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;
                GameSettingsData loaded = JsonUtility.FromJson<GameSettingsData>(File.ReadAllText(path));
                if (loaded == null || loaded.schemaVersion < 1 || loaded.schemaVersion > CurrentSchemaVersion) return false;
                if (loaded.schemaVersion == 1)
                {
                    loaded.aimSensitivityMultiplier = 0.62f;
                    loaded.joystickScale = 1f;
                    loaded.joystickDeadZone = 0.12f;
                    loaded.graphicsPreset = GraphicsPreset.Balanced;
                    loaded.targetFrameRate = 60;
                    loaded.masterVolume = 1f;
                    loaded.musicVolume = 0.8f;
                    loaded.sfxVolume = 1f;
                    loaded.ambienceVolume = 0.8f;
                    loaded.dialogueVolume = 1f;
                    loaded.subtitlesEnabled = true;
                    loaded.subtitleSize = 1;
                    loaded.uiScale = 1f;
                    loaded.cameraShake = 0.5f;
                    loaded.tutorialHints = true;
                    loaded.vibrationEnabled = true;
                    loaded.difficulty = GameDifficulty.Standard;
                }
                if (loaded.schemaVersion < 3 && string.IsNullOrWhiteSpace(loaded.language))
                    loaded.language = "en";
                if (loaded.schemaVersion < 4)
                {
                    loaded.subtitleBackgroundOpacity = 0.82f;
                    loaded.subtitleSpeakerNames = true;
                    loaded.showCallerPortrait = true;
                    loaded.uiOpacity = 1f;
                    loaded.highContrastUI = false;
                    loaded.touchFeedback = true;
                }
                Normalize(loaded);
                Current = loaded;
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Settings file could not be read: " + e.Message); return false; }
        }

        private static float ClampFinite(float value, float fallback, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) value = fallback;
            return Mathf.Clamp(value, min, max);
        }

        private static void Normalize(GameSettingsData d)
        {
            d.lookSensitivity = ClampFinite(d.lookSensitivity, 0.16f, 0.04f, 0.5f);
            d.aimSensitivityMultiplier = ClampFinite(d.aimSensitivityMultiplier, 0.62f, 0.2f, 1.5f);
            d.joystickScale = ClampFinite(d.joystickScale, 1f, 0.8f, 1.2f);
            d.joystickDeadZone = ClampFinite(d.joystickDeadZone, 0.12f, 0.05f, 0.25f);
            d.masterVolume = ClampFinite(d.masterVolume, 1f, 0f, 1f);
            d.musicVolume = ClampFinite(d.musicVolume, 0.8f, 0f, 1f);
            d.sfxVolume = ClampFinite(d.sfxVolume, 1f, 0f, 1f);
            d.ambienceVolume = ClampFinite(d.ambienceVolume, 0.8f, 0f, 1f);
            d.dialogueVolume = ClampFinite(d.dialogueVolume, 1f, 0f, 1f);
            d.subtitleSize = Mathf.Clamp(d.subtitleSize, 0, 2);
            d.uiScale = ClampFinite(d.uiScale, 1f, 0.9f, 1.25f);
            d.uiOpacity = ClampFinite(d.uiOpacity, 1f, 0.55f, 1f);
            d.subtitleBackgroundOpacity = ClampFinite(d.subtitleBackgroundOpacity, 0.82f, 0.15f, 1f);
            d.cameraShake = ClampFinite(d.cameraShake, 0.5f, 0f, 1f);
            if (d.targetFrameRate != 30 && d.targetFrameRate != 45 && d.targetFrameRate != 60) d.targetFrameRate = 60;
            if (!Enum.IsDefined(typeof(GraphicsPreset), d.graphicsPreset)) d.graphicsPreset = GraphicsPreset.Balanced;
            if (!Enum.IsDefined(typeof(GameDifficulty), d.difficulty)) d.difficulty = GameDifficulty.Standard;
            if (string.IsNullOrWhiteSpace(d.language)) d.language = "en";
            else d.language = d.language.Trim();
            d.schemaVersion = CurrentSchemaVersion;
        }

        private void OnApplicationPause(bool paused) { if (paused) Save(); }
        private void OnApplicationQuit() => Save();

        private void OnDisable()
        {
            // Disabling this component stops its realtime debounce coroutine. Flush dirty
            // values now so a panel/service lifecycle change cannot silently cancel a save.
            if (Instance == this && settingsDirty)
                Save();
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            if (settingsDirty) Save();
            Instance = null;
        }
    }
}