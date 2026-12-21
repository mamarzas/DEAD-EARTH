using System;
using UnityEngine;
using DeadEarth.Audio;

namespace DeadEarth.Characters
{
    /// <summary>Local-only sound stimulus channel; listeners decide whether the event is in range.</summary>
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

        public static void Emit(
            Vector3 position,
            float radius,
            Transform source,
            AcousticStimulusKind kind = AcousticStimulusKind.Generic)
        {
            if (radius > 0f)
                Emitted?.Invoke(new Stimulus(position, radius, source, kind));
        }
    }
}
