#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Single entry point for the two checksum-pinned Chapter 01 audio packs already
    /// mapped by DEAD-EARTH runtime code: Red Bay interaction SFX and player physiology.
    /// Does not generate placeholder clips, rewrite the audio manifest, or modify scenes.
    /// </summary>
    public static class Chapter01AudioProductionInstaller
    {
        [MenuItem("DEAD-EARTH/Audio/Install Chapter 01 Audio Packs")]
        public static void InstallAvailablePacks()
        {
            bool proceed = EditorUtility.DisplayDialog(
                "Install Chapter 01 Audio Packs",
                "This downloads and validates two existing audio packages:\n\n" +
                "• 6 Red Bay one-shot gameplay SFX (48 kHz stereo PCM16 masters)\n" +
                "• 16 player physiology clips (48 kHz mono PCM24 source)\n\n" +
                "Existing non-matching audio is protected. Known procedural SFX fallbacks " +
                "may request a separate replacement confirmation.\n\n" +
                "Unity Editor network access is required.",
                "Install and Validate",
                "Cancel");

            if (!proceed) return;

            Debug.Log("[DEAD-EARTH Audio] Starting Red Bay generated SFX pack installer.");
            RedBayGeneratedSfxInstaller.Install();

            Debug.Log("[DEAD-EARTH Audio] Starting player physiology audio pack installer.");
            PhysiologicalAudioPackInstaller.Install();

            Debug.Log(
                "[DEAD-EARTH Audio] Both package installers have finished their own " +
                "structural checks or emitted their own failure reports. Run " +
                "'Validate Chapter 01 Audio Packs' and review the two JSON reports " +
                "before treating the import as complete.");
        }

        [MenuItem("DEAD-EARTH/Audio/Validate Chapter 01 Audio Packs")]
        public static void ValidateAvailablePacks()
        {
            Debug.Log("[DEAD-EARTH Audio] Validating Red Bay generated SFX pack.");
            RedBayGeneratedSfxInstaller.ValidateOnly();

            Debug.Log("[DEAD-EARTH Audio] Validating player physiology audio pack.");
            PhysiologicalAudioPackInstaller.ValidateOnly();
        }
    }
}
#endif
