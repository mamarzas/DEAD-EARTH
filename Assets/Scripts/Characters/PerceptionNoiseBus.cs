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

        /// <summary>
        /// Compatibility entry point for callers that historically published character
        /// perception noise. The canonical acoustic bus validates, clamps and publishes
        /// the event once; this event remains available to older listeners.
        /// </summary>
        public static void Emit(
            Vector3 position,
            float radius,
            Transform source,
            AcousticStimulusKind kind = AcousticStimulusKind.Generic)
        {
            if (!AcousticStimulusBus.TryEmit(position, radius, source, kind, AcousticStimulusOrigin.CharacterPerception, out var stimulus))
                return;

            Emitted?.Invoke(new Stimulus(
                stimulus.Position, stimulus.Radius, stimulus.Source, stimulus.Kind));
        }
    }
}
