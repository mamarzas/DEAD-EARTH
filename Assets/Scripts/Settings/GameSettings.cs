using UnityEngine;

namespace DeadEarth.Settings
{
    [System.Serializable]
    public sealed class LegacyGameSettingsData
    {
        public float masterVolume = 1f;
        public float musicVolume = 0.8f;
        public float effectsVolume = 1f;
        public float ambientVolume = .68f;
        public float voiceVolume = .94f;
        public float lookSensitivity = 1f;
        public float adsSensitivity = .72f;
        public float verticalSensitivity = .74f;
        public float smoothing = .38f;
        public int subtitleSize = 1;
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
            Current = new LegacyGameSettingsData();
            if(!TryOverlay(PlayerPrefs.GetString(Key, string.Empty)))
            {
                Current=new LegacyGameSettingsData();
                TryOverlay(PlayerPrefs.GetString(Key+"_backup",string.Empty));
            }
            Apply();
        }

        private static bool TryOverlay(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                JsonUtility.FromJsonOverwrite(json,Current);
                return true;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("Saved settings were invalid; defaults have been restored. " + exception.Message);
                Current = new LegacyGameSettingsData();
                return false;
            }
        }

        public static void Save()
        {
            Sanitize();
            string json=JsonUtility.ToJson(Current);
            PlayerPrefs.SetString(Key,json);
            PlayerPrefs.SetString(Key+"_backup",json);
            PlayerPrefs.Save();
            Apply();
        }

        public static void Apply()
        {
            Sanitize();
            AudioListener.volume = Current.masterVolume;
            if (QualitySettings.names.Length > 0 && QualitySettings.GetQualityLevel()!=Current.qualityLevel)
                QualitySettings.SetQualityLevel(Current.qualityLevel, true);
            Application.targetFrameRate = Current.targetFrameRate;
        }

        private static void Sanitize()
        {
            if (Current == null) Current = new LegacyGameSettingsData();

            Current.masterVolume = ClampFinite(Current.masterVolume, 1f, 0f, 1f);
            Current.musicVolume = ClampFinite(Current.musicVolume, 0.8f, 0f, 1f);
            Current.effectsVolume = ClampFinite(Current.effectsVolume, 1f, 0f, 1f);
            Current.ambientVolume = ClampFinite(Current.ambientVolume,.68f,0,1);
            Current.voiceVolume = ClampFinite(Current.voiceVolume,.94f,0,1);
            Current.lookSensitivity = ClampFinite(Current.lookSensitivity, 1f, 0.2f, 3f);
            Current.adsSensitivity = ClampFinite(Current.adsSensitivity,.72f,.15f,2.5f);
            Current.verticalSensitivity = ClampFinite(Current.verticalSensitivity,.74f,.2f,1.4f);
            Current.smoothing = ClampFinite(Current.smoothing,.38f,0,1);
            Current.subtitleSize = Mathf.Clamp(Current.subtitleSize,0,2);
            Current.qualityLevel = Mathf.Clamp(Current.qualityLevel, 0,
                Mathf.Clamp(QualitySettings.names.Length - 1,0,2));
            Current.targetFrameRate = Current.targetFrameRate == 60 ? 60 : 30;
            Current.language = Current.language?.Trim()=="fa" ? "fa":"en";
        }

        private static float ClampFinite(float value, float fallback, float minimum, float maximum)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) value = fallback;
            return Mathf.Clamp(value, minimum, maximum);
        }
    }
}