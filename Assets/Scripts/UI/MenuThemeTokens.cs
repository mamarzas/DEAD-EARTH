using UnityEngine;

namespace DeadEarth.UI
{
    /// <summary>
    /// Approved DEAD-EARTH field-console palette and small layout primitives.
    /// Keep these values centralized so title, settings and menu atmosphere cannot drift.
    /// </summary>
    public static class MenuThemeTokens
    {
        public static readonly Color32 Ink = new Color32(16, 27, 34, 255);
        public static readonly Color32 Panel = new Color32(22, 36, 42, 255);
        public static readonly Color32 Slate = new Color32(41, 56, 61, 255);
        public static readonly Color32 Olive = new Color32(89, 99, 77, 255);
        public static readonly Color32 Canvas = new Color32(154, 150, 127, 255);
        public static readonly Color32 Bone = new Color32(229, 224, 210, 255);
        public static readonly Color32 RescueOrange = new Color32(216, 121, 66, 255);
        public static readonly Color32 Threat = new Color32(198, 91, 77, 255);
        public static readonly Color32 Signal = new Color32(120, 169, 164, 255);

        public const float BaseSpacing = 8f;
        public const float ControlRadius = 6f;
        public const float IconGrid = 24f;
        public const float IconStroke = 2f;

        public static Color WithAlpha(Color32 value, float alpha)
        {
            Color result = value;
            result.a = Mathf.Clamp01(alpha);
            return result;
        }

        public static float ContrastRatio(Color32 first, Color32 second)
        {
            float a = RelativeLuminance(first);
            float b = RelativeLuminance(second);
            float lighter = Mathf.Max(a, b);
            float darker = Mathf.Min(a, b);
            return (lighter + 0.05f) / (darker + 0.05f);
        }

        private static float RelativeLuminance(Color32 value)
        {
            float red = Linearize(value.r / 255f);
            float green = Linearize(value.g / 255f);
            float blue = Linearize(value.b / 255f);
            return 0.2126f * red + 0.7152f * green + 0.0722f * blue;
        }

        private static float Linearize(float value)
        {
            return value <= 0.04045f
                ? value / 12.92f
                : Mathf.Pow((value + 0.055f) / 1.055f, 2.4f);
        }
    }
}