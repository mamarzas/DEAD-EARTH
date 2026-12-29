using System;

namespace UnityEngine
{
    // Test-only subset needed by the exact production NaisTemporalMath source.
    // These stubs are isolated under Tools and never enter a Unity player build.
    public static class Mathf
    {
        public static float Abs(float value) => MathF.Abs(value);
        public static float Floor(float value) => MathF.Floor(value);
        public static float Round(float value) =>
            (float)Math.Round(value, MidpointRounding.ToEven);

        public static float Repeat(float value, float length)
        {
            if (length <= 0f || float.IsNaN(value) || float.IsInfinity(value))
                return 0f;

            float repeated = value - MathF.Floor(value / length) * length;
            return Clamp(repeated, 0f, length);
        }

        public static float Max(float a, float b) => a > b ? a : b;

        public static float Clamp(float value, float minimum, float maximum)
        {
            if (value < minimum) return minimum;
            if (value > maximum) return maximum;
            return value;
        }

        public static float Clamp01(float value) => Clamp(value, 0f, 1f);
    }
}
