using System;
using UnityEngine;
using DeadEarth.Audio;

namespace DeadEarth.Characters
{
    /// <summary>Validated local sound stimuli; listeners still evaluate range, occlusion and masking independently.</summary>
    public static class PerceptionNoiseBus
    {
        public struct Stimulus
        {
            public readonly Vector3 Position;
            public readonly float Radius;
            public readonly Transform Source;
            public readonly AcousticStimulusKind Kind;

            public Stimulus(Vector3 position, float radius, Transform source, AcousticStimulusKind kind)
            {
                Position = position;
                Radius = Mathf.Max(0f, radius);
                Source = source;
                Kind = kind;
            }
        }

        public static event Action<Stimulus> Emitted;

        private const float MaximumAudibleRadius = 150f;

        public static void Emit(
            Vector3 position,
            float radius,
            Transform source,
            AcousticStimulusKind kind = AcousticStimulusKind.Generic)
        {
            if (!IsFinite(position.x) || !IsFinite(position.y) || !IsFinite(position.z) ||
                !IsFinite(radius) || radius <= 0f)
                return;

            // Bound every local stimulus to the same maximum hearing budget used by
            // CombatNoiseBus so malformed gameplay data cannot create global hearing.
            float safeRadius = Mathf.Clamp(radius, 0f, MaximumAudibleRadius);
            Emitted?.Invoke(new Stimulus(position, safeRadius, source, kind));
        }

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
