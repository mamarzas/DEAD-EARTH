using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.Combat
{
    /// <summary>Unity AudioClip/cache adapter for the pure production Foley synthesizer.</summary>
    public static class WeaponMechanicsAudioBank
    {
        private static readonly Dictionary<string, AudioClip> Cache =
            new Dictionary<string, AudioClip>(StringComparer.Ordinal);

        public static AudioClip GetClip(string weaponId, WeaponMechanicCue cue)
        {
            if (string.IsNullOrWhiteSpace(weaponId)) return null;

            int requestedRate = AudioSettings.outputSampleRate;
            int sampleRate = Mathf.Clamp(requestedRate,
                WeaponMechanicFoleySynthesizer.MinimumSampleRate,
                WeaponMechanicFoleySynthesizer.MaximumSampleRate);
            string key = weaponId + "_" + cue + "_" + sampleRate;
            if (Cache.TryGetValue(key, out AudioClip cached) && cached) return cached;

            float[] samples = WeaponMechanicFoleySynthesizer.Generate(
                weaponId, cue, sampleRate, out int actualRate, out float duration);
            AudioClip clip = AudioClip.Create(
                "DE_Wpn_" + weaponId + "_" + cue,
                samples.Length,
                1,
                actualRate,
                false);

            if (!clip || !clip.SetData(samples, 0))
            {
                if (clip) UnityEngine.Object.Destroy(clip);
                return null;
            }

            Cache[key] = clip;
            return clip;
        }
    }
}
