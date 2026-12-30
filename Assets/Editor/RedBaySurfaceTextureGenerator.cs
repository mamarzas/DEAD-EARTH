#if UNITY_EDITOR
using System;
using UnityEngine;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Deterministic, mathematically tileable PBR texture synthesis for the Red Bay biome
    /// and architecture libraries. Uses periodic value-noise fields rather than non-periodic
    /// image noise, and derives tangent-space normals from a wrapped height field.
    /// </summary>
    internal static class RedBaySurfaceTextureGenerator
    {
        internal sealed class SurfaceMaps
        {
            public int Size;
            public Color32[] BaseColor;
            public Color32[] Normal;
            public Color32[] Mask;
            public Color32[] AmbientOcclusion;
            public float MaxSeamRatio;
        }

        private struct StyleProfile
        {
            public Color Secondary;
            public float ColorVariation;
            public float WetResponse;
            public float Corrosion;
            public float ReliefScale;
            public float Grain;
            public float PoreStrength;
            public float SaltDeposit;
            public float Biofilm;
        }

        internal static SurfaceMaps Generate(
            string styleKey,
            Color tint,
            float metallic,
            float smoothness,
            int seed,
            float relief,
            int size)
        {
            if (string.IsNullOrEmpty(styleKey))
                throw new ArgumentException("A deterministic Red Bay surface style key is required.", nameof(styleKey));
            if (size < 16 || (size & (size - 1)) != 0)
                throw new ArgumentOutOfRangeException(nameof(size), "Texture resolution must be a power of two and at least 16.");
            if (!IsFinite(metallic) || !IsFinite(smoothness) || !IsFinite(relief))
                throw new ArgumentException("PBR inputs must be finite.");
            metallic = Mathf.Clamp01(metallic);
            smoothness = Mathf.Clamp01(smoothness);
            relief = Mathf.Clamp(relief, 0f, 2f);

            StyleProfile profile = ResolveProfile(styleKey, tint);
            int total = checked(size * size);
            var maps = new SurfaceMaps
            {
                Size = size,
                BaseColor = new Color32[total],
                Normal = new Color32[total],
                Mask = new Color32[total],
                AmbientOcclusion = new Color32[total]
            };
            var heights = new float[total];
            var poreValues = new float[total];
            var occlusion = new float[total];
            var metalValues = new float[total];
            var smoothValues = new float[total];

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float v = (y + 0.5f) / size;

                // Domain warping remains periodic because both the warp field and the
                // warped sampling coordinates wrap on the unit torus.
                float warpX = (Fbm(u, v, 3, 5, 2, seed + 101) - 0.5f) * 0.035f;
                float warpY = (Fbm(u, v, 5, 3, 2, seed + 109) - 0.5f) * 0.035f;
                float wu = Repeat01(u + warpX);
                float wv = Repeat01(v + warpY);

                float broad = Fbm(wu, wv, 4, 3, 3, seed + 11);
                float medium = Fbm(wu, wv, 13, 9, 3, seed + 23);
                float fine = Fbm(wu, wv, 61, 53, 2, seed + 37);
                float pores = ValueNoise(wu, wv, 139, 127, seed + 47);
                float weather = Fbm(wu, wv, 7, 6, 2, seed + 59);
                float streak = ValueNoise(wu, wv, 11, 117, seed + 71);
                float weave = 0.5f + 0.5f *
                    Mathf.Sin(2f * Mathf.PI * 96f * u) *
                    Mathf.Sin(2f * Mathf.PI * 96f * v);

                float grain = Mathf.Lerp(fine, streak, profile.Grain);
                float pit = Mathf.SmoothStep(0.69f, 0.91f, pores) * profile.PoreStrength;
                float saltBloom = Mathf.SmoothStep(0.60f, 0.83f,
                    broad * 0.62f + weather * 0.38f);
                float rustCoverage = Mathf.SmoothStep(0.48f, 0.79f,
                    broad * 0.58f + medium * 0.42f) * profile.Corrosion;
                float damp = Mathf.SmoothStep(0.44f, 0.78f,
                    weather * 0.55f + medium * 0.45f) * profile.WetResponse;
                // Caspian shoreline chemistry: salt crystallizes on exposed drying faces;
                // river biofilm is biased toward persistent moisture. All fields are periodic.
                float saltDeposit = Mathf.SmoothStep(0.58f, 0.84f,
                    broad * 0.57f + weather * 0.43f) * profile.SaltDeposit * (1f - damp * 0.72f);
                float biofilm = Mathf.SmoothStep(0.42f, 0.76f,
                    weather * 0.64f + medium * 0.36f) * profile.Biofilm;
                poreValues[y * size + x] = pores;

                float microVariation = (broad - 0.5f) * 0.24f +
                                       (medium - 0.5f) * 0.15f +
                                       (grain - 0.5f) * 0.075f +
                                       (weave - 0.5f) * 0.025f;
                Color varied = Color.Lerp(tint, profile.Secondary,
                    Mathf.Clamp01(saltBloom * profile.ColorVariation));
                float value = Mathf.Clamp(0.91f + microVariation - pit * 0.13f, 0.58f, 1.18f);
                varied *= value * (1f - damp * 0.20f);
                if (profile.Corrosion > 0.01f)
                {
                    Color oxide = new Color(0.31f, 0.16f, 0.095f, 1f);
                    varied = Color.Lerp(varied, oxide, rustCoverage * 0.48f);
                }
                // Pale mineral efflorescence and darker olive river biofilm.
                varied = Color.Lerp(varied, new Color(0.70f, 0.67f, 0.57f, 1f), saltDeposit * 0.46f);
                varied = Color.Lerp(varied, new Color(0.12f, 0.18f, 0.105f, 1f), biofilm * 0.42f);
                maps.BaseColor[y * size + x] = ToColor32(varied);

                float height = Mathf.Clamp01(
                    0.50f +
                    (broad - 0.5f) * 0.44f +
                    (medium - 0.5f) * 0.31f +
                    (fine - 0.5f) * 0.14f +
                    (grain - 0.5f) * 0.08f -
                    pit * 0.07f + saltDeposit * 0.025f + biofilm * 0.012f);
                heights[y * size + x] = height;

                float metal = metallic * (1f - rustCoverage * 0.82f);
                metalValues[y * size + x] = Mathf.Clamp01(metal);
                smoothValues[y * size + x] = Mathf.Clamp01(
                    smoothness + damp * 0.38f - rustCoverage * 0.24f -
                    pit * 0.08f - saltDeposit * 0.055f + biofilm * 0.045f +
                    (fine - 0.5f) * 0.025f);
            }

            // Curvature/cavity estimate from a 4-neighbour wrapped stencil. It is
            // deliberately bounded: AO enriches contact and crevices without baking
            // broad lighting or directional shadows into the albedo.
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;
                int left = y * size + Wrap(x - 1, size);
                int right = y * size + Wrap(x + 1, size);
                int down = Wrap(y - 1, size) * size + x;
                int up = Wrap(y + 1, size) * size + x;
                float localMean = (heights[left] + heights[right] + heights[down] + heights[up]) * 0.25f;
                float cavity = Mathf.Clamp01((localMean - heights[i]) * 2.8f);
                float poreCavity = Mathf.Clamp01((0.58f - poreValues[i]) * 1.6f);
                float ao = Mathf.Clamp01(0.985f - cavity * 0.34f -
                    poreCavity * profile.PoreStrength * 0.11f);
                occlusion[i] = ao;
            }

            // Central differences use wrapped neighbours, so the normal field does
            // not develop a false lighting seam at the UV boundary.
            float normalScale = relief * profile.ReliefScale;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;
                int left = y * size + Wrap(x - 1, size);
                int right = y * size + Wrap(x + 1, size);
                int down = Wrap(y - 1, size) * size + x;
                int up = Wrap(y + 1, size) * size + x;
                float dx = (heights[right] - heights[left]) * normalScale;
                float dy = (heights[up] - heights[down]) * normalScale;
                Vector3 normal = new Vector3(-dx, -dy, 1f).normalized;
                maps.Normal[i] = new Color32(
                    ToByte(normal.x * 0.5f + 0.5f),
                    ToByte(normal.y * 0.5f + 0.5f),
                    ToByte(normal.z * 0.5f + 0.5f),
                    255);

                byte metalByte = ToByte(metalValues[i]);
                byte aoByte = ToByte(occlusion[i]);
                byte heightByte = ToByte(heights[i]);
                byte smoothByte = ToByte(smoothValues[i]);
                maps.Mask[i] = new Color32(metalByte, aoByte, heightByte, smoothByte);
                maps.AmbientOcclusion[i] = new Color32(aoByte, aoByte, aoByte, 255);
            }

            maps.MaxSeamRatio = Mathf.Max(
                MeasureSeamRatio(maps.BaseColor, size),
                MeasureSeamRatio(maps.Normal, size),
                MeasureSeamRatio(maps.Mask, size));
            return maps;
        }

        private static StyleProfile ResolveProfile(string key, Color tint)
        {
            string lower = key.ToLowerInvariant();
            if (lower.Contains("steel") || lower.Contains("oxide"))
                return new StyleProfile
                {
                    Secondary = new Color(0.38f, 0.30f, 0.22f, 1f),
                    ColorVariation = 0.58f, WetResponse = 0.42f, Corrosion = 1f,
                    ReliefScale = 17f, Grain = 0.62f, PoreStrength = 0.55f
                };
            if (lower.Contains("timber") || lower.Contains("wood") || lower.Contains("plank"))
                return new StyleProfile
                {
                    Secondary = new Color(0.15f, 0.115f, 0.075f, 1f),
                    ColorVariation = 0.50f, WetResponse = 0.72f, Corrosion = 0f,
                    ReliefScale = 18f, Grain = 0.86f, PoreStrength = 0.30f
                };
            if (lower.Contains("canvas") || lower.Contains("rope") || lower.Contains("hemp"))
                return new StyleProfile
                {
                    Secondary = new Color(0.19f, 0.18f, 0.13f, 1f),
                    ColorVariation = 0.34f, WetResponse = 0.62f, Corrosion = 0f,
                    ReliefScale = 12f, Grain = 0.58f, PoreStrength = 0.22f
                };
            if (lower.Contains("saltcrust") || lower.Contains("efflorescence"))
                return new StyleProfile
                {
                    Secondary = new Color(0.70f, 0.66f, 0.55f, 1f),
                    ColorVariation = 0.55f, WetResponse = 0.30f, Corrosion = 0f,
                    ReliefScale = 21f, Grain = 0.34f, PoreStrength = 0.88f,
                    SaltDeposit = 0.86f, Biofilm = 0f
                };
            if (lower.Contains("biofilm") || lower.Contains("riverstone"))
                return new StyleProfile
                {
                    Secondary = new Color(0.22f, 0.27f, 0.21f, 1f),
                    ColorVariation = 0.48f, WetResponse = 0.92f, Corrosion = 0f,
                    ReliefScale = 15f, Grain = 0.24f, PoreStrength = 0.64f,
                    SaltDeposit = 0.04f, Biofilm = 0.78f
                };
            if (lower.Contains("wetsilt") || lower.Contains("caspiansilt"))
                return new StyleProfile
                {
                    Secondary = new Color(0.13f, 0.145f, 0.105f, 1f),
                    ColorVariation = 0.57f, WetResponse = 0.96f, Corrosion = 0f,
                    ReliefScale = 18f, Grain = 0.72f, PoreStrength = 0.62f,
                    SaltDeposit = 0f, Biofilm = 0.12f
                };
            if (lower.Contains("glass"))
                return new StyleProfile
                {
                    Secondary = Color.Lerp(tint, Color.black, 0.12f),
                    ColorVariation = 0.12f, WetResponse = 0.24f, Corrosion = 0f,
                    ReliefScale = 3.5f, Grain = 0.08f, PoreStrength = 0.04f
                };
            if (lower.Contains("sand"))
                return new StyleProfile
                {
                    Secondary = new Color(0.30f, 0.235f, 0.16f, 1f),
                    ColorVariation = 0.40f, WetResponse = 0.90f, Corrosion = 0f,
                    ReliefScale = 12f, Grain = 0.34f, PoreStrength = 0.22f
                };
            if (lower.Contains("plaster") || lower.Contains("concrete"))
                return new StyleProfile
                {
                    Secondary = new Color(0.66f, 0.64f, 0.57f, 1f),
                    ColorVariation = 0.38f, WetResponse = 0.42f, Corrosion = 0f,
                    ReliefScale = 15f, Grain = 0.15f, PoreStrength = 0.66f
                };
            if (lower.Contains("terracotta") || lower.Contains("tile"))
                return new StyleProfile
                {
                    Secondary = new Color(0.22f, 0.105f, 0.065f, 1f),
                    ColorVariation = 0.28f, WetResponse = 0.24f, Corrosion = 0f,
                    ReliefScale = 18f, Grain = 0.24f, PoreStrength = 0.42f
                };
            if (lower.Contains("pebble") || lower.Contains("limestone"))
                return new StyleProfile
                {
                    Secondary = new Color(0.24f, 0.225f, 0.19f, 1f),
                    ColorVariation = 0.50f, WetResponse = 0.36f, Corrosion = 0f,
                    ReliefScale = 16f, Grain = 0.18f, PoreStrength = 0.72f
                };
            if (lower.Contains("grass") || lower.Contains("soil"))
                return new StyleProfile
                {
                    Secondary = new Color(0.12f, 0.145f, 0.095f, 1f),
                    ColorVariation = 0.42f, WetResponse = 0.58f, Corrosion = 0f,
                    ReliefScale = 13f, Grain = 0.40f, PoreStrength = 0.26f
                };
            return new StyleProfile
            {
                Secondary = Color.Lerp(tint, Color.black, 0.24f),
                ColorVariation = 0.30f, WetResponse = 0.28f, Corrosion = 0f,
                ReliefScale = 12f, Grain = 0.20f, PoreStrength = 0.18f
            };
        }

        private static float Fbm(float u, float v, int periodX, int periodY, int octaves, int seed)
        {
            float sum = 0f;
            float amplitude = 1f;
            float amplitudeSum = 0f;
            for (int octave = 0; octave < octaves; octave++)
            {
                sum += ValueNoise(u, v, periodX << octave, periodY << octave, seed + octave * 7919) * amplitude;
                amplitudeSum += amplitude;
                amplitude *= 0.5f;
            }
            return sum / Mathf.Max(amplitudeSum, 0.0001f);
        }

        private static float ValueNoise(float u, float v, int periodX, int periodY, int seed)
        {
            float px = Repeat01(u) * periodX;
            float py = Repeat01(v) * periodY;
            int x0 = Mathf.FloorToInt(px);
            int y0 = Mathf.FloorToInt(py);
            float tx = Fade(px - x0);
            float ty = Fade(py - y0);
            float a = Hash01(Wrap(x0, periodX), Wrap(y0, periodY), seed);
            float b = Hash01(Wrap(x0 + 1, periodX), Wrap(y0, periodY), seed);
            float c = Hash01(Wrap(x0, periodX), Wrap(y0 + 1, periodY), seed);
            float d = Hash01(Wrap(x0 + 1, periodX), Wrap(y0 + 1, periodY), seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        // Quintic interpolation: 6t^5 - 15t^4 + 10t^3. First and second
        // derivatives vanish at cell boundaries, reducing visible lattice transitions.
        private static float Fade(float t)
        {
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        private static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 0x8da6b343u ^
                         (uint)y * 0xd8163841u ^
                         (uint)seed * 0xcb1ab31fu;
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                h *= 0x846ca68bu;
                h ^= h >> 16;
                return (h & 0x00ffffffu) / 16777215f;
            }
        }

        private static int Wrap(int value, int period)
        {
            int result = value % period;
            return result < 0 ? result + period : result;
        }

        private static float Repeat01(float value)
        {
            return value - Mathf.Floor(value);
        }

        private static float MeasureSeamRatio(Color32[] pixels, int size)
        {
            double edge = 0.0;
            double interior = 0.0;
            long edgeCount = 0;
            long interiorCount = 0;
            for (int y = 0; y < size; y++)
            {
                edge += PixelDelta(pixels[y * size], pixels[y * size + size - 1]);
                edgeCount++;
                for (int x = 1; x < size; x++)
                {
                    interior += PixelDelta(pixels[y * size + x], pixels[y * size + x - 1]);
                    interiorCount++;
                }
            }
            for (int x = 0; x < size; x++)
            {
                edge += PixelDelta(pixels[x], pixels[(size - 1) * size + x]);
                edgeCount++;
                for (int y = 1; y < size; y++)
                {
                    interior += PixelDelta(pixels[y * size + x], pixels[(y - 1) * size + x]);
                    interiorCount++;
                }
            }
            double meanEdge = edge / Math.Max(1L, edgeCount);
            double meanInterior = interior / Math.Max(1L, interiorCount);
            return (float)(meanEdge / Math.Max(meanInterior, 0.001));
        }

        private static float PixelDelta(Color32 a, Color32 b)
        {
            return (Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) +
                    Mathf.Abs(a.b - b.b) + Mathf.Abs(a.a - b.a)) / (4f * 255f);
        }

        private static Color32 ToColor32(Color color)
        {
            return new Color32(ToByte(color.r), ToByte(color.g), ToByte(color.b), 255);
        }

        private static byte ToByte(float value)
        {
            return (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
#endif
