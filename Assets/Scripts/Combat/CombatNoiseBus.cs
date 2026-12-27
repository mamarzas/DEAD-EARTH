using System;
using UnityEngine;
using DeadEarth.Audio;

/// <summary>
/// Local-only sound stimulus channel used by enemy hearing. The legacy event remains
/// available to existing listeners; AI uses the typed event so footsteps, impacts and
/// weapon noise can pass through different material-transmission curves.
/// </summary>
public static class CombatNoiseBus
{
    public struct Stimulus
    {
        public readonly Vector3 Position;
        public readonly float Radius;
        public readonly GameObject Source;
        public readonly AcousticStimulusKind Kind;

        public Stimulus(Vector3 position, float radius, GameObject source, AcousticStimulusKind kind)
        {
            Position = position;
            Radius = Mathf.Max(0f, radius);
            Source = source;
            Kind = kind;
        }
    }

    public static event Action<Vector3, float, GameObject> NoiseEmitted;
    public static event Action<Stimulus> AcousticEmitted;

    public static void Emit(
        Vector3 position,
        float audibleRadius,
        GameObject source,
        AcousticStimulusKind kind = AcousticStimulusKind.Generic)
    {
        if (!AcousticStimulusBus.TryEmit(
            position, audibleRadius, source ? source.transform : null, kind, AcousticStimulusOrigin.Combat, out var stimulus))
            return;

        // Preserve the established combat API for any remaining integrations. New gameplay
        // listeners subscribe to AcousticStimulusBus and therefore receive exactly one event.
        NoiseEmitted?.Invoke(stimulus.Position, stimulus.Radius, source);
        AcousticEmitted?.Invoke(new Stimulus(
            stimulus.Position, stimulus.Radius, source, stimulus.Kind));
    }
}