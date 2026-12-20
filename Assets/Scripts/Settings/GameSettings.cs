using UnityEngine;

namespace DeadEarth.Settings
{
    [System.Serializable]
    public sealed class LegacyGameSettingsData
    {
        public float masterVolume = 1f;
        public float musicVolume = 0.8f;
        public float effectsVolume = 1f;
        public float lookSensitivity = 1f;
        public bool invertLookY;
        public bool subtitles = true;
        public int qualityLevel = 1;
        public bool leftHanded, reducedMotion;
        public int targetFrameRate = 30;
        public string language = "en";
    }

    /// <summary>Local, offline settings. Corrupt or out-of-range preferences safely fall back to valid values.</summary>
    public static class GameSettings
    {
        private const string Key = "dead_earth_settings_v1";
        public static LegacyGameSettingsData Current { get; private set; } = new LegacyGameSettingsData();

        public static void Load()
        {
            string json = PlayerPrefs.GetString(Key, string.Empty);
            try
            {
                Current = string.IsNullOrWhiteSpace(json)
                    ? new LegacyGameSettingsData()
                    : JsonUtility.FromJson<LegacyGameSettingsData>(json) ?? new LegacyGameSettingsData();
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("Saved settings were invalid; defaults have been restored. " + exception.Message);
                Current = new LegacyGameSettingsData();
            }

            Sanitize();
            Apply();
        }

        public static void Save()
        {
            Sanitize();
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current));
            PlayerPrefs.Save();
            Apply();
        }

        public static void Apply()
        {
            Sanitize();
            AudioListener.volume = Current.masterVolume;
            if (QualitySettings.names.Length > 0)
                QualitySettings.SetQualityLevel(Current.qualityLevel, true);
            Application.targetFrameRate = Current.targetFrameRate;
        }

        private static void Sanitize()
        {
            if (Current == null) Current = new LegacyGameSettingsData();

            Current.masterVolume = ClampFinite(Current.masterVolume, 1f, 0f, 1f);
            Current.musicVolume = ClampFinite(Current.musicVolume, 0.8f, 0f, 1f);
            Current.effectsVolume = ClampFinite(Current.effectsVolume, 1f, 0f, 1f);
            Current.lookSensitivity = ClampFinite(Current.lookSensitivity, 1f, 0.2f, 3f);
            Current.qualityLevel = Mathf.Clamp(Current.qualityLevel, 0,
                Mathf.Max(0, QualitySettings.names.Length - 1));
            Current.targetFrameRate = Current.targetFrameRate == 30 ? 30 : 60;
            if (string.IsNullOrWhiteSpace(Current.language))
                Current.language = "fa";
            else
                Current.language = Current.language.Trim();
        }

        private static float ClampFinite(float value, float fallback, float minimum, float maximum)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) value = fallback;
            return Mathf.Clamp(value, minimum, maximum);
        }
    }
}