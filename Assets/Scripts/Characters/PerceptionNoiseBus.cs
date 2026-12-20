using System;
using UnityEngine;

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

            public Stimulus(Vector3 position, float radius, Transform source)
            {
                Position = position;
                Radius = Mathf.Max(0f, radius);
                Source = source;
            }
        }

        public static event Action<Stimulus> Emitted;

        public static void Emit(Vector3 position, float radius, Transform source)
        {
            if (radius > 0f) Emitted?.Invoke(new Stimulus(position, radius, source));
        }
    }
}
