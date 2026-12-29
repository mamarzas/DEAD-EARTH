using System;

namespace UnityEngine
{
    // Test-only subset of Unity's value/math APIs used by the production motor controller.
    // These stubs live under Tools and are never compiled into the Unity player.
    public struct Vector3
    {
        public float x;
        public float y;
        public float z;

        public Vector3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public static Vector3 zero => new Vector3(0f, 0f, 0f);
        public static Vector3 right => new Vector3(1f, 0f, 0f);
    }

    public static class Mathf
    {
        public const float PI = 3.14159274f;

        public static float Clamp(float value, float minimum, float maximum)
        {
            if (value < minimum) return minimum;
            if (value > maximum) return maximum;
            return value;
        }

        public static float Clamp01(float value) => Clamp(value, 0f, 1f);
        public static float Max(float a, float b) => a > b ? a : b;
        public static float Abs(float value) => MathF.Abs(value);
        public static float Sin(float value) => MathF.Sin(value);
        public static float Exp(float value) => MathF.Exp(value);
        public static float Lerp(float a, float b, float t)
        {
            t = Clamp01(t);
            return a + (b - a) * t;
        }

        public static float InverseLerp(float a, float b, float value)
        {
            if (MathF.Abs(b - a) < 0.000001f) return 0f;
            return Clamp01((value - a) / (b - a));
        }
    }
}

namespace DeadEarth.Characters
{
    // Mirrors the production action enum values consumed by ActorNeuroMotorSystem.
    public enum ActorAction
    {
        Idle, Walk, Run, Crouch, Sit, Alert,
        Interact, Pickup, Carry, Jump, Fall, Land, Hit, Dead,
        Listen, Inspect, Search, Signal, Escort, Reflect,
        Aim, Fire, Reload, Swap
    }
}
