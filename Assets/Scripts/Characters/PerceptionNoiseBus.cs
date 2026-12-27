using System;
using UnityEngine;
using DeadEarth.Audio;

namespace DeadEarth.Characters
{
    /// <summary>
    /// The authoritative local acoustic stimulus channel. All emitters use this bus;
    /// combat-only compatibility APIs forward into it rather than creating a second route.
    /// </summary>
    public static class PerceptionNoiseBus
    {
        public struct Stimulus
        {
            public readonly Vector3 Position;
            public readonly float Radius;
            public readonly Transform Source;
            public readonly AcousticStimulusKind Kind;
            public readonly bool IsCombatNoise;

            public Stimulus(Vector3 position, float radius, Transform source, AcousticStimulusKind kind)
                : this(position, radius, source, kind, false)
            {
            }

            internal Stimulus(
                Vector3 position,
                float radius,
                Transform source,
                AcousticStimulusKind kind,
                bool isCombatNoise)
            {
                Position = position;
                Radius = Mathf.Max(0f, radius);
                Source = source;
                Kind = kind;
                IsCombatNoise = isCombatNoise;
            }
        }

        public static event Action<Stimulus> Emitted;

        public static void Emit(
            Vector3 position,
            float radius,
            Transform source,
            AcousticStimulusKind kind = AcousticStimulusKind.Generic)
        {
            Publish(position, radius, source, kind, false);
        }

        internal static void EmitCombat(
            Vector3 position,
            float radius,
            Transform source,
            AcousticStimulusKind kind)
        {
            Publish(position, radius, source, kind, true);
        }

        private static void Publish(
            Vector3 position,
            float radius,
            Transform source,
            AcousticStimulusKind kind,
            bool isCombatNoise)
        {
            if (!IsFinite(position.x) || !IsFinite(position.y) || !IsFinite(position.z) ||
                float.IsNaN(radius) || float.IsInfinity(radius) || radius <= 0f)
                return;

            // Keep every event inside the same finite, mobile-safe hearing budget.
            float safeRadius = Mathf.Clamp(radius, 0f, 150f);
            Emitted?.Invoke(new Stimulus(position, safeRadius, source, kind, isCombatNoise));
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
