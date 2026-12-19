using UnityEngine;

namespace DeadEarth.Settings
{
    [System.Serializable]
    public sealed class GameSettingsData
    {
        public float masterVolume = 1f;
        public float musicVolume = 0.8f;
        public float effectsVolume = 1f;
        public float lookSensitivity = 1f;
        public bool invertLookY;
        public bool subtitles = true;
        public int qualityLevel = 1;
        public int targetFrameRate = 60;
        public string language = "fa";
    }

    /// <summary>Local, offline settings. Values are clamped before being applied.</summary>
    public static class GameSettings
    {
        private const string Key = "dead_earth_settings_v1";
        public static GameSettingsData Current { get; private set; } = new GameSettingsData();

        public static void Load()
        {
            var json = PlayerPrefs.GetString(Key, "");
            Current = string.IsNullOrEmpty(json) ? new GameSettingsData() :
                JsonUtility.FromJson<GameSettingsData>(json) ?? new GameSettingsData();
            Apply();
        }

        public static void Save()
        {
            Current.masterVolume = Mathf.Clamp01(Current.masterVolume);
            Current.musicVolume = Mathf.Clamp01(Current.musicVolume);
            Current.effectsVolume = Mathf.Clamp01(Current.effectsVolume);
            Current.lookSensitivity = Mathf.Clamp(Current.lookSensitivity, 0.2f, 3f);
            Current.qualityLevel = Mathf.Clamp(Current.qualityLevel, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            Current.targetFrameRate = Current.targetFrameRate == 30 ? 30 : 60;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current));
            PlayerPrefs.Save();
            Apply();
        }

        public static void Apply()
        {
            if (Current == null) Current = new GameSettingsData();
            AudioListener.volume = Mathf.Clamp01(Current.masterVolume);
            if (QualitySettings.names.Length > 0)
                QualitySettings.SetQualityLevel(Mathf.Clamp(Current.qualityLevel, 0, QualitySettings.names.Length - 1), true);
            Application.targetFrameRate = Current.targetFrameRate == 30 ? 30 : 60;
        }
    }
}