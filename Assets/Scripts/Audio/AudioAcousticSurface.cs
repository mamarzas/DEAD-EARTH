using UnityEngine;

namespace DeadEarth.Audio
{
    /// <summary>
    /// Optional per-collider acoustic material. Attach it to doors, walls, windows,
    /// foliage volumes or large props to author how much sound crosses that surface.
    /// Transmission is linear energy passed through the obstacle (0 = sealed, 1 = open).
    /// </summary>
    [AddComponentMenu("DEAD-EARTH/Audio/Acoustic Surface")]
    [DisallowMultipleComponent]
    public sealed class AudioAcousticSurface : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float transmission = 0.22f;
        [SerializeField, Range(250f, 20000f)] private float lowPassHz = 1800f;

        public float Transmission => Mathf.Clamp01(transmission);
        public float LowPassHz => Mathf.Clamp(lowPassHz, 250f, 20000f);

        public void Configure(float newTransmission, float newLowPassHz)
        {
            transmission = Mathf.Clamp01(newTransmission);
            lowPassHz = Mathf.Clamp(newLowPassHz, 250f, 20000f);
        }
    }
}