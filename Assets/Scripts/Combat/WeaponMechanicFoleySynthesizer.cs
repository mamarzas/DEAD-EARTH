using System;

namespace DeadEarth.Combat
{
    /// <summary>
    /// Platform-independent deterministic procedural mechanical Foley source.
    /// Produces bounded mono PCM which Unity wraps in AudioClip at the active device rate.
    /// </summary>
    public static class WeaponMechanicFoleySynthesizer
    {
        public const int MinimumSampleRate = 22050;
        public const int MaximumSampleRate = 96000;
        public const float PeakTarget = 0.70f;

        public static float DurationSeconds(WeaponMechanicCue cue)
        {
            switch (cue)
            {
                case WeaponMechanicCue.MagazineRemove: return 0.155f;
                case WeaponMechanicCue.MagazineSeat: return 0.112f;
                case WeaponMechanicCue.BoltRear: return 0.128f;
                case WeaponMechanicCue.BoltReturn: return 0.092f;
                case WeaponMechanicCue.BoltFireRear: return 0.052f;
                case WeaponMechanicCue.BoltFireReturn: return 0.044f;
                default: return 0.078f;
            }
        }

        public static float[] Generate(
            string weaponId,
            WeaponMechanicCue cue,
            int requestedSampleRate,
            out int sampleRate,
            out float duration)
        {
            weaponId = weaponId ?? string.Empty;
            sampleRate = Clamp(requestedSampleRate, MinimumSampleRate, MaximumSampleRate);
            duration = DurationSeconds(cue);

            int sampleCount = Math.Max(64, (int)Math.Ceiling(duration * sampleRate));
            float[] samples = new float[sampleCount];
            uint random = StableSeed(weaponId + ":" + cue);
            float baseHz = WeaponResonance(weaponId);
            float eventOffset = EventResonanceOffset(cue);

            float f1 = Clamp(baseHz + eventOffset, 110f, sampleRate * 0.20f);
            float f2 = Math.Min(sampleRate * 0.22f, f1 * 1.57f);
            float f3 = Math.Min(sampleRate * 0.24f, f1 * 2.31f);
            float tau1 = cue == WeaponMechanicCue.MagazineRemove ? 0.052f :
                cue == WeaponMechanicCue.BoltFireRear ? 0.013f :
                cue == WeaponMechanicCue.BoltFireReturn ? 0.010f : 0.031f;
            float tau2 = cue == WeaponMechanicCue.MagazineSeat ? 0.026f :
                cue == WeaponMechanicCue.BoltFireRear ? 0.008f :
                cue == WeaponMechanicCue.BoltFireReturn ? 0.007f : 0.019f;
            float tau3 = cue == WeaponMechanicCue.BoltFireRear ||
                cue == WeaponMechanicCue.BoltFireReturn ? 0.005f : 0.012f;
            float noiseAlpha = Clamp01((float)(1d -
                Math.Exp(-2d * Math.PI * 4200d / sampleRate)));
            float lowNoise = 0f;
            float previousInput = 0f;
            float previousOutput = 0f;
            const float dcPole = 0.995f;
            float peak = 0f;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleRate;
                float noise = NextNoise(ref random);
                lowNoise += noiseAlpha * (noise - lowNoise);
                float highNoise = noise - lowNoise;

                float modal =
                    0.34f * (float)Math.Sin(2d * Math.PI * f1 * t) * (float)Math.Exp(-t / tau1) +
                    0.20f * (float)Math.Sin(2d * Math.PI * f2 * t + 0.31d) * (float)Math.Exp(-t / tau2) +
                    0.10f * (float)Math.Sin(2d * Math.PI * f3 * t + 0.77d) * (float)Math.Exp(-t / tau3);

                float friction = cue == WeaponMechanicCue.MagazineRemove
                    ? highNoise * 0.18f * (float)Math.Exp(-t / 0.075f)
                    : cue == WeaponMechanicCue.MagazineSeat
                        ? (lowNoise * 0.12f + highNoise * 0.10f) * (float)Math.Exp(-t / 0.045f)
                    : cue == WeaponMechanicCue.BoltFireRear
                        ? highNoise * 0.16f * (float)Math.Exp(-t / 0.014f)
                    : cue == WeaponMechanicCue.BoltFireReturn
                        ? highNoise * 0.13f * (float)Math.Exp(-t / 0.011f)
                        : highNoise * 0.08f * (float)Math.Exp(-t / 0.018f);

                float contact = ContactEnvelope(t, cue) *
                    (0.62f * NextNoise(ref random) +
                     0.38f * (float)Math.Sin(2d * Math.PI * (f1 * 1.18f) * t));

                float attack = Clamp01(t / 0.00055f);
                float tail = Clamp01((duration - t) / 0.008f);
                float signal = (modal + friction + contact) * attack * tail;

                // One-pole DC blocker removes deterministic-noise and asymmetric-envelope bias.
                float output = signal - previousInput + dcPole * previousOutput;
                previousInput = signal;
                previousOutput = output;
                samples[i] = output;
                peak = Math.Max(peak, Math.Abs(output));
            }

            float normalization = peak > 0.00001f ? PeakTarget / peak : 1f;
            for (int i = 0; i < samples.Length; i++)
                samples[i] = Clamp(samples[i] * normalization, -PeakTarget, PeakTarget);

            return samples;
        }

        private static float ContactEnvelope(float time, WeaponMechanicCue cue)
        {
            float first = (float)Math.Exp(-Math.Pow((time - 0.0015d) / 0.0012d, 2d));
            switch (cue)
            {
                case WeaponMechanicCue.MagazineLatch:
                    return first;
                case WeaponMechanicCue.MagazineRemove:
                    return 0.34f * first +
                        0.65f * (float)Math.Exp(-Math.Pow((time - 0.048d) / 0.0045d, 2d));
                case WeaponMechanicCue.MagazineSeat:
                    return 0.50f * first +
                        0.78f * (float)Math.Exp(-Math.Pow((time - 0.033d) / 0.0028d, 2d));
                case WeaponMechanicCue.BoltRear:
                    return 0.75f * first +
                        0.30f * (float)Math.Exp(-Math.Pow((time - 0.052d) / 0.003d, 2d));
                case WeaponMechanicCue.BoltFireRear:
                    return 0.90f * first +
                        0.42f * (float)Math.Exp(-Math.Pow((time - 0.010d) / 0.0020d, 2d));
                case WeaponMechanicCue.BoltFireReturn:
                    return 0.82f * first +
                        0.36f * (float)Math.Exp(-Math.Pow((time - 0.008d) / 0.0017d, 2d));
                default:
                    return first;
            }
        }

        private static float EventResonanceOffset(WeaponMechanicCue cue)
        {
            switch (cue)
            {
                case WeaponMechanicCue.MagazineLatch: return 430f;
                case WeaponMechanicCue.MagazineRemove: return 120f;
                case WeaponMechanicCue.MagazineSeat: return 260f;
                case WeaponMechanicCue.BoltRear: return 570f;
                case WeaponMechanicCue.BoltReturn: return 760f;
                case WeaponMechanicCue.BoltFireRear: return 920f;
                case WeaponMechanicCue.BoltFireReturn: return 1180f;
                default: return 0f;
            }
        }

        private static float WeaponResonance(string weaponId)
        {
            switch (weaponId)
            {
                case "K9": return 690f;
                case "AR4": return 540f;
                case "SentinelAR": return 625f;
                case "ViperSMG": return 505f;
                case "Breach12": return 410f;
                case "Longwatch": return 585f;
                default: return 560f;
            }
        }

        private static uint StableSeed(string value)
        {
            uint hash = 2166136261u;
            unchecked
            {
                for (int i = 0; i < value.Length; i++)
                {
                    hash ^= value[i];
                    hash *= 16777619u;
                }
            }
            return hash == 0u ? 0x9E3779B9u : hash;
        }

        private static float NextNoise(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state / 2147483648f) - 1f;
        }

        private static float Clamp01(float value) =>
            Clamp(value, 0f, 1f);

        private static float Clamp(float value, float minimum, float maximum)
        {
            if (float.IsNaN(value)) return minimum;
            if (value <= minimum) return minimum;
            if (value >= maximum) return maximum;
            return value;
        }

        private static int Clamp(int value, int minimum, int maximum)
        {
            if (value < minimum) return minimum;
            if (value > maximum) return maximum;
            return value;
        }
    }
}
