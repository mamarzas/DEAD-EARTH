using System;
using UnityEngine;

namespace DeadEarth.Audio
{
    /// <summary>
    /// Single authoritative local acoustic stimulus stream. Gameplay listeners subscribe here;
    /// compatibility buses below only adapt their historical APIs and never create a second
    /// independent perception channel.
    /// </summary>
    public enum AcousticStimulusOrigin
    {
        CharacterPerception = 0,
        Combat = 1
    }

    public static class AcousticStimulusBus
    {
        public const float MaximumAudibleRadiusMeters = 150f;

        public struct Stimulus
        {
            public readonly Vector3 Position;
            public readonly float Radius;
            public readonly Transform Source;
            public readonly AcousticStimulusKind Kind;
            public readonly AcousticStimulusOrigin Origin;

            public Stimulus(
                Vector3 position,
                float radius,
                Transform source,
                AcousticStimulusKind kind,
                AcousticStimulusOrigin origin)
            {
                Position = position;
                Radius = radius;
                Source = source;
                Kind = kind;
                Origin = origin;
            }
        }

        public static event Action<Stimulus> Emitted;

        public static bool TryEmit(
            Vector3 position,
            float radius,
            Transform source,
            AcousticStimulusKind kind,
            AcousticStimulusOrigin origin,
            out Stimulus stimulus)
        {
            stimulus = default;
            if (!IsFinite(position.x) || !IsFinite(position.y) || !IsFinite(position.z) ||
                !IsFinite(radius) || radius <= 0f)
                return false;

            float safeRadius = Mathf.Clamp(radius, 0f, MaximumAudibleRadiusMeters);
            stimulus = new Stimulus(position, safeRadius, source, kind, origin);
            Emitted?.Invoke(stimulus);
            return true;
        }

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
