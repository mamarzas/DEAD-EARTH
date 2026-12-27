using UnityEngine;

namespace DeadEarth.World
{
    /// <summary>
    /// Deterministic, offline utility policy for Red Bay's environmental director.
    /// It selects atmosphere profiles from observed zone, world time and authored
    /// narrative pressure; it never reads hidden mission truth or writes campaign state.
    /// </summary>
    public enum RedBayEnvironmentalZone
    {
        Coast = 0,
        Forest = 1,
        Outpost = 2,
        River = 3,
        Cave = 4,
        Ridge = 5
    }

    public enum RedBayWeatherPattern
    {
        CoastalOvercast = 0,
        SeaMist = 1,
        ForestDrizzle = 2,
        ValleyFog = 3,
        PostStorm = 4
    }

    public static class RedBayEnvironmentalPolicy
    {
        private const int PatternCount = 5;

        /// <summary>
        /// Scores a candidate weather pattern. All inputs are normalized and finite-safe.
        /// The small deterministic tie-breaker prevents platform-dependent random drift.
        /// </summary>
        public static float EvaluateUtility(
            RedBayWeatherPattern candidate,
            RedBayEnvironmentalZone zone,
            float timeOfDay,
            float narrativePressure,
            float surfaceWetness,
            RedBayWeatherPattern currentPattern,
            int deterministicSeed)
        {
            int pattern = Mathf.Clamp((int)candidate, 0, PatternCount - 1);
            int safeZone = Mathf.Clamp((int)zone, 0, 5);
            float time = Safe01(timeOfDay);
            float pressure = Safe01(narrativePressure);
            float wetness = Safe01(surfaceWetness);

            float[,] zoneAffinity =
            {
                { .88f, .34f, .22f, .18f, .44f, .36f },
                { .94f, .30f, .18f, .36f, .70f, .16f },
                { .30f, .98f, .66f, .24f, .18f, .34f },
                { .22f, .38f, .28f, .98f, .72f, .46f },
                { .48f, .70f, .88f, .40f, .22f, .74f }
            };

            float score = zoneAffinity[pattern, safeZone];

            // Coastal mist is strongest around dawn and late evening. Deep valley fog
            // also gains utility at low solar elevation; the score remains continuous.
            float daylight = Mathf.Clamp01(
                Mathf.Sin((time - .25f) * Mathf.PI * 2f) * .5f + .5f);
            float lowSun = 1f - daylight;
            if (candidate == RedBayWeatherPattern.SeaMist)
                score += lowSun * .18f;
            else if (candidate == RedBayWeatherPattern.ValleyFog)
                score += lowSun * .12f;
            else if (candidate == RedBayWeatherPattern.ForestDrizzle)
                score += (1f - lowSun) * .05f;

            // Narrative pressure raises the probability of a passing rain band or
            // post-storm exposure, but never changes gameplay or spawns an encounter.
            if (candidate == RedBayWeatherPattern.ForestDrizzle)
                score += pressure * .22f;
            else if (candidate == RedBayWeatherPattern.PostStorm)
                score += pressure * .18f;
            else if (candidate == RedBayWeatherPattern.SeaMist)
                score -= pressure * .05f;

            // Avoid implausible repeated rain when the soil is already saturated.
            if (candidate == RedBayWeatherPattern.ForestDrizzle)
                score -= wetness * .11f;
            else if (candidate == RedBayWeatherPattern.PostStorm)
                score += wetness * .10f;

            if (candidate == currentPattern)
                score += .16f; // preference for continuity; transition hysteresis is separate.

            uint hash = Hash((uint)deterministicSeed, (uint)pattern, (uint)safeZone);
            float jitter = (hash & 0xFFFFu) / 65535f;
            score += jitter * .0125f;
            return IsFinite(score) ? Mathf.Clamp(score, 0f, 1.5f) : 0f;
        }

        public static RedBayWeatherPattern SelectBest(
            RedBayEnvironmentalZone zone,
            float timeOfDay,
            float narrativePressure,
            float surfaceWetness,
            RedBayWeatherPattern currentPattern,
            int deterministicSeed)
        {
            RedBayWeatherPattern best = currentPattern;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < PatternCount; i++)
            {
                RedBayWeatherPattern candidate = (RedBayWeatherPattern)i;
                float score = EvaluateUtility(candidate, zone, timeOfDay,
                    narrativePressure, surfaceWetness, currentPattern,
                    deterministicSeed + i * 7919);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }
            return best;
        }

        /// <summary>
        /// Fair, bounded enemy sight attenuation from the atmosphere the player can
        /// also see. Fog and rain reduce acquisition range; neither changes target
        /// position, bypasses cover, nor grants guards information they did not see.
        /// </summary>
        public static float EvaluateVisibilityMultiplier(
            float fogDensity,
            float rain01,
            RedBayEnvironmentalZone zone)
        {
            float fog = !IsFinite(fogDensity)
                ? 0f
                : Mathf.Clamp(fogDensity, 0f, .03f);
            float rain = Safe01(rain01);
            float fog01 = Mathf.Clamp01(Mathf.InverseLerp(.0025f, .0105f, fog));
            float loss = fog01 * .25f + rain * .13f;

            // Cave sight is already geometrically constrained; avoid stacking a
            // large artificial penalty over the physical obstruction of the tunnel.
            if (zone == RedBayEnvironmentalZone.Cave)
                loss *= .65f;
            else if (zone == RedBayEnvironmentalZone.Ridge)
                loss *= .72f;

            return Mathf.Clamp(1f - loss, .62f, 1f);
        }

        public static float Sanitize01(float value) => Safe01(value);

        private static float Safe01(float value)
        {
            return !IsFinite(value) ? 0f : Mathf.Clamp01(value);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static uint Hash(uint a, uint b, uint c)
        {
            unchecked
            {
                uint h = a * 0x8da6b343u ^ b * 0xd8163841u ^ c * 0xcb1ab31fu;
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                h *= 0x846ca68bu;
                h ^= h >> 16;
                return h;
            }
        }
    }
}