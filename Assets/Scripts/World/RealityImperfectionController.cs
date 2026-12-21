using UnityEngine;

namespace DeadEarth.World
{
    /// <summary>
    /// Publishes low-frequency weather values to Reality Imperfection materials.
    /// A weather authority should call SetWeather when rain, surface wetness or wind changes.
    /// No per-renderer Update loop or runtime texture generation is required.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class RealityImperfectionController : MonoBehaviour
    {
        private static readonly int RainId = Shader.PropertyToID("_RealityRain");
        private static readonly int WetnessId = Shader.PropertyToID("_RealityWetness");
        private static readonly int WindId = Shader.PropertyToID("_RealityWind");
        private static readonly int WindDirectionId = Shader.PropertyToID("_RealityWindDirection");

        [Header("Initial weather state")]
        [SerializeField, Range(0f, 1f)] private float rain;
        [SerializeField, Range(0f, 1f)] private float wetness;
        [SerializeField, Range(0f, 1f)] private float wind;
        [SerializeField] private Vector2 windDirection = new Vector2(0.8f, 0.6f);

        public static RealityImperfectionController Active { get; private set; }
        public float Rain => rain;
        public float Wetness => wetness;
        public float Wind => wind;

        private void OnEnable()
        {
            if (Active != null && Active != this)
            {
                Debug.LogWarning("Only one RealityImperfectionController may publish global weather values.", this);
                enabled = false;
                return;
            }

            Active = this;
            ApplyGlobals();
        }

        private void OnDisable()
        {
            if (Active != this)
                return;

            Shader.SetGlobalFloat(RainId, 0f);
            Shader.SetGlobalFloat(WetnessId, 0f);
            Shader.SetGlobalFloat(WindId, 0f);
            Shader.SetGlobalVector(WindDirectionId, new Vector4(1f, 0f, 0f, 0f));
            Active = null;
        }

        /// <summary>
        /// Updates global surface response. Values are normalized and safely clamped.
        /// Call this from the authoritative weather system, not once per renderer.
        /// </summary>
        public void SetWeather(float rain01, float wetness01, float wind01, Vector3 direction)
        {
            rain = Safe01(rain01);
            wetness = Safe01(wetness01);
            wind = Safe01(wind01);

            Vector2 planar = new Vector2(direction.x, direction.z);
            if (planar.sqrMagnitude < 0.0001f)
                planar = windDirection.sqrMagnitude < 0.0001f ? Vector2.right : windDirection;

            windDirection = planar.normalized;
            ApplyGlobals();
        }

        public void SetWeather(float rain01, float wetness01, float wind01)
        {
            SetWeather(rain01, wetness01, wind01,
                new Vector3(windDirection.x, 0f, windDirection.y));
        }

        private void ApplyGlobals()
        {
            Shader.SetGlobalFloat(RainId, rain);
            Shader.SetGlobalFloat(WetnessId, wetness);
            Shader.SetGlobalFloat(WindId, wind);
            Shader.SetGlobalVector(WindDirectionId,
                new Vector4(windDirection.x, 0f, windDirection.y, 0f));
        }

        private static float Safe01(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value)
                ? 0f
                : Mathf.Clamp01(value);
        }
    }
}