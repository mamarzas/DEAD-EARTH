using System;
using UnityEngine;

/// <summary>Lightweight local-only sound stimulus bus for stealth and enemy investigation.</summary>
public static class CombatNoiseBus
{
    public static event Action<Vector3, float, GameObject> NoiseEmitted;

    public static void Emit(Vector3 position, float audibleRadius, GameObject source)
    {
        if (!IsFinite(position.x) || !IsFinite(position.y) || !IsFinite(position.z) ||
            float.IsNaN(audibleRadius) || float.IsInfinity(audibleRadius) || audibleRadius <= 0f)
            return;
        NoiseEmitted?.Invoke(position, Mathf.Clamp(audibleRadius, 0f, 150f), source);
    }

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
