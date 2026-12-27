using System;
using UnityEngine;
using DeadEarth.Audio;

/// <summary>
/// Compatibility facade for combat emitters. All runtime consumers subscribe to
/// PerceptionNoiseBus; these legacy events remain for source compatibility.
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
        if (!IsFinite(position.x) || !IsFinite(position.y) || !IsFinite(position.z) ||
            float.IsNaN(audibleRadius) || float.IsInfinity(audibleRadius) || audibleRadius <= 0f)
            return;

        float radius = Mathf.Clamp(audibleRadius, 0f, 150f);

        // Preserve the legacy events for external listeners, but route the stimulus
        // through the one authoritative bus used by AI, actors and world consequences.
        NoiseEmitted?.Invoke(position, radius, source);
        AcousticEmitted?.Invoke(new Stimulus(position, radius, source, kind));
        DeadEarth.Characters.PerceptionNoiseBus.EmitCombat(
            position, radius, source ? source.transform : null, kind);
    }

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}