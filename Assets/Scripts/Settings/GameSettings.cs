using UnityEngine;

namespace DeadEarth.Settings
{
    // Compatibility DTO used only to migrate the original PlayerPrefs payload.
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

    /// <summary>Compatibility facade. GameSettingsService is the sole runtime and persistence owner.</summary>
    public static class GameSettings
    {
        private static readonly GameSettingsData Fallback = new GameSettingsData();

        public static GameSettingsData Current =>
            GameSettingsService.Instance ? GameSettingsService.Instance.Current : Fallback;

        public static void Load()
        {
            if (GameSettingsService.Instance)
                GameSettingsService.Instance.ApplyRuntimeSettings();
        }

        public static void Save()
        {
            if (GameSettingsService.Instance)
                GameSettingsService.Instance.SaveAndApply();
        }

        public static void Apply()
        {
            if (GameSettingsService.Instance)
                GameSettingsService.Instance.ApplyRuntimeSettings();
        }
    }
}
